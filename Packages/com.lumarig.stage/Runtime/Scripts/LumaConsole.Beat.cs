using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

// The ears of the autopilot. Everybody hears the bass hits for themselves, so the light comes exactly with the sound that person hears.
// The owner of the desk also finds the tempo and the kind of music, and sends both to the others.
public partial class LumaConsole
{
    public const int Unknown = 0, Club = 1, Band = 2, Open = 3; // kind of music. Club: EDM, techno, phonk. Open: orchestra, ambient
    [UdonSynced] private int music = Unknown;  // what is heard
    [UdonSynced] private int musicSet = 0;     // picked by hand, 0 = by itself
    [UdonSynced] private float tempo = 0;      // beats per minute the lights move with, 0 = seconds
    [UdonSynced] private float tempoBeat;      // beat number at that moment
    [UdonSynced] private int tempoAt;          // server time in ms

    [UdonSynced] private int rate = 1;         // speed of everything that moves: 0 half, 1 normal, 2 double
    [UdonSynced] private bool smooth = false;  // heads float instead of dancing to the beat
    private float Rate() { return rate == 0 ? 0.5f : rate == 2 ? 2 : 1; }
    /// <summary>How long this many beats last, or the seconds given when there is no tempo.</summary>
    private float Beats(float beats, float seconds) { return tempo > 40 ? beats * 60 / tempo / Rate() : seconds / Rate(); }

    private int Style() { return musicSet > 0 ? musicSet : music; }

    // AudioLink keeps its spectrum in rows 4 and 5, 24 notes for each octave from 13.75 Hz. It does not depend on the faders of the AudioLink panel.
    private const int Notes = 4 * 128;
    private const int Volume = 22 * 128 + 11;  // where AudioLink keeps the volume it measures for its automatic gain
    private const float Bin = 0.025f;          // onsets are collected in steps of this many seconds
    private const int Ring = 256, MostLag = 160, LeastLag = 12, Tries = 88;
    private const float FirstTry = 13.4f, TryStep = 0.25f; // beat length in bins: 179 to 68 BPM

    private float treble, bassNow, shineNow, surprise;
    private float low, lowLast, lowTop, climb, climbTop, shine, shineLast, shineTop, hitAt = -10, hitPower;
    private float[] onset, match;              // onsets so far (a ring), how well the music repeats after so many bins
    private int head, tryNow;
    private float binEnd, sum, mean, weight = 1, energy;
    private float bestScore, bestTry, scoreBefore, beforeBest, afterBest; private bool wantAfter;
    private float[] bars = new float[] { 0, 0.7f, 1.1f, 0.6f, 1.6f }; // bars of four count most, or every rhythm with three in it finds the wrong beat
    private float guess, sure;                 // latest estimate in bins and how clear the pulse is, 0 to 1
    private float beatsPerSecond, beatPos, beatTime, off; private int agree;
    private float lowMean, shineMean, loud, loudTop, dead, learnAt; // for the kind of music

    private void OpenEars()
    {
        onset = new float[Ring]; match = new float[MostLag + 1];
        head = 0; tryNow = 0; binEnd = Time.time + Bin; sum = 0; mean = 0; weight = 1; energy = 0; bestScore = 0; bestTry = 0;
        guess = 0; sure = 0; beatsPerSecond = 0; agree = 0; lowTop = 0; climbTop = 0; shineTop = 0; climb = 0; lowLast = 0; shineLast = 0; hitAt = -10;
        lowMean = 0; shineMean = 0; dead = 0; learnAt = 0; loud = 0; loudTop = 0; cand = 0; wish = 0; wishFor = 0; swell = 1;
    }

    // Every frame. True in the frame of a bass hit.
    private bool HearBass(Color[] data, float now, float step, bool mine)
    {
        low = 0; shine = 0; treble = 0;
        for (int n = Notes + 36; n < Notes + 85; n += 4) low += data[n].r;    // 39 to 150 Hz
        for (int n = Notes + 100; n < Notes + 236; n += 11) { shine += data[n].r; if (n > Notes + 170) treble += data[n].r; } // 250 Hz to 12 kHz
        // how loud the song really is, before AudioLink evens it out
        float volume = data[Volume].r; loud += (volume - loud) * Mathf.Min(step / 0.7f, 1); loudTop = Mathf.Max(loud, loudTop * (1 - step / 60));
        // after silence AudioLink is wide open and overshoots for a moment: nothing to learn from that
        if (low + shine < 0.02f) { dead += step; if (dead > 0.6f) learnAt = now + 0.5f; } else if (now >= learnAt) dead = 0;
        if (now < learnAt) { lowLast = low; shineLast = shine; lowTop = 0; shineTop = 0; climbTop = 0; climb = 0; return false; }
        float up = Mathf.Max(low - lowLast, 0), upShine = Mathf.Max(shine - shineLast, 0);
        lowLast = low; shineLast = shine;
        lowTop = Mathf.Max(low, lowTop * (1 - step / 10)); shineTop = Mathf.Max(shine, shineTop * (1 - step / 10));
        climb = climb * Mathf.Exp(-step / 0.045f) + up;
        climbTop = Mathf.Max(climb, climbTop * (1 - step / 8));
        float ease = step / 6; bassNow += (low - bassNow) * step / 1.5f; shineNow += (shine - shineNow) * step / 1.5f; lowMean += (low - lowMean) * ease; shineMean += (shine - shineMean) * ease;

        bool hit = low > 0.3f && climb > 0.42f * climbTop && climb > 0.22f * lowTop && low > 0.4f * lowTop && now - hitAt > 0.17f;
        if (hit) { hitPower = Mathf.Clamp01(climb / climbTop); hitAt = now; }

        if (!mine) return hit; // the owner finds the tempo for all
        if (lowTop > 0.05f) sum += up / lowTop;
        if (shineTop > 0.05f) sum += 0.6f * upShine / shineTop;
        if (now >= binEnd)
        {
            // slow frames fill several bins: the sound was in the last one
            int skipped = 0;
            while (now >= binEnd + Bin && skipped < 40) { Count(0); binEnd += Bin; skipped++; }
            Count(sum); sum = 0; binEnd += Bin;
            if (now > binEnd) binEnd = now + Bin;
        }
        return hit;
    }

    // One more bin: how much does the music repeat itself after 0.3 to 4 seconds?
    private void Count(float value)
    {
        mean += (value - mean) * 0.01f;
        float x = Mathf.Max(value - 1.3f * mean, 0);
        head = (head + 1) % Ring; onset[head] = x;
        weight *= 1.0025f; // newer counts more, half after 7 s
        if (x > 0.004f)
        {
            float w = x * weight; energy += x * w;
            int at = head - LeastLag;
            for (int lag = LeastLag; lag <= MostLag; lag++, at--) match[lag] += w * onset[at & (Ring - 1)];
        }
        if (weight > 1000) { float less = 1 / weight; weight = 1; energy *= less; for (int lag = LeastLag; lag <= MostLag; lag++) match[lag] *= less; }
        for (int i = 0; i < 4; i++) Try();
    }

    private void Try()
    {
        float beat = FirstTry + tryNow * TryStep, score = 0;
        for (int k = 1; k < 5; k++)
        {
            float lag = beat * k; int i = (int)lag; float f = lag - i;
            score += bars[k] * (match[i] * (1 - f) + match[i + 1] * f);
        }
        float far = Mathf.Log(beat / 19.5f) * 1.4427f; score *= Mathf.Exp(-far * far * 0.9f); // people feel most music between 90 and 150 BPM
        if (wantAfter) { afterBest = score; wantAfter = false; }
        if (score > bestScore) { bestScore = score; bestTry = beat; beforeBest = scoreBefore; wantAfter = true; }
        scoreBefore = score;
        if (++tryNow < Tries) return;
        float bend = beforeBest - 2 * bestScore + afterBest;
        guess = bestTry + (bend < 0 ? Mathf.Clamp(0.5f * (beforeBest - afterBest) / bend, -0.5f, 0.5f) * TryStep : 0);
        float all = 0; for (int lag = 40; lag <= MostLag; lag += 1) all += match[lag];
        all /= MostLag - 39;
        sure = energy > 0 ? Mathf.Clamp01((bestScore / 4 - all) / energy) : 0;
        tryNow = 0; bestScore = 0; bestTry = 0; scoreBefore = 0; wantAfter = false;
        Judge();
    }
    // ---------- tempo ----------
    private float cand, wishFor, judgedAt; private int wish; // tempo that wants to take over, kind of music that wants to
    private float swell = 1;

    private float BeatNow(float now) { return beatPos + (now - beatTime) * beatsPerSecond; }

    // About twice a second, with a fresh estimate. Only the owner of the desk comes here.
    private void Judge()
    {
        float now = Time.time, passed = Mathf.Clamp(now - judgedAt, 0, 2); judgedAt = now;
        if (sure > 0.03f && guess > 1)
        {
            float fresh = 1 / (guess * Bin);
            if (cand > 0 && Mathf.Abs(fresh / cand - 1) < 0.025f) { cand = Mathf.Lerp(cand, fresh, 0.3f); agree++; } else { cand = fresh; agree = 1; }
            if (beatsPerSecond > 0 && Mathf.Abs(cand / beatsPerSecond - 1) < 0.025f) { beatPos = BeatNow(now); beatTime = now; beatsPerSecond = Mathf.Lerp(beatsPerSecond, cand, 0.06f); }
            else if (agree >= (beatsPerSecond <= 0 ? 5 : Cousin(cand / beatsPerSecond) ? 40 : 9)) { beatsPerSecond = cand; FindBeat(now); waiting = pilot; } // the next look moves with it
        }
        Sort(passed);
        Drift(now);
    }

    // Half, double, two thirds or three quarters of the tempo: a rhythm often sounds like that for a while, so it has to stay for long.
    private bool Cousin(float ratio)
    {
        if (ratio < 1) ratio = 1 / ratio;
        return Mathf.Abs(ratio - 2) < 0.08f || Mathf.Abs(ratio - 1.5f) < 0.06f || Mathf.Abs(ratio - 1.333f) < 0.05f;
    }

    // Folds the last five seconds onto one beat: where most of the sound starts is the beat.
    private void FindBeat(float now)
    {
        float[] slot = new float[16]; float beat = 1 / (beatsPerSecond * Bin);
        for (int i = 0; i < 200; i++)
        {
            float v = onset[(head - i) & (Ring - 1)];
            if (v <= 0) continue;
            float part = i / beat; part -= Mathf.Floor(part);
            slot[(int)(part * 16) & 15] += v;
        }
        int best = 0; float most = -1;
        for (int i = 0; i < 16; i++) { float v = slot[i] + 0.6f * (slot[(i + 1) & 15] + slot[(i + 15) & 15]); if (v > most) { most = v; best = i; } }
        beatPos = (best + 0.5f) / 16; beatTime = now;
    }

    // A bass hit close to where the beat should be pulls it over a little.
    private void HitTheBeat(float now)
    {
        if (beatsPerSecond <= 0) return;
        float pos = BeatNow(now), miss = pos - Mathf.Round(pos);
        if (Mathf.Abs(miss) > 0.2f) return;
        beatPos = pos - miss * 0.15f; beatTime = now; beatsPerSecond *= 1 - miss * 0.012f;
    }

    /// <summary>Beats per minute the lights move with, 0 while they do not follow the music.</summary>
    public float GetTempo() { return tempo; }

    // The lights take over the beat. Only together with a new look, because everything that moves starts from another place then.
    private void TakeTempo()
    {
        if (!pilot || Style() == Open) { tempo = 0; return; }
        if (beatsPerSecond <= 0) return; // somebody else had the desk until now: it goes on
        float ahead = BeatNow(Time.time) + 0.04f * beatsPerSecond; // what is heard is already that old
        tempo = beatsPerSecond * 60; tempoBeat = Mathf.Repeat(ahead, 1024); tempoAt = Networking.GetServerTimeInMilliseconds();
    }
    private float LightBeat() { int ms = Networking.GetServerTimeInMilliseconds() - tempoAt; return tempoBeat + ms / 1000f * tempo / 60; }

    // Between two looks only the speed is corrected, so nothing jumps.
    private float driftFrom = -1, driftNext;
    private void Drift(float now)
    {
        if (tempo <= 0 || beatsPerSecond <= 0) { driftFrom = -1; return; }
        float apart = BeatNow(now) - LightBeat(); apart -= Mathf.Round(apart);
        if (driftFrom < -0.9f) { driftFrom = apart; driftNext = now + 4; return; }
        float moved = apart - driftFrom; moved -= Mathf.Round(moved);
        if (now < driftNext || Mathf.Abs(moved) < 0.1f || Mathf.Abs(beatsPerSecond * 60 / tempo - 1) > 0.03f) return;
        tempoBeat = Mathf.Repeat(LightBeat(), 1024); tempoAt = Networking.GetServerTimeInMilliseconds(); tempo = beatsPerSecond * 60;
        driftFrom = -1; Send();
    }

    // ---------- kind of music ----------
    private void Sort(float passed)
    {
        if (dead > 2.5f) { wish = 0; wishFor = 0; if (music != Unknown) { music = Unknown; beatsPerSecond = 0; agree = 0; loudTop = 0; tempo = 0; Send(); } return; } // the song is over
        if (lowTop <= 0 && shineTop <= 0) return;
        float weightOfBass = lowMean / Mathf.Max(shineMean, 0.02f); int now = Band;
        if (weightOfBass > 1.2f && sure > 0.03f) now = Club;
        else if (weightOfBass < 0.5f && sure < 0.16f) now = Open;
        // a quiet opening sounds like an orchestra until the beat comes in
        surprise = music == Open && bassNow > 1.2f * shineNow ? surprise + passed : 0;
        if (surprise > 1.2f) { music = Unknown; wishFor = 0; surprise = 0; waiting = true; if (musicSet == 0) Send(); return; }
        if (now == music) { wishFor = 0; return; }
        if (now != wish) { wish = now; wishFor = 0; }
        wishFor += passed;
        // a break in a club track has no bass either, so it takes long to leave that. The other way must be quick, or the drop is missed
        float need = music == Unknown ? (now == Open ? 9 : 5) : now == Club ? 4 : music == Club ? 40 : 14;
        if (wishFor < need) return;
        music = now; wishFor = 0; waiting = true;
        if (musicSet == 0) Send();
    }

    private void PickMusic(int kind) { musicSet = musicSet == kind ? 0 : Mathf.Clamp(kind, 0, Open); if (!pilot) SetPilot(true); else waiting = true; }

    // ---------- what the lights see ----------
    private float dim = 1, glow; private bool hitting;
    private int idHit, idBeat, idMusic; private float shownTempo = -1; private int shownRate = -1; private bool shownSmooth; private int shownAt; private Vector4 beatShown;

    // Bass hits: between them the lights step back, with every hit they are at full like with the FLASH key.
    private void ShowHits(bool hit, float now, float step)
    {
        if (idHit == 0) idHit = VRCShader.PropertyToID("_UdonLRHit");
        if (!pilot) { if (hitting) { hitting = false; dim = 1; VRCShader.SetGlobalVector(idHit, Vector4.zero); } return; }
        int style = Style(), look = 1; if (IsLook(lastCue)) look = (lastCue - FirstLook) / LooksPerMood;
        float to = 1, power = 1;
        if (style == Open)
        {
            // no hits: the light breathes with the orchestra
            float share = loudTop > 0 ? loud / loudTop : 1;
            swell += (Mathf.Lerp(0.25f, 1.05f, Mathf.InverseLerp(0.15f, 0.95f, share)) - swell) * Mathf.Min(step / 0.8f, 1); to = swell; hit = false;
        }
        else if (now - hitAt < 1.6f && hitAt > 0)
        {
            to = look == 3 ? 0.4f : look == 0 ? 0.8f : 0.5f;
            if (style == Band) { to = look == 0 ? 0.85f : 0.62f; power = 0.9f; }
            if (look == 0) power *= 0.6f;
        }
        if (strobeKey > 0) { to = 1; hit = false; } // the strobe needs full light
        dim += (to - dim) * Mathf.Min(step / (strobeKey > 0 ? 0.05f : 0.35f), 1);
        float fall = beatsPerSecond > 0 ? Mathf.Clamp(0.55f / beatsPerSecond, 0.2f, 0.4f) : 0.3f;
        if (hit)
        {
            float left = Mathf.Clamp01(1 - (Time.timeSinceLevelLoad - glow) / fall); left *= left; if (glow <= 0) left = 0;
            hitShape = new Vector4(Mathf.Floor(power * Mathf.Lerp(0.75f, 1, hitPower) * 100) + left * 0.98f, fall, 0, 0);
            glow = Time.timeSinceLevelLoad;
        }
        hitting = true;
        VRCShader.SetGlobalVector(idHit, new Vector4(dim, glow, hitShape.x, hitShape.y));
    }
    private Vector4 hitShape = new Vector4(0, 0.3f, 0, 0);

    // How wild it gets: 0 calm to 3 in a drop
    private float Energy() { if (!IsLook(lastCue)) return 0; int look = (lastCue - FirstLook) / LooksPerMood; return look > 3 ? 0 : look; }

    // The beat the lights move with, on the clock of this player's shaders.
    private void ShowBeat()
    {
        if (idBeat == 0) idBeat = VRCShader.PropertyToID("_UdonLRBeat");
        if (smooth != shownSmooth) { shownSmooth = smooth; VRCShader.SetGlobalFloat(VRCShader.PropertyToID("_UdonLRSmooth"), smooth ? 1 : 0); }
        if (rate != shownRate) { shownRate = rate; VRCShader.SetGlobalFloat(VRCShader.PropertyToID("_UdonLRRate"), Rate()); }
        if (tempo == shownTempo && tempoAt == shownAt) return;
        shownTempo = tempo; shownAt = tempoAt;
        beatShown = tempo > 0 ? new Vector4(tempo / 60, LightBeat(), Time.timeSinceLevelLoad, Energy()) : Vector4.zero;
        VRCShader.SetGlobalVector(idBeat, beatShown);
    }
    // Would the lights be somewhere else with the new beat?
    private bool BeatJumps()
    {
        if ((rate != shownRate || smooth != shownSmooth) && shownRate >= 0) return true;
        if (tempo == shownTempo && tempoAt == shownAt) return false;
        if (shownTempo <= 0 && tempo <= 0) return false;
        if (shownTempo <= 0 || tempo <= 0) return true;
        float apart = LightBeat() - (beatShown.y + (Time.timeSinceLevelLoad - beatShown.z) * beatShown.x); apart = Mathf.Repeat(apart + 512, 1024) - 512;
        return Mathf.Abs(apart) > 0.12f;
    }
    // Server time can still be wrong right after joining. Checked now and then.
    private void CheckBeat()
    {
        if (shownTempo <= 0) return;
        float apart = LightBeat() - (beatShown.y + (Time.timeSinceLevelLoad - beatShown.z) * beatShown.x);
        if (Mathf.Abs(apart) > 0.25f * tempo / 60) { shownAt = tempoAt - 1; ShowBeat(); }
    }

    private void ShowMusic() { if (idMusic == 0) idMusic = VRCShader.PropertyToID("_UdonLRMusic"); VRCShader.SetGlobalVector(idMusic, new Vector4(pilot ? music : 0, musicSet, rate + 1, smooth ? 1 : 0)); }
    private string MusicName() { string fast = rate == 0 ? "  HALF SPEED" : rate == 2 ? "  DOUBLE SPEED" : ""; int style = Style(); string name = style == Club ? "EDM" : style == Band ? "BAND" : style == Open ? "ORCHESTRA" : ""; if (tempo > 0) name = Mathf.RoundToInt(tempo) + " BPM  " + name; if (smooth) fast += "  SMOOTH"; return name + fast; }
}
