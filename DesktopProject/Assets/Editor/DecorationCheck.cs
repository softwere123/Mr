using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using MR;

[InitializeOnLoad]
public static class DecorationCheck
{
    static int step;
    static int ticks;
    static Mouse mouse;
    static Keyboard keyboard;
    static DecorationBoard board;
    static Transform robot, plant;
    static DecorationCheck()
    {
        if (SessionState.GetBool("DecorationCheck", false))
            EditorApplication.update += Run;
    }

    public static void Start()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Decoration.unity");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        SessionState.SetBool("DecorationCheck", true);
        EditorApplication.isPlaying = true;
    }

    public static void Build()
    {
        var scenes = EditorBuildSettings.scenes;
        Check(scenes.Length > 0 && scenes[0].enabled && scenes[0].path == "Assets/Scenes/Decoration.unity",
            "Decoration is startup scene");
        string output = System.IO.Path.GetFullPath("Builds/Windows/MR.exe");
        if (System.IO.File.Exists(output)) throw new System.Exception("Output already exists");
        var report = BuildPipeline.BuildPlayer(new[] { scenes[0].path }, output,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        Debug.Log("MR BUILD " + report.summary.result + " " + report.summary.totalSize + " bytes");
        EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    static void Click(float x, float z, bool down)
    {
        Vector3 pixel = Camera.main.WorldToScreenPoint(new Vector3(x, 0, z));
        var state = new MouseState { position = pixel };
        if (down) state = state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(mouse, state);
    }

    static void Check(bool ok, string message)
    {
        if (!ok) throw new System.Exception(message);
        Debug.Log("MR PASS " + message);
    }

    static bool At(Transform piece, float x, float z)
    {
        return piece.gameObject.activeSelf && Mathf.Abs(piece.localPosition.x - x) < 0.001f &&
            Mathf.Abs(piece.localPosition.z - z) < 0.001f;
    }

    static void Run()
    {
        if (!EditorApplication.isPlaying || EditorApplication.isPaused) return;
        try
        {
            if (step == 0)
            {
                if (++ticks > 150) throw new System.Exception("board startup timeout");
                board = Object.FindObjectOfType<DecorationBoard>();
                if (board == null) throw new System.Exception("missing board");
                robot = board.transform.Find("Element robot");
                plant = board.transform.Find("Plant");
                if (robot == null || plant == null) return;
                Check(!robot.gameObject.activeSelf && !plant.gameObject.activeSelf, "empty at start");
                Check(new SerializedObject(board).FindProperty("headsetRig").objectReferenceValue == null, "desktop scene");
                mouse = InputSystem.AddDevice<Mouse>();
                keyboard = InputSystem.AddDevice<Keyboard>();
            }
            if (step == 1) Click(-.35f, -.57f, true);
            if (step == 2) Debug.Log("MR screen " + Screen.width + "x" + Screen.height + " " + Camera.main.pixelRect);
            if (step == 2) Click(-.35f, -.57f, false);
            if (step == 3) Click(-.25f, 0, true);
            if (step == 4) Click(-.25f, 0, false);
            if (step == 5) { Check(At(robot, -.25f, 0), "robot placed"); Click(0, -.57f, true); }
            if (step == 6) Click(0, -.57f, false);
            if (step == 7) Click(.25f, 0, true);
            if (step == 8) Click(.25f, 0, false);
            if (step == 9) { Check(At(plant, .25f, 0), "plant placed"); Click(-.25f, 0, true); }
            if (step == 10) Click(0, .25f, true);
            if (step == 11) { Check(At(robot, 0, .25f) && robot.localPosition.y > .01f, "drag preview"); Click(0, .25f, false); }
            if (step == 12) { Check(At(robot, 0, .25f), "robot moved"); Click(.25f, 0, true); }
            if (step == 13) Click(0, .25f, false);
            if (step == 14) { Check(At(plant, .25f, 0) && At(robot, 0, .25f), "blocked overlap"); Click(.25f, 0, true); }
            if (step == 15) Click(.5f, -.25f, false);
            if (step == 16) { Check(At(plant, .5f, -.25f), "plant moved"); Click(0, .25f, true); }
            if (step == 17) Click(-.8f, 0, false);
            if (step == 18) { Check(At(robot, 0, .25f), "outside drop cancelled"); Click(-.35f, -.57f, true); }
            if (step == 19) Click(-.35f, -.57f, false);
            if (step == 20) Click(-.5f, -.25f, true);
            if (step == 21) Click(-.5f, -.25f, false);
            if (step == 22)
            {
                var camera = Camera.main;
                var target = new RenderTexture(960, 500, 24);
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                var image = new Texture2D(960, 500, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, 960, 500), 0, 0);
                System.IO.File.WriteAllBytes("Logs/MR-Decoration.png", image.EncodeToPNG());
                camera.targetTexture = null;
                RenderTexture.active = null;
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(image);
                Check(At(robot, -.5f, -.25f) && At(plant, .5f, -.25f), "replaced via palette");
                Check(robot.localRotation != Quaternion.identity && plant.localScale != Vector3.one, "reaction");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            }
            if (step == 23)
            {
                Check(!robot.gameObject.activeSelf && !plant.gameObject.activeSelf, "R reset");
                Click(0, -.57f, true);
            }
            if (step == 24) Click(0, -.57f, false);
            if (step == 25) Click(0, 0, true);
            if (step == 26) Click(0, 0, false);
            if (step == 27) { Check(At(plant, 0, 0), "replay"); Click(.35f, -.57f, true); }
            if (step == 28) Click(.35f, -.57f, false);
            if (step == 29)
            {
                Check(!plant.gameObject.activeSelf && !robot.gameObject.activeSelf, "button reset");
                EditorApplication.Exit(0);
            }
            step++;
        }
        catch (System.Exception ex)
        {
            Debug.LogException(ex);
            EditorApplication.Exit(1);
        }
    }
}
