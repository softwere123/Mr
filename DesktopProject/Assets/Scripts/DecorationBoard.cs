using UnityEngine;
using UnityEngine.InputSystem;
#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.XR.Hands;
#endif

namespace MR
{
    public sealed class DecorationBoard : MonoBehaviour
    {
        [SerializeField] private GameObject headsetRig;
        private const float Spacing = 0.25f;
        private const int Columns = 5;
        private const int Rows = 3;
        private const int ResetButton = 2;
        private const int Outside = -1;
        private const int Empty = -1;
        private static readonly Color Mint = new Color(0.34f, 0.95f, 0.77f);
        private static readonly Color Coral = new Color(1f, 0.41f, 0.32f);
        private static readonly Color Slate = new Color(0.16f, 0.23f, 0.32f);
        private static readonly Color Tile = new Color(0.29f, 0.39f, 0.49f);

        private readonly Transform[] pieces = new Transform[2];
        private readonly int[] locations = { Empty, Empty };
        private readonly Renderer[] cells = new Renderer[Columns * Rows];
        private readonly Renderer[] buttons = new Renderer[3];
        private MaterialPropertyBlock tint;
        private Camera view;
#if UNITY_ANDROID && !UNITY_EDITOR
        private HandTracking hands;
        private OVRPlugin.HandState handState;
        private Transform trackingSpace;
        private bool pinched;
#endif
        private Transform pointer;
        private int selected = Empty;
        private int hovered = Outside;
        private bool held;
        private float reactionTime;
        private string status = "Choose a robot or a plant";

        private void Start()
        {
            tint = new MaterialPropertyBlock();
            view = Camera.main;
#if UNITY_ANDROID && !UNITY_EDITOR
            {
                view.gameObject.SetActive(false);
                var rig = Instantiate(headsetRig).GetComponent<OVRCameraRig>();
                rig.GetComponent<OVRManager>().isInsightPassthroughEnabled = true;
                rig.gameObject.AddComponent<OVRPassthroughLayer>();
                trackingSpace = rig.trackingSpace;
                view = rig.centerEyeAnchor.GetComponent<Camera>();
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = Color.clear;
                hands = GetComponent<HandTracking>();
                transform.position = new Vector3(0f, -0.45f, 0.95f);
            }
#else
            {
                view.orthographic = true;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
#endif
                view.transform.SetPositionAndRotation(new Vector3(0, 2.6f, -2.1f), Quaternion.Euler(54, 0, 0));
                view.backgroundColor = new Color(0.055f, 0.085f, 0.14f);
                view.clearFlags = CameraClearFlags.SolidColor;
            }
#endif

            BuildBoard();
            Refresh();
        }

        private void Update()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            ReadHand();
#else
            {
                view.orthographicSize = Mathf.Max(0.77f, 0.86f / view.aspect);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
                {
                    Application.Quit();
                    return;
                }
#endif
                if (Keyboard.current?.rKey.wasPressedThisFrame == true)
                {
                    ResetBoard();
                    return;
                }
                var mouse = Mouse.current;
                if (mouse != null)
                {
                    Point(view.ScreenPointToRay(mouse.position.ReadValue()),
                        mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame);
                }
            }
#endif

            if (reactionTime > 0)
            {
                reactionTime = Mathf.Max(0, reactionTime - Time.deltaTime);
                pieces[0].localRotation = Quaternion.Euler(0, 0, 12 * Mathf.Sin(reactionTime * 13));
                pieces[1].localScale = Vector3.one * (1 + 0.12f * Mathf.Sin(reactionTime * 13));
            }
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void ReadHand()
        {
            Ray ray;
            bool closed;
            if (hands.TryGetJointPose(Handedness.Right, XRHandJointID.IndexTip, out Pose index) &&
                hands.TryGetJointPose(Handedness.Right, XRHandJointID.ThumbTip, out Pose thumb))
            {
                float gap = Vector3.Distance(index.position, thumb.position);
                closed = gap < (pinched ? 0.04f : 0.025f);
                Vector3 tip = trackingSpace.TransformPoint(index.position);
                ray = new Ray(view.transform.position, tip - view.transform.position);
            }
            else if (OVRPlugin.GetHandState(OVRPlugin.Step.Render, OVRPlugin.Hand.HandRight, ref handState) &&
                (handState.Status & OVRPlugin.HandStatus.HandTracked) != 0 &&
                (handState.Status & OVRPlugin.HandStatus.InputStateValid) != 0)
            {
                var pose = handState.PointerPose;
                Vector3 origin = trackingSpace.TransformPoint(pose.Position.FromFlippedZVector3f());
                Vector3 direction = trackingSpace.TransformDirection(pose.Orientation.FromFlippedZQuatf() * Vector3.forward);
                ray = new Ray(origin, direction);
                closed = (handState.Pinches & OVRPlugin.HandFingerPinch.Index) != 0;
            }
            else
            {
                if (!pointer.gameObject.activeSelf && !held && !pinched)
                    return;
                held = pinched = false;
                hovered = Outside;
                pointer.gameObject.SetActive(false);
                Refresh();
                return;
            }

            Point(ray, closed && !pinched, !closed && pinched);
            pinched = closed;
        }
#endif

        private void Point(Ray ray, bool pressed, bool released)
        {
            var plane = new Plane(transform.up, transform.position);
            int target = Outside;
            if (plane.Raycast(ray, out float distance))
            {
                Vector3 point = transform.InverseTransformPoint(ray.GetPoint(distance));
                target = Hit(point);
                pointer.localPosition = point + Vector3.up * 0.018f;
            }
            pointer.gameObject.SetActive(target != Outside);
            if (pressed)
            {
                held = false;
                if (target == cells.Length + ResetButton)
                {
                    ResetBoard();
                    return;
                }
                if (target >= cells.Length)
                {
                    selected = target - cells.Length;
                    status = "Choose a tile";
                }
                else if (target >= 0)
                {
                    int occupant = System.Array.IndexOf(locations, target);
                    if (selected == Empty && occupant != Empty)
                        selected = occupant;
                    held = selected != Empty;
                }
            }
            if (released && held)
            {
                held = false;
                if (target >= 0 && target < cells.Length)
                {
                    int occupant = System.Array.IndexOf(locations, target);
                    if (occupant == Empty || occupant == selected)
                    {
                        locations[selected] = target;
                        selected = Empty;
                        bool complete = locations[0] != Empty && locations[1] != Empty;
                        status = complete ? "Room ready! Drag to rearrange" : "Add the other piece";
                        reactionTime = 0.5f;
                    }
                    else
                    {
                        status = "Occupied. Choose another tile";
                    }
                }
            }

            if (target != hovered || pressed || released)
            {
                hovered = target;
                Refresh();
            }
        }

        private void ResetBoard()
        {
            locations[0] = locations[1] = selected = Empty;
            held = false;
            hovered = Outside;
            reactionTime = 0;
            pieces[0].localRotation = Quaternion.identity;
            pieces[1].localScale = Vector3.one;
            status = "Choose a robot or a plant";
            Refresh();
        }

        private static Vector3 CellPosition(int index)
        {
            return new Vector3((index % Columns - 2) * Spacing, 0, (index / Columns - 1) * Spacing);
        }

        private static Vector3 ButtonPosition(int index)
        {
            return new Vector3((index - 1) * 0.35f, 0, -0.57f);
        }

        private int Hit(Vector3 point)
        {
            int column = Mathf.FloorToInt(point.x / Spacing + 2.5f);
            int row = Mathf.FloorToInt(point.z / Spacing + 1.5f);
            if (column >= 0 && column < Columns && row >= 0 && row < Rows)
                return row * Columns + column;
            for (int i = 0; i < buttons.Length; i++)
            {
                Vector3 offset = point - ButtonPosition(i);
                if (Mathf.Abs(offset.x) < 0.15f && Mathf.Abs(offset.z) < 0.1f)
                    return cells.Length + i;
            }
            return Outside;
        }

        private void Refresh()
        {
            for (int i = 0; i < cells.Length; i++)
            {
                bool blocked = held && locations[1 - selected] == i;
                Color color = i == hovered ? (blocked ? Coral : Mint) : Tile;
                Paint(cells[i], color);
            }
            for (int i = 0; i < buttons.Length; i++)
                Paint(buttons[i], selected == i ? Mint : Slate);

            for (int i = 0; i < pieces.Length; i++)
            {
                int cell = locations[i];
                if (held && selected == i && hovered >= 0 && hovered < cells.Length &&
                    locations[1 - i] != hovered)
                    cell = hovered;
                pieces[i].gameObject.SetActive(cell != Empty);
                if (cell != Empty)
                    pieces[i].localPosition = CellPosition(cell) + Vector3.up * (held && selected == i ? 0.05f : 0.01f);
            }
        }

#if !UNITY_ANDROID || UNITY_EDITOR
        private void OnGUI()
        {
            if (view == null)
                return;
            var label = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = Mathf.Clamp(Screen.height / 38, 12, 28)
            };
            GUI.Label(new Rect(0, 0, Screen.width, Screen.height * 0.09f), status, label);
            GUI.Label(new Rect(0, Screen.height * 0.91f, Screen.width, Screen.height * 0.09f),
                "Select  /  Click a tile  /  Drag to move  /  R to reset" + (Application.isEditor ? "" : "  /  Esc to quit"), label);
        }
#endif

        private void Paint(Renderer renderer, Color color)
        {
            tint.SetColor("_Color", color);
            renderer.SetPropertyBlock(tint);
        }

        private Transform Shape(Transform parent, string title, PrimitiveType type, Vector3 position,
            Vector3 size, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = title;
            Destroy(part.GetComponent<Collider>());
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = size;
            Paint(part.GetComponent<Renderer>(), color);
            return part.transform;
        }

        private void BuildBoard()
        {
            Shape(transform, "Base", PrimitiveType.Cube, new Vector3(0, -0.035f, 0),
                new Vector3(1.29f, 0.05f, 0.79f), Slate);
            for (int i = 0; i < cells.Length; i++)
            {
                cells[i] = Shape(transform, "Tile " + i, PrimitiveType.Cube, CellPosition(i),
                    new Vector3(0.238f, 0.02f, 0.238f), Tile).GetComponent<Renderer>();
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i] = Shape(transform, "Button " + i, PrimitiveType.Cube, ButtonPosition(i),
                    new Vector3(0.3f, 0.025f, 0.2f), Slate).GetComponent<Renderer>();
            }
            pieces[0] = Robot();
            pieces[1] = Plant();
            for (int i = 0; i < pieces.Length; i++)
            {
                Transform icon = Instantiate(pieces[i], transform);
                icon.name += " icon";
                var originals = pieces[i].GetComponentsInChildren<Renderer>();
                var copies = icon.GetComponentsInChildren<Renderer>();
                for (int part = 0; part < originals.Length; part++)
                {
                    originals[part].GetPropertyBlock(tint);
                    copies[part].SetPropertyBlock(tint);
                }
                icon.localScale = Vector3.one * 0.56f;
                icon.localPosition = ButtonPosition(i) + Vector3.up * 0.014f;
            }
            for (int i = 0; i < 2; i++)
            {
                Transform bar = Shape(transform, "Reset", PrimitiveType.Cube,
                    ButtonPosition(ResetButton) + Vector3.up * 0.02f, new Vector3(0.12f, 0.012f, 0.022f), Coral);
                bar.localRotation = Quaternion.Euler(0, i == 0 ? 45 : -45, 0);
            }
            pointer = Shape(transform, "Pointer", PrimitiveType.Sphere, Vector3.zero, Vector3.one * 0.023f, Color.white);
        }

        private Transform Robot()
        {
            Transform robot = new GameObject("Element robot").transform;
            robot.SetParent(transform, false);
            Shape(robot, "Body", PrimitiveType.Cube, new Vector3(0, 0.061f, 0),
                new Vector3(0.1f, 0.09f, 0.08f), Mint);
            Shape(robot, "Head", PrimitiveType.Cube, new Vector3(0, 0.15f, 0),
                new Vector3(0.17f, 0.1f, 0.11f), Color.white);
            Shape(robot, "Visor", PrimitiveType.Cube, new Vector3(0, 0.15f, -0.056f),
                new Vector3(0.15f, 0.07f, 0.01f), Slate);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape(robot, "Eye", PrimitiveType.Sphere, new Vector3(side * 0.034f, 0.15f, -0.065f),
                    new Vector3(0.023f, 0.033f, 0.016f), Mint);
                Shape(robot, "Foot", PrimitiveType.Cube, new Vector3(side * 0.032f, 0.015f, -0.006f),
                    new Vector3(0.047f, 0.03f, 0.095f), Slate);
                Shape(robot, "Arm", PrimitiveType.Sphere, new Vector3(side * 0.072f, 0.065f, 0),
                    new Vector3(0.043f, 0.075f, 0.05f), Color.white);
            }
            Shape(robot, "Antenna", PrimitiveType.Cylinder, new Vector3(0, 0.218f, 0),
                new Vector3(0.009f, 0.019f, 0.009f), Slate);
            Shape(robot, "Beacon", PrimitiveType.Sphere, new Vector3(0, 0.24f, 0), Vector3.one * 0.036f, Coral);
            return robot;
        }

        private Transform Plant()
        {
            Transform plant = new GameObject("Plant").transform;
            plant.SetParent(transform, false);
            Shape(plant, "Pot", PrimitiveType.Cylinder, new Vector3(0, 0.044f, 0),
                new Vector3(0.11f, 0.044f, 0.11f), Coral);
            Shape(plant, "Rim", PrimitiveType.Cylinder, new Vector3(0, 0.087f, 0),
                new Vector3(0.13f, 0.012f, 0.13f), new Color(1, 0.72f, 0.47f));
            for (int side = -1; side <= 1; side++)
            {
                Transform leaf = Shape(plant, "Leaf", PrimitiveType.Sphere,
                    new Vector3(side * 0.033f, side == 0 ? 0.16f : 0.135f, 0),
                    new Vector3(0.044f, 0.125f, 0.04f), side == 0 ? Mint : new Color(0.25f, 0.68f, 0.37f));
                leaf.localRotation = Quaternion.Euler(0, 0, -side * 42);
            }
            return plant;
        }
    }
}
