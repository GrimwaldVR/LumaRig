// Values match the numbers used in LumaCore.cginc and LumaLaser.shader: only append.
public enum LumaMotion { Still = 0, Sweep = 1, Nod = 2, Circle = 3, FigureEight = 4, Ballyhoo = 5, Snap = 6, Spin = 7, AudioBounce = 8, FollowTarget = 9 }
public enum LumaPattern { Open = 0, Dots = 1, Breakup = 2, Star = 3, Spiral = 4, Bars = 5, Window = 6, Triangle = 7, Water = 8, Flower = 9 }
public enum LumaLaserPattern { Fan = 0, Tunnel = 1, Wave = 2, Burst = 3, Cross = 4, Grid = 5, Scissor = 6, Parallel = 7, Sheet = 8, TunnelSheet = 9, WaveSheet = 10,
    StarAllPatterns = 11, StarCrown = 12, StarFans = 13, StarCage = 14, StarCross = 15, StarPolygons = 16, StarWild = 17, // these seven belong to the Laser Star
    BloomAllPatterns = 18, BloomWeb = 19, BloomVortex = 20, BloomCrown = 21, BloomTunnel = 22, BloomPetals = 23, BloomCross = 24 } // and these to the Laser Bloom
public enum LumaPixelEffect { None = 0, Chase = 1, Wave = 2, Sparkle = 3, CenterOut = 4, LevelMeter = 5, AudioRipple = 6 }
public enum LumaBand { Bass = 0, LowMid = 1, HighMid = 2, Treble = 3 }
public enum LumaColorSource { FixtureOrGroup = 0, AudioLinkTheme1 = 1, AudioLinkTheme2 = 2, AudioLinkTheme3 = 3, AudioLinkTheme4 = 4, Rainbow = 5, AudioLinkColorChord = 6, VideoWhereItHangs = 7, VideoWholePicture = 8 }
public enum LumaTrussShape { Straight, Tower, Goalpost, StageRoof, Rectangle, Circle, HalfCircle, Arch }
public enum LumaTrussProfile { Square, Triangle, Ladder, Pipe }
public enum LumaMoverShow { Still = 0, Wave = 1, Shapes = 2 }
