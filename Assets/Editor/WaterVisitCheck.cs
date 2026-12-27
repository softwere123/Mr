using System;
using System.Diagnostics;
using System.IO;
using MR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Debug = UnityEngine.Debug;

[InitializeOnLoad]
public static class WaterVisitCheck
{
    private const string SessionKey = "WaterVisitCheck.Active";
    private const int Width = 960;
    private const int Height = 540;
    private const int Fps = 24;
    private static readonly Stopwatch timer = Stopwatch.StartNew();
    private static WaterGarden garden;
    private static Camera camera;
    private static Mouse mouse;
    private static Keyboard keyboard;
    private static RenderTexture target;
    private static Texture2D image;
    private static Process encoder;
    private static string output;
    private static string temporary;
    private static int frame;
    private static int lastFrame = -1;
    private static int nextStage;
    private static int stoneFrame = -1;
    private static int freeFrame = -1;
    private static readonly VisitStage[] stages =
    {
        VisitStage.Pond, VisitStage.Plant, VisitStage.Arriving, VisitStage.Splashing,
        VisitStage.Looking, VisitStage.Stone, VisitStage.Sitting, VisitStage.Free
    };

    static WaterVisitCheck()
    {
        if (SessionState.GetBool(SessionKey, false))
            EditorApplication.update += Run;
    }

    public static void Start()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/WaterGarden.unity");
        EditorApplication.ExecuteMenuItem("Window/General/Game");
        SessionState.SetBool(SessionKey, true);
        EditorApplication.isPlaying = true;
    }

    private static void Begin()
    {
        string ffmpeg = Environment.GetEnvironmentVariable("MR_FFMPEG");
        if (!File.Exists(ffmpeg))
            throw new InvalidOperationException("Set MR_FFMPEG to the FFmpeg executable.");
        output = Environment.GetEnvironmentVariable("MR_VIDEO");
        if (string.IsNullOrEmpty(output))
            throw new InvalidOperationException("Set MR_VIDEO to the destination MP4 path.");
        output = Path.GetFullPath(output);
        temporary = output + ".partial.mp4";
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        encoder = Process.Start(new ProcessStartInfo
        {
            FileName = ffmpeg,
            Arguments = "-hide_banner -loglevel error -y -f rawvideo -pixel_format rgb24 " +
                "-video_size 960x540 -framerate 24 -i pipe:0 -vf vflip -an -c:v libx264 " +
                "-preset veryfast -crf 18 -pix_fmt yuv420p -movflags +faststart \"" + temporary + "\"",
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true
        });
        Time.captureFramerate = Fps;
        camera = Camera.main;
        target = new RenderTexture(Width, Height, 24);
        image = new Texture2D(Width, Height, TextureFormat.RGB24, false);
        camera.targetTexture = target;
        mouse = InputSystem.AddDevice<Mouse>();
        keyboard = InputSystem.AddDevice<Keyboard>();
    }

    private static void RecordFrame()
    {
        var previous = RenderTexture.active;
        try
        {
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
            encoder.StandardInput.BaseStream.Write(image.GetRawTextureData(), 0, Width * Height * 3);
        }
        finally
        {
            RenderTexture.active = previous;
        }
    }

    private static void Drag(int start, int item, float x, float z, Vector3? origin = null)
    {
        int offset = frame - start;
        if (offset < 0 || offset > 27) return;
        var button = origin ?? new Vector3((item - 1.5f) * .29f, 0, -.53f);
        var position = Vector3.Lerp(button, new Vector3(x, 0, z), (offset - 5) / 19f);
        var state = new MouseState { position = camera.WorldToScreenPoint(garden.transform.TransformPoint(position)) };
        if (offset > 0 && offset < 27) state = state.WithButton(MouseButton.Left);
        InputSystem.QueueStateEvent(mouse, state);
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
        Debug.Log("MR WATER PASS " + message + " frame=" + frame);
    }

    private static void CheckPosition(int item, float x, float z)
    {
        Check(garden.Game.Has(item) &&
            Vector3.Distance(garden.Game.Position(item), new Vector3(x, 0, z)) < .015f,
            "placed item " + item);
    }

    private static void CheckSeatSuggestions()
    {
        var visit = new WaterVisit();
        Check(visit.Place(0, new Vector3(.2f, 0, .15f)) && visit.Place(1, new Vector3(-.07f, 0, .15f)),
            "seat regression setup");
        visit.Tick(7f);
        var blocked = new Vector3(.48f, 0, .15f);
        Check(!garden.SeatIsClear(blocked), "original seat overlaps furniture");
        var seat = visit.SuggestSeat(garden.SeatIsClear);
        Check(seat.HasValue && garden.SeatIsClear(seat.Value), "seat avoids furniture while looking");
        visit.Tick(2f);
        Check(visit.CanPlace(2, seat.Value), "suggested stone fits");
        var alternate = visit.SuggestSeat(p => garden.SeatIsClear(p) && Vector3.Distance(p, seat.Value) > .18f);
        Check(alternate.HasValue && visit.CanPlace(2, alternate.Value) && garden.SeatIsClear(alternate.Value) &&
            Vector3.Distance(alternate.Value, seat.Value) > .18f, "seat avoids another obstacle");
        Check(!visit.SuggestSeat(p => false).HasValue, "no seat when all positions blocked");
        Check(visit.Place(2, seat.Value), "stone placed at suggested seat");
    }

    private static void Run()
    {
        try
        {
            if (timer.Elapsed.TotalSeconds > 180 || frame > 900)
                throw new TimeoutException("WaterVisitCheck timed out at frame " + frame);
            if (!EditorApplication.isPlaying || EditorApplication.isPaused || lastFrame == Time.frameCount) return;
            lastFrame = Time.frameCount;
            if (garden == null)
            {
                garden = UnityEngine.Object.FindFirstObjectByType<WaterGarden>();
                if (garden == null || garden.Game == null || Camera.main == null)
                {
                    garden = null;
                    return;
                }
                Begin();
            }

            var game = garden.Game;
            if (frame == 0)
            {
                var robot = garden.transform.Find("Water robot");
                Check(robot && robot.gameObject.activeInHierarchy && game.Section == 'A', "robot guides first placement");
                CheckSeatSuggestions();
            }
            if (freeFrame >= 0 && frame == freeFrame + 226)
            {
                Check(game.Stage == VisitStage.Pond && !game.Has(0) && !game.Has(1) &&
                    !game.Has(2) && game.ExtraPlants == 0 && !game.MovedPlant, "R reset");
                Finish();
                return;
            }
            if (nextStage == 0 || game.Stage != stages[nextStage - 1])
            {
                Check(nextStage < stages.Length && game.Stage == stages[nextStage], "stage " + game.Stage);
                nextStage++;
            }
            RecordFrame();
            Drag(20, 0, .44f, .2f);
            if (frame == 50) Check(!game.Has(0), "furniture rejected");
            Drag(65, 0, 0, 0);
            if (frame == 95) CheckPosition(0, 0, 0);
            Drag(110, 1, -.26f, 0);
            if (frame == 140) CheckPosition(1, -.26f, 0);
            if (game.Stage == VisitStage.Stone && game.Elapsed > .7f)
            {
                if (stoneFrame < 0)
                {
                    stoneFrame = frame;
                    var marker = garden.transform.Find("Suggested seat");
                    Check(marker.gameObject.activeInHierarchy &&
                        Vector3.Distance(marker.localPosition, new Vector3(.28f, 0, 0)) < .01f &&
                        garden.SeatIsClear(marker.localPosition) && game.CanPlace(2, marker.localPosition),
                        "open floor marker matches valid stone placement");
                }
                Drag(stoneFrame, 2, .28f, 0);
            }
            if (stoneFrame >= 0 && frame == stoneFrame + 30) CheckPosition(2, .28f, 0);
            if (game.Stage == VisitStage.Free)
            {
                if (freeFrame < 0)
                {
                    freeFrame = frame;
                    Check(game.Section == 'B', "furniture lesson after sitting");
                }
                Drag(freeFrame, 3, .52f, .2f);
                if (frame == freeFrame + 28)
                    Check(game.ExtraPlants == 0 && game.Section == 'B', "furniture blocks decoration");
                Drag(freeFrame + 28, 3, .34f, .2f);
                if (frame == freeFrame + 58)
                {
                    CheckPosition(3, .34f, .2f);
                    Check(game.Section == 'C', "decorate the resting spot");
                }
                Drag(freeFrame + 68, 3, -.32f, .18f);
                if (frame == freeFrame + 98) CheckPosition(4, -.32f, .18f);
                Drag(freeFrame + 108, 3, 0, -.29f);
                if (frame == freeFrame + 138) CheckPosition(5, 0, -.29f);
                Drag(freeFrame + 148, 3, .12f, -.27f, new Vector3(0, 0, -.29f));
                if (frame == freeFrame + 178)
                {
                    CheckPosition(5, .12f, -.27f);
                    Check(game.ExtraPlants == 3 && game.MovedPlant, "moved a plant without adding another");
                }
                if (frame == freeFrame + 225)
                {
                    Check(nextStage == stages.Length, "complete visit");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                }
            }
            frame++;
        }
        catch (Exception error)
        {
            Debug.LogException(error);
            if (encoder != null && !encoder.HasExited) encoder.Kill();
            SessionState.SetBool(SessionKey, false);
            EditorApplication.Exit(1);
        }
    }

    private static void Finish()
    {
        EditorApplication.update -= Run;
        SessionState.SetBool(SessionKey, false);
        encoder.StandardInput.Close();
        if (!encoder.WaitForExit(15000) || encoder.ExitCode != 0 || new FileInfo(temporary).Length == 0)
            throw new InvalidOperationException("FFmpeg failed to finish the recording.");
        if (File.Exists(output)) File.Replace(temporary, output, null);
        else File.Move(temporary, output);
        camera.targetTexture = null;
        Time.captureFramerate = 0;
        Debug.Log("MR WATER VIDEO " + output + " frames=" + (frame + 1));
        EditorApplication.Exit(0);
    }
}
