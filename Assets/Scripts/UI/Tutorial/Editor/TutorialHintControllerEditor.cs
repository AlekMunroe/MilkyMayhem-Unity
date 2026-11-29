using UnityEngine;
using UnityEditor;

[CustomEditor(typeof(TutorialHintController))]
public class TutorialHintControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();

        EditorGUILayout.Space();

        if(GUILayout.Button("Clear Tutorial PlayerPrefs"))
        {
            bool confirmed = EditorUtility.DisplayDialog("Clear Tutorial PlayerPrefs", "Clear all saved tutorial hints?", "Clear", "Cancel");

            if (confirmed)
            {
                TutorialHintController controller = (TutorialHintController)target;

                controller.ClearTutorialPlayerPrefs();
            }
        }
    }
}
