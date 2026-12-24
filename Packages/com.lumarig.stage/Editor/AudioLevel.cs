using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>
    /// AudioLink divides the sound by its recent peak plus a fixed floor. The floor it comes with is so high that videos below
    /// about 10% volume never reach the lights. A lower one makes every video count the same, and is still above the hiss of a silent stream.
    /// AudioLink is found by name, so LumaRig also works without that package.
    /// </summary>
    public static class AudioLevel
    {
        const float Floor = 0.005f;

        public static UdonSharp.UdonSharpBehaviour Find()
        {
            foreach (var b in Object.FindObjectsOfType<UdonSharp.UdonSharpBehaviour>())
                if (b.GetType().FullName == "AudioLink.AudioLink" && new SerializedObject(b).FindProperty("autogainDerate") != null) return b;
            return null;
        }

        public static bool Good(UdonSharp.UdonSharpBehaviour audioLink)
        {
            var s = new SerializedObject(audioLink);
            return s.FindProperty("autogain").boolValue && s.FindProperty("autogainDerate").floatValue < Floor * 2.1f;
        }

        public static void Set(UdonSharp.UdonSharpBehaviour audioLink)
        {
            var s = new SerializedObject(audioLink);
            s.FindProperty("autogain").boolValue = true;
            s.FindProperty("autogainDerate").floatValue = Floor;
            s.ApplyModifiedProperties();
            UdonSharpEditorUtility.CopyProxyToUdon(audioLink);
            EditorUtility.SetDirty(audioLink);
        }
    }
}
