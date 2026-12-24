using UdonSharpEditor;
using UnityEditor;
using UnityEngine;

namespace LumaRig.EditorTools
{
    /// <summary>Settings of a moving truss, with a line of help below each.</summary>
    [CustomEditor(typeof(LumaMover)), CanEditMultipleObjects]
    public class LumaMoverEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            if (UdonSharpGUI.DrawDefaultUdonSharpBehaviourHeader(targets)) return;
            serializedObject.Update();

            if (targets.Length == 1) Reach((LumaMover)target);
            Field("down", "How far it can sink below the place where it hangs now, in metres.");
            Field("up", "How far it can rise above that place, in metres. It always stops below a ceiling.");
            Field("lean", "The most it can lean or tilt, in degrees. 0 keeps it level.");

            bool desk = FindObjectOfType<LumaTrussDesk>() != null;
            var show = serializedObject.FindProperty("show"); int kind = show.hasMultipleDifferentValues ? 2 : show.enumValueIndex;
            Field("show", desk ? "What it does until somebody uses the truss console." : "How it moves by itself, without a truss console.\nStill: stays here.  Wave: slowly up and down.  Shapes: high, V, wave, roof, stairs, low, again and again.");
            if (kind > 0 || desk)
            {
                Field("moveSeconds", "Seconds for one movement. Higher is slower and looks heavier." + (desk ? " Counts for AUTO and WAVE; the SPEED fader changes it." : ""));
                if (kind == 2 || desk) Field("holdSeconds", "Seconds it rests between two shapes." + (desk ? " Counts for AUTO." : ""));
                Field("place", "Its place in the row, 0 = left, 1 = right. Decides its part in a shape, for example up or down in a V. Filled in when you hang the trusses.");
            }
            serializedObject.ApplyModifiedProperties();
        }

        void Field(string name, string help)
        {
            EditorGUILayout.PropertyField(serializedObject.FindProperty(name));
            EditorGUILayout.LabelField(help, EditorStyles.wordWrappedMiniLabel);
            EditorGUILayout.Space(3);
        }

        /// <summary>The way in numbers, measured from the floor below, and a warning when it comes too low.</summary>
        static void Reach(LumaMover m)
        {
            if (Application.isPlaying) return;
            float y = m.transform.position.y, floor = float.MaxValue;
            foreach (var hit in Physics.RaycastAll(m.transform.position, Vector3.down, 100))
                if (!hit.collider.isTrigger && hit.distance < floor && hit.collider.GetComponentInParent<LumaTruss>() == null && hit.collider.GetComponentInParent<LumaFixture>() == null) floor = hit.distance;
            bool ground = floor < float.MaxValue; float here = ground ? floor : y;
            string text = "Travels between " + (here - m.down).ToString("0.0") + " m and " + (here + m.up).ToString("0.0") + " m" + (ground ? " above what is below it." : " (height in the scene, there is nothing with a collider below it).") + " The blue boxes in the Scene view show both ends.";
            bool low = here - m.down < 3;
            if (low) text += "\nThat is low: lights hang below the truss, and people are about 2 m tall. Make Down smaller, or hang the truss higher.";
            EditorGUILayout.HelpBox(text, low ? MessageType.Warning : MessageType.Info);
            EditorGUILayout.Space(3);
        }
    }
}
