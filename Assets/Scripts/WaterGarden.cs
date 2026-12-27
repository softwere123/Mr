using Meta.XR.MRUtilityKit;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Hands;

namespace MR
{
    public sealed class WaterGarden : MonoBehaviour
    {
        [SerializeField] private GameObject headsetRig;
        [SerializeField] private bool useAutoHand;
        [SerializeField, HideInInspector] private GameObject autoHandPrefab;
        private WaterGardenAutoHand autoHand;
        public WaterVisit Game { get; private set; }
        public bool PreviewValid { get; private set; }
        public int PreviewItem => dragging ? selected : -1;

        private Camera view;
        private WaterGardenView garden;
        private Transform cursor;
        private TextMesh prompt;
        private int selected = -1;
        private bool dragging;
        private bool pinched;
        private bool usingTouch;
        private bool hasTarget;
        private Vector3 target;
        private MRUK roomData;
        private MRUKRoom room;
        private Transform trackingSpace;
        private HandTracking hands;
        private OVRPlugin.HandState handState;
        private float messageUntil;
        private string message;
        private Vector3? suggestedSeat;
        private bool seatChecked;

        private void Start()
        {
            view = Camera.main;
            if (Application.platform == RuntimePlatform.Android)
                StartHeadset();
            else
                StartDesktop();

            Game = new WaterVisit();
            garden = new WaterGardenView(transform);
            if (useAutoHand && autoHandPrefab != null)
                autoHand = new WaterGardenAutoHand(autoHandPrefab, transform, Point, Cancel);
            cursor = Shape("Pointer", PrimitiveType.Sphere, Vector3.zero, Vector3.one * .024f, Color.white);
            cursor.gameObject.SetActive(false);
            prompt = new GameObject("Guide").AddComponent<TextMesh>();
            prompt.transform.SetParent(view.transform, false);
            prompt.anchor = TextAnchor.MiddleCenter;
            prompt.alignment = TextAlignment.Center;
            prompt.fontSize = 72;
            prompt.characterSize = .0025f;
            prompt.color = new Color(.96f, .99f, 1f);
            prompt.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            prompt.transform.localPosition = new Vector3(0, roomData == null ? .22f : .32f, 1f);
            prompt.transform.localScale = Vector3.one * 1.65f;
            Draw();
        }

        private void StartHeadset()
        {
            view.gameObject.SetActive(false);
            var rig = Instantiate(headsetRig).GetComponent<OVRCameraRig>();
            var manager = rig.GetComponent<OVRManager>();
            manager.trackingOriginType = OVRManager.TrackingOrigin.FloorLevel;
            manager.isInsightPassthroughEnabled = true;
            rig.gameObject.AddComponent<OVRPassthroughLayer>();
            view = rig.centerEyeAnchor.GetComponent<Camera>();
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.clear;
            trackingSpace = rig.trackingSpace;
            hands = GetComponent<HandTracking>();
            var loader = new GameObject("Room data");
            loader.SetActive(false);
            roomData = loader.AddComponent<MRUK>();
            roomData.SceneSettings = new MRUK.MRUKSettings();
            loader.SetActive(true);
        }

        private void StartDesktop()
        {
            view.orthographic = false;
            view.fieldOfView = 34;
            view.nearClipPlane = .05f;
            view.transform.position = new Vector3(0, 1.85f, -1.75f);
            view.transform.LookAt(new Vector3(0, 0, -.02f));
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(.12f, .21f, .25f);
            BuildRoom();
        }

        private void Update()
        {
            if (roomData != null)
            {
                if (room == null && !FindFloor())
                {
                    prompt.text = "Allow room access and scan the floor";
                    return;
                }
                ReadInput();
            }
            else
            {
                var keyboard = Keyboard.current;
                if (keyboard?.rKey.wasPressedThisFrame == true)
                    ResetVisit();
                if (keyboard?.escapeKey.wasPressedThisFrame == true && !Application.isEditor)
                    Application.Quit();
                var mouse = Mouse.current;
                if (mouse != null)
                    Point(view.ScreenPointToRay(mouse.position.ReadValue()),
                        mouse.leftButton.wasPressedThisFrame, mouse.leftButton.wasReleasedThisFrame);
            }

            Game.Tick(Time.deltaTime);
            Draw();
        }

        private void ResetVisit()
        {
            Cancel();
            Game = new WaterVisit();
            messageUntil = 0;
        }

        private bool FindFloor()
        {
            if (!roomData.IsInitialized)
                return false;
            var currentRoom = roomData.GetCurrentRoom();
            if (currentRoom == null || currentRoom.FloorAnchors.Count == 0)
                return false;

            var forward = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < .9f)
                return false;
            Vector3 center = view.transform.position + forward * 1.35f;
            foreach (var floor in currentRoom.FloorAnchors)
            {
                center.y = floor.transform.position.y;
                if (!currentRoom.IsPositionInRoom(center + Vector3.up * .05f))
                    continue;
                room = currentRoom;
                transform.SetPositionAndRotation(center, Quaternion.LookRotation(forward));
                return true;
            }
            return false;
        }

        private void ReadInput()
        {
            Ray ray;
            bool closed;
            const OVRInput.Controller right = OVRInput.Controller.RTouch;
            bool tracked = OVRInput.IsControllerConnected(right) &&
                OVRInput.GetControllerPositionTracked(right) &&
                OVRInput.GetControllerOrientationTracked(right);
            if (tracked != usingTouch)
            {
                Cancel();
                usingTouch = tracked;
            }
            if (usingTouch)
            {
                var position = OVRInput.GetLocalControllerPosition(right);
                var rotation = OVRInput.GetLocalControllerRotation(right);
                ray = new Ray(trackingSpace.TransformPoint(position),
                    trackingSpace.TransformDirection(rotation * Vector3.forward));
                closed = OVRInput.Get(OVRInput.Button.PrimaryIndexTrigger, right);
            }
            else if (hands.TryGetJointPose(Handedness.Right, XRHandJointID.IndexTip, out Pose index) &&
                hands.TryGetJointPose(Handedness.Right, XRHandJointID.ThumbTip, out Pose thumb))
            {
                closed = Vector3.Distance(index.position, thumb.position) < (pinched ? .04f : .025f);
                ray = new Ray(view.transform.position, trackingSpace.TransformPoint(index.position) - view.transform.position);
            }
            else if (OVRPlugin.GetHandState(OVRPlugin.Step.Render, OVRPlugin.Hand.HandRight, ref handState) &&
                (handState.Status & OVRPlugin.HandStatus.HandTracked) != 0 &&
                (handState.Status & OVRPlugin.HandStatus.InputStateValid) != 0)
            {
                var pose = handState.PointerPose;
                ray = new Ray(trackingSpace.TransformPoint(pose.Position.FromFlippedZVector3f()),
                    trackingSpace.TransformDirection(pose.Orientation.FromFlippedZQuatf() * Vector3.forward));
                closed = (handState.Pinches & OVRPlugin.HandFingerPinch.Index) != 0;
            }
            else
            {
                Cancel();
                return;
            }

            ProcessHandRay(ray, closed);
        }

        private void ProcessHandRay(Ray ray, bool closed)
        {
            if (!usingTouch && autoHand != null && autoHand.Held)
                autoHand.Update(ray, closed);
            else if (!usingTouch && autoHand != null && closed && !pinched && TryGrabPlant(ray))
                autoHand.Grab(garden.PlacedObject(selected), ray);
            else
                Point(ray, closed && !pinched, !closed && pinched);
            pinched = closed;
        }

        private bool TryGrabPlant(Ray ray)
        {
            if (Game.Stage != VisitStage.Free || !new Plane(transform.up, transform.position).Raycast(ray, out float distance))
                return false;
            Vector3 local = transform.InverseTransformPoint(ray.GetPoint(distance));
            int plant = PlantAt(local);
            if (plant < 0) return false;
            selected = plant;
            return true;
        }

        private int PlantAt(Vector3 local)
        {
            for (int i = WaterVisit.ExtraPlant; i < WaterVisit.ItemCount; i++)
                if (Game.Has(i) && Vector3.Distance(Game.Position(i), local) <= .08f)
                    return i;
            return -1;
        }

        private void Cancel()
        {
            autoHand?.Cancel();
            selected = -1;
            dragging = pinched = hasTarget = PreviewValid = false;
            if (cursor) cursor.gameObject.SetActive(false);
        }

        private void OnDisable() => Cancel();

        private int ActiveItem()
        {
            switch (Game.Stage)
            {
                case VisitStage.Pond: return 0;
                case VisitStage.Plant: return 1;
                case VisitStage.Stone: return 2;
                case VisitStage.Free: return Game.NextPlant;
                default: return -1;
            }
        }

        private void Point(Ray ray, bool pressed, bool released)
        {
            hasTarget = new Plane(transform.up, transform.position).Raycast(ray, out float distance);
            if (hasTarget)
            {
                target = transform.InverseTransformPoint(ray.GetPoint(distance));
                target.y = 0;
                cursor.localPosition = target + Vector3.up * .035f;
            }
            cursor.gameObject.SetActive(hasTarget);
            int item = ActiveItem();
            if (pressed && hasTarget && item >= 0)
            {
                Vector3 offset = target - garden.ButtonPosition(Mathf.Min(item, WaterVisit.ExtraPlant));
                if (Mathf.Abs(offset.x) < .125f && Mathf.Abs(offset.z) < .09f)
                    selected = item;
                if (Game.Stage == VisitStage.Free)
                {
                    int plant = PlantAt(target);
                    if (plant >= 0) selected = plant;
                }
                if (selected == item || Game.Stage == VisitStage.Free && selected >= WaterVisit.ExtraPlant)
                {
                    dragging = true;
                    messageUntil = 0;
                }
            }

            string obstruction = dragging && hasTarget ? FloorObstruction(selected, target) : null;
            PreviewValid = dragging && hasTarget && Game.CanPlace(selected, target) && obstruction == null;
            if (!released || !dragging)
                return;
            dragging = false;
            if (PreviewValid && Game.Place(selected, target))
            {
                selected = -1;
                messageUntil = 0;
            }
            else if (hasTarget && target.z > -.42f)
            {
                message = obstruction ?? (Game.Stage == VisitStage.Free ? "Leave space between plants" : "Try the pond's edge");
                messageUntil = Time.time + 1.4f;
            }
            PreviewValid = false;
        }

        private string FloorObstruction(int item, Vector3 point)
        {
            float radius = WaterVisit.Radius(item);
            if (room == null)
            {
                float x = Mathf.Max(0, Mathf.Abs(point.x - .61f) - .18f);
                float z = Mathf.Max(0, Mathf.Abs(point.z - .34f) - .17f);
                return x * x + z * z < radius * radius ? "Furniture in the way" : null;
            }

            Vector3 world = transform.TransformPoint(point) + Vector3.up * .05f;
            if (room.IsPositionInSceneVolume(world, false, radius))
                return "Furniture in the way";
            for (int i = 0; i < 8; i++)
            {
                float angle = i * Mathf.PI / 4;
                Vector3 edge = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                if (!room.IsPositionInRoom(world + edge))
                    return "Move farther from the wall";
            }
            return null;
        }

        public bool SeatIsClear(Vector3 point) => FloorObstruction(WaterVisit.Stone, point) == null;

        private void Draw()
        {
            if (Game.Stage != VisitStage.Looking && Game.Stage != VisitStage.Stone)
            {
                suggestedSeat = null;
                seatChecked = false;
            }
            else if (!seatChecked || suggestedSeat.HasValue && !SeatIsClear(suggestedSeat.Value))
            {
                suggestedSeat = Game.SuggestSeat(SeatIsClear);
                seatChecked = true;
            }
            bool greeting = hasTarget && !dragging && Vector3.Distance(target, garden.RobotPosition) < .15f;
            garden.Render(Game, dragging && hasTarget ? selected : -1, target, PreviewValid, Time.time, greeting, suggestedSeat);
            var instruction = Game.Section + "  " + Guide();
            if (prompt.text != instruction)
                prompt.text = instruction;
        }

        private string Guide()
        {
            if (messageUntil > Time.time)
                return message;
            if (dragging)
                return PreviewValid ? "Release to place" : "Move until the ring turns teal";
            if (selected >= 0)
                return "Choose a spot and release";
            switch (Game.Stage)
            {
                case VisitStage.Pond:
                    if (roomData == null) return "Drag the pond from my tile";
                    if (!hasTarget) return "Point to the pond by my feet";
                    return usingTouch ? "Hold the trigger on the pond" : "Pinch and hold the pond";
                case VisitStage.Plant: return "Plant a reed beside the pond";
                case VisitStage.Arriving: return "Follow me with your pointer";
                case VisitStage.Splashing: return "Watch me splash!";
                case VisitStage.Looking: return suggestedSeat.HasValue ? "Find my golden ring" : "Look for clear ground by the pond";
                case VisitStage.Stone: return suggestedSeat.HasValue ? "Place my seat on the gold ring" : "Place my seat on clear ground";
                case VisitStage.Sitting: return "Watch me sit down";
                default:
                    if (Game.ExtraPlants == 0) return "Plant a reed clear of furniture";
                    if (Game.ExtraPlants == 1) return "Plant a reed beside my seat";
                    if (Game.ExtraPlants == 2) return "Add a reed to my resting spot";
                    if (!Game.MovedPlant) return roomData == null ? "Drag a reed to shade my seat" : "Move a reed to shade my seat";
                    return roomData == null ? "Decorate freely   /   R to restart" : "Decorate freely";
            }
        }

        private Transform Shape(string name, PrimitiveType type, Vector3 position, Vector3 size, Color color)
        {
            var obj = GameObject.CreatePrimitive(type);
            obj.name = name;
            Destroy(obj.GetComponent<Collider>());
            obj.transform.SetParent(transform, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = size;
            var properties = new MaterialPropertyBlock();
            properties.SetColor("_Color", color);
            obj.GetComponent<Renderer>().SetPropertyBlock(properties);
            return obj.transform;
        }

        private void BuildRoom()
        {
            var wood = new Color(.82f, .62f, .42f);
            var dark = new Color(.42f, .29f, .22f);
            var cream = new Color(.96f, .89f, .72f);
            var linen = new Color(.48f, .61f, .55f);
            for (int i = -6; i <= 6; i++)
            {
                var tint = wood * (1f - .045f * (i % 3));
                Shape("Floorboard", PrimitiveType.Cube, new Vector3(0, -.033f, i * .18f),
                    new Vector3(3.6f, .04f, .178f), tint);
            }
            Shape("Wall", PrimitiveType.Cube, new Vector3(0, .57f, .91f),
                new Vector3(3.6f, 1.2f, .06f), linen);
            Shape("Skirting", PrimitiveType.Cube, new Vector3(0, .052f, .86f),
                new Vector3(3.6f, .1f, .04f), cream);
            Shape("Rug", PrimitiveType.Cylinder, new Vector3(0, -.007f, -.04f),
                new Vector3(1.58f, .006f, 1.04f), new Color(.89f, .82f, .65f));
            Shape("Sofa", PrimitiveType.Cube, new Vector3(-.99f, .15f, .26f),
                new Vector3(.56f, .29f, .79f), linen);
            Shape("Sofa back", PrimitiveType.Cube, new Vector3(-1.19f, .35f, .26f),
                new Vector3(.16f, .49f, .8f), linen);
            for (int side = -1; side <= 1; side += 2)
            {
                Shape("Armrest", PrimitiveType.Cube, new Vector3(-.99f, .23f, .26f + side * .35f),
                    new Vector3(.56f, .15f, .1f), linen);
                Shape("Cushion", PrimitiveType.Cube, new Vector3(-.94f, .31f, .26f + side * .15f),
                    new Vector3(.32f, .08f, .28f), side == 1 ? cream : new Color(.95f, .55f, .34f))
                    .localRotation = Quaternion.Euler(0, 0, -12);
            }
            Shape("Table", PrimitiveType.Cube, new Vector3(.61f, .29f, .34f),
                new Vector3(.36f, .06f, .34f), wood);
            foreach (int x in new[] { -1, 1 })
                foreach (int z in new[] { -1, 1 })
                    Shape("Leg", PrimitiveType.Cube, new Vector3(.61f + x * .14f, .13f, .34f + z * .13f),
                        new Vector3(.042f, .27f, .042f), dark);
            Shape("Book", PrimitiveType.Cube, new Vector3(.6f, .34f, .34f),
                new Vector3(.17f, .04f, .21f), new Color(.82f, .34f, .22f)).localRotation = Quaternion.Euler(0, 18, 0);
            Shape("Cup", PrimitiveType.Cylinder, new Vector3(.7f, .37f, .26f),
                new Vector3(.071f, .05f, .071f), cream);
        }
    }
}
