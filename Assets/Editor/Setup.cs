using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Setup
{
    [MenuItem("Mario/Setup Scene")]
    public static void Run()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var cam = new GameObject("Main Camera");
        cam.tag = "MainCamera";
        var c = cam.AddComponent<Camera>();
        c.orthographic = true;
        c.orthographicSize = 6.8f;
        c.clearFlags = CameraClearFlags.SolidColor;
        c.backgroundColor = new Color(.43f, .78f, 1f);
        cam.transform.position = new Vector3(7.5f, 6.2f, -10);
        var go = new GameObject("Game");
        go.AddComponent<MarioGame>();
        EditorSceneManager.SaveScene(scene, "Assets/Main.unity");
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Main.unity", true) };
        AssetDatabase.SaveAssets();
    }

    public static void OpenScene()
    {
        EditorSceneManager.OpenScene("Assets/Main.unity");
    }
}
