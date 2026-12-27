using UnityEngine;
using UnityEngine.Rendering;

namespace MR
{
    public sealed class WaterGardenView
    {
        private static readonly Color Ink = new Color(0.08f, 0.16f, 0.24f);
        private static readonly Color Foam = new Color(0.78f, 1f, 0.98f);
        private static readonly Color Aqua = new Color(0.15f, 0.95f, 0.85f);
        private static readonly Color Blue = new Color(0.12f, 0.56f, 0.86f);
        private static readonly Color Gold = new Color(1f, 0.67f, 0.22f);
        private readonly MaterialPropertyBlock paint = new MaterialPropertyBlock();
        private readonly Transform[] objects = new Transform[WaterVisit.ItemCount];
        private readonly Transform[] buttons = new Transform[4];
        private readonly Transform[] ripples = new Transform[3];
        private readonly Transform[] drops = new Transform[10];
        private readonly Transform[] arms = new Transform[2];
        private readonly Transform[] feet = new Transform[2];
        private readonly Transform[] eyes = new Transform[2];
        private readonly Transform robot;
        private readonly Transform head;
        private readonly Transform body;
        private readonly Transform marker;
        private readonly Transform preview;
        private readonly Transform[] ghosts = new Transform[4];
        private readonly Transform[] outline = new Transform[32];
        private int previousItem = -1;
        private bool previousValid;
        private int highlightedButton = -1;
        private float waterTime;
        private readonly float[] growthStart = new float[WaterVisit.ItemCount];
        public Vector3 RobotPosition => robot.localPosition;
        public Transform PlacedObject(int item) => objects[item];

        public WaterGardenView(Transform root)
        {
            for (int i = 0; i < objects.Length; i++)
            {
                objects[i] = Decoration(root, i);
                objects[i].gameObject.SetActive(false);
                if (i >= buttons.Length) continue;
                buttons[i] = Part(root, "Palette " + i, PrimitiveType.Cube, ButtonPosition(i),
                    new Vector3(0.235f, 0.018f, 0.16f), Ink);
                Transform icon = Decoration(root, i);
                icon.localPosition = ButtonPosition(i) + Vector3.up * 0.012f;
                icon.localScale = Vector3.one * (i == 0 ? 0.36f : 0.64f);
                icon.SetParent(buttons[i], true);
            }

            for (int i = 0; i < ripples.Length; i++)
            {
                ripples[i] = Group(objects[0], "Water ring");
                Disc(ripples[i], 0, 1, 0.008f, Foam);
                Disc(ripples[i], 0.005f, 0.965f, 0.007f, Blue);
            }

            preview = Group(root, "Placement preview");
            for (int i = 0; i < ghosts.Length; i++)
            {
                ghosts[i] = Decoration(preview, i);
                ghosts[i].localPosition = Vector3.up * 0.027f;
                ghosts[i].gameObject.SetActive(false);
            }
            for (int i = 0; i < outline.Length; i++)
            {
                float angle = i * Mathf.PI * 2 / outline.Length;
                outline[i] = Part(preview, "Placement edge", PrimitiveType.Cube, Vector3.zero,
                    Vector3.one, Aqua);
                outline[i].localRotation = Quaternion.Euler(0, angle * Mathf.Rad2Deg, 0);
            }
            preview.gameObject.SetActive(false);
            marker = Group(root, "Suggested seat");
            for (int i = 0; i < 12; i++)
            {
                float angle = i * Mathf.PI / 6;
                Ball(marker, "Seat glint", new Vector3(Mathf.Sin(angle) * 0.084f, 0.009f,
                    Mathf.Cos(angle) * 0.084f), Vector3.one * 0.012f, Gold);
            }
            robot = Group(root, "Water robot");
            body = Group(robot, "Body");
            head = Group(body, "Head");
            BuildRobot();
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i] = Ball(root, "Splash", Vector3.zero, new Vector3(0.016f, 0.026f, 0.016f),
                    i % 2 == 0 ? Foam : Aqua);
                drops[i].gameObject.SetActive(false);
            }
        }

        public Vector3 ButtonPosition(int item)
        {
            return new Vector3((item - 1.5f) * 0.29f, 0, -0.53f);
        }

        private static Transform Group(Transform parent, string name)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        private void Tint(Transform part, Color color)
        {
            paint.SetColor("_Color", color);
            part.GetComponent<Renderer>().SetPropertyBlock(paint);
        }

        private Transform Part(Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 size, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.Destroy(part.GetComponent<Collider>());
            Transform t = part.transform;
            t.SetParent(parent, false);
            t.localPosition = position;
            t.localScale = size;
            Renderer renderer = part.GetComponent<Renderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            Tint(t, color);
            return t;
        }

        private Transform Ball(Transform parent, string name, Vector3 position, Vector3 size, Color tint)
        {
            return Part(parent, name, PrimitiveType.Sphere, position, size, tint);
        }

        private void Disc(Transform parent, float height, float radius, float thickness, Color color)
        {
            Part(parent, "Layer", PrimitiveType.Cylinder, Vector3.up * height,
                new Vector3(radius * 2, thickness * 0.5f, radius * 2), color);
        }

        private Transform Decoration(Transform parent, int item)
        {
            Transform piece = Group(parent, "Water garden " + item);
            if (item == 0)
            {
                Disc(piece, 0.006f, 0.19f, 0.012f, new Color(0.11f, 0.44f, 0.55f));
                Disc(piece, 0.013f, 0.184f, 0.006f, Aqua);
                Disc(piece, 0.017f, 0.173f, 0.004f, new Color(0.11f, 0.72f, 0.85f));
                Disc(piece, 0.020f, 0.14f, 0.003f, Blue);
                for (int i = 0; i < 5; i++)
                {
                    float angle = i * 1.38f;
                    Ball(piece, "Light on water", new Vector3(Mathf.Sin(angle) * 0.154f, 0.022f,
                        Mathf.Cos(angle) * 0.154f), new Vector3(0.035f, 0.003f, 0.008f), Foam)
                        .localRotation = Quaternion.Euler(0, -angle * Mathf.Rad2Deg, 0);
                }
            }
            else if (item == 2)
            {
                Ball(piece, "River stone", Vector3.up * 0.036f, new Vector3(0.17f, 0.09f, 0.16f),
                    new Color(0.46f, 0.53f, 0.64f));
                Ball(piece, "Seat", Vector3.up * 0.069f, new Vector3(0.14f, 0.037f, 0.135f),
                    new Color(0.73f, 0.79f, 0.84f));
                Ball(piece, "Pebble", new Vector3(0.053f, 0.047f, -0.02f),
                    new Vector3(0.036f, 0.015f, 0.024f), Foam);
            }
            else
            {
                Disc(piece, 0.009f, 0.057f, 0.018f, new Color(0.06f, 0.35f, 0.33f));
                for (int i = 0; i < 7; i++)
                {
                    Transform stem = Group(piece, "Reed");
                    stem.localRotation = Quaternion.Euler(0, i * 137.5f, i == 0 ? 0 : 24 + i * 4);
                    float height = 0.15f - i * 0.012f;
                    Ball(stem, "Leaf", Vector3.up * (height / 2 + 0.013f),
                        new Vector3(0.026f, height, 0.014f),
                        i % 2 == 0 ? new Color(0.22f, 0.75f, 0.48f) : new Color(0.56f, 0.91f, 0.37f));
                }
                Ball(piece, "Bud", Vector3.up * 0.164f, Vector3.one * 0.033f,
                    item == 1 ? Gold : new Color(1f, 0.45f, 0.58f));
            }
            return piece;
        }

        private void BuildRobot()
        {
            Ball(body, "Suit", Vector3.up * 0.076f, new Vector3(0.102f, 0.11f, 0.088f), Blue);
            Ball(body, "Chest", new Vector3(0, 0.075f, -0.032f), new Vector3(0.074f, 0.076f, 0.034f), Foam);
            Ball(body, "Water core", new Vector3(0, 0.074f, -0.05f), Vector3.one * 0.024f, Aqua);
            head.localPosition = Vector3.up * 0.163f;
            Ball(head, "Helmet", Vector3.zero, new Vector3(0.175f, 0.143f, 0.14f), Foam);
            Ball(head, "Visor trim", new Vector3(0, 0, -0.038f), new Vector3(0.159f, 0.107f, 0.091f), Blue);
            Ball(head, "Screen", new Vector3(0, 0, -0.047f), new Vector3(0.147f, 0.094f, 0.084f), Ink);
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                eyes[i] = Ball(head, "Eye", new Vector3(side * 0.031f, 0.004f, -0.085f),
                    new Vector3(0.019f, 0.033f, 0.009f), Aqua);
                Ball(head, "Ear", new Vector3(side * 0.081f, -0.004f, 0),
                    new Vector3(0.027f, 0.053f, 0.047f), Blue);
                arms[i] = Group(body, "Arm");
                arms[i].localPosition = new Vector3(side * 0.053f, 0.091f, 0);
                Ball(arms[i], "Sleeve", new Vector3(0, -0.025f, 0),
                    new Vector3(0.032f, 0.066f, 0.036f), Foam);
                Ball(arms[i], "Glove", new Vector3(0, -0.057f, 0), Vector3.one * 0.036f, Blue);
                feet[i] = Ball(robot, "Boot", new Vector3(side * 0.029f, 0.018f, -0.013f),
                    new Vector3(0.044f, 0.035f, 0.067f), Ink);
            }
            Ball(head, "Smile", new Vector3(0, -0.021f, -0.085f), new Vector3(0.021f, 0.006f, 0.005f), Foam);
            Disc(head, 0.078f, 0.006f, 0.031f, Blue);
            Ball(head, "Beacon", Vector3.up * 0.099f, Vector3.one * 0.033f, Gold);
        }

        public void Render(WaterVisit game, int previewItem, Vector3 previewPosition, bool valid, float time, bool greeting)
        {
            int active = game.Stage == VisitStage.Pond ? 0 : game.Stage == VisitStage.Plant ? 1 :
                game.Stage == VisitStage.Stone ? 2 : game.Stage == VisitStage.Free ? 3 : -1;
            for (int i = 0; i < objects.Length; i++)
            {
                bool placed = game.Has(i);
                if (objects[i].gameObject.activeSelf != placed)
                {
                    objects[i].gameObject.SetActive(placed);
                    if (i == 0) waterTime = time;
                    growthStart[i] = time;
                }
                if (placed)
                {
                    objects[i].localPosition = game.Position(i);
                    if (i == 1 || i >= WaterVisit.ExtraPlant)
                    {
                        float age = time - growthStart[i];
                        objects[i].localScale = new Vector3(1, Mathf.SmoothStep(0.1f, 1, age / 0.85f), 1);
                    }
                }
                if (i < buttons.Length && highlightedButton != active)
                    Tint(buttons[i], i == active ? new Color(0.12f, 0.62f, 0.55f) : Ink);
            }
            highlightedButton = active;
            DrawPreview(Mathf.Min(previewItem, WaterVisit.ExtraPlant), previewPosition, valid);
            marker.gameObject.SetActive(game.Stage == VisitStage.Looking || game.Stage == VisitStage.Stone);
            bool splashing = game.Stage == VisitStage.Splashing;
            for (int i = 0; i < drops.Length; i++)
                drops[i].gameObject.SetActive(splashing);
            AnimateRobot(game, time, greeting);
            if (!game.Has(0)) return;
            float wave = time - waterTime;
            for (int i = 0; i < ripples.Length; i++)
            {
                float phase = Mathf.Repeat(wave * (splashing ? 1.3f : 0.69f) + i / 3f, 1);
                float radius = Mathf.Lerp(0.04f, 0.14f, phase);
                if (i > 0) radius *= 0.6f;
                ripples[i].localPosition = Vector3.up * (0.024f + i * 0.0005f);
                ripples[i].localScale = new Vector3(radius, 0.15f, radius);
            }
        }

        private void DrawPreview(int item, Vector3 position, bool valid)
        {
            preview.gameObject.SetActive(item >= 0);
            if (item < 0) return;
            preview.localPosition = position;
            if (item == previousItem && previousValid == valid) return;
            previousItem = item;
            previousValid = valid;
            for (int i = 0; i < ghosts.Length; i++)
                ghosts[i].gameObject.SetActive(i == item);
            float radius = WaterVisit.Radius(item) + 0.01f;
            for (int i = 0; i < outline.Length; i++)
            {
                float angle = i * Mathf.PI * 2 / outline.Length;
                outline[i].localPosition = new Vector3(Mathf.Sin(angle) * radius, 0.019f, Mathf.Cos(angle) * radius);
                outline[i].localScale = new Vector3(radius * 0.2f, 0.014f, 0.016f);
                Tint(outline[i], valid ? Aqua : new Color(1, 0.12f, 0.15f));
            }
        }

        private void AnimateRobot(WaterVisit game, float time, bool greeting)
        {
            Vector3 pond = game.Position(0);
            Vector3 shore = pond;
            bool looking = game.Stage == VisitStage.Looking || game.Stage == VisitStage.Stone;
            if (looking)
            {
                Vector3 direction = (pond - game.Position(1)).normalized;
                for (int i = 0; i < 24; i++)
                {
                    Vector3 candidate = pond + Quaternion.Euler(0, i * 15, 0) * direction * 0.28f;
                    if (Mathf.Abs(candidate.x) <= 0.565f && Mathf.Abs(candidate.z) <= 0.315f &&
                        Vector3.Distance(candidate, game.Position(1)) >= 0.145f)
                    {
                        shore = candidate;
                        break;
                    }
                }
            }
            marker.localPosition = shore + Vector3.up * (0.003f + 0.004f * Mathf.Sin(time * 4));
            float elapsed = game.Elapsed;
            bool walking = game.Stage == VisitStage.Arriving;
            bool splash = game.Stage == VisitStage.Splashing;
            bool seated = game.Has(2);
            float before = walking ? 1 - Mathf.SmoothStep(0, 1, elapsed / 3) : 0;
            float sit = seated ? (game.Stage == VisitStage.Sitting ? Mathf.SmoothStep(0, 1, elapsed / 1.6f) : 1) : 0;
            Vector3 approach = new Vector3(pond.x, 0, 0.43f);
            Vector3 location = Vector3.Lerp(pond, approach, before);
            if (game.Stage == VisitStage.Pond)
                location = new Vector3(-.435f, 0, -.25f);
            if (game.Stage == VisitStage.Plant)
                location = approach;
            if (seated) location = Vector3.Lerp(pond, game.Position(2), sit);
            float beat = Mathf.Sin(time * 9);
            float bounce = walking ? Mathf.Abs(beat) * 0.018f : splash ? Mathf.Abs(beat) * 0.027f : 0;
            robot.localPosition = location + Vector3.up * (0.015f + bounce + sit * 0.062f);
            Vector3 facing = seated ? (pond - game.Position(2)).normalized : Vector3.back;
            bool guiding = game.Stage == VisitStage.Pond || game.Stage == VisitStage.Plant;
            if (guiding)
                facing = (ButtonPosition(game.Stage == VisitStage.Pond ? 0 : 1) - location).normalized;
            robot.localRotation = Quaternion.LookRotation(-facing);
            body.localPosition = Vector3.up * (0.003f * Mathf.Sin(time * 3) - sit * 0.022f);
            head.localRotation = looking ? Quaternion.LookRotation(pond - shore) * Quaternion.Euler(-18, 0, 0)
                : Quaternion.Euler(sit * 12, 0, beat * (splash ? 6 : 1));
            for (int i = 0; i < 2; i++)
            {
                float side = i == 0 ? -1 : 1;
                arms[i].localRotation = Quaternion.Euler(walking ? side * beat * 35 : 0, 0,
                    side * (splash ? 65 + beat * 34 : 17));
                if (greeting && !splash && side > 0)
                    arms[i].localRotation = Quaternion.Euler(0, 0, 110 + beat * 24);
                if (guiding && side > 0)
                    arms[i].localRotation = Quaternion.Euler(55 + beat * 8, 0, 15);
                feet[i].localPosition = new Vector3(side * 0.029f,
                    0.018f + (walking || splash ? Mathf.Max(0, side * beat) * 0.035f : 0) - sit * 0.068f,
                    -0.013f - sit * 0.095f);
                eyes[i].localScale = new Vector3(0.019f, Mathf.Repeat(time, 3.5f) < 0.13f ? 0.006f : 0.033f, 0.009f);
            }
            if (!splash) return;
            for (int i = 0; i < drops.Length; i++)
            {
                float phase = Mathf.Repeat(time * 1.75f + i * 0.17f, 1);
                Vector3 radial = Quaternion.Euler(0, i * 137.5f, 0) * Vector3.forward;
                drops[i].localPosition = pond + radial * (0.055f + phase * 0.11f) +
                    Vector3.up * (0.026f + 0.14f * Mathf.Sin(phase * Mathf.PI));
            }
        }
    }
}
