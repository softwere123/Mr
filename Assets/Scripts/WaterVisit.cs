using UnityEngine;

namespace MR
{
    public enum VisitStage
    {
        Pond, Plant, Arriving, Splashing, Looking, Stone, Sitting, Free
    }

    public sealed class WaterVisit
    {
        private const int Pond = 0;
        private const int Plant = 1;
        private const int Stone = 2;
        private const int ExtraPlant = 3;
        private const float EdgeTolerance = 0.00001f;
        private static readonly float[] Radii = { 0.19f, 0.06f, 0.085f, 0.06f };
        private readonly Vector3[] positions = new Vector3[Radii.Length];
        private readonly bool[] placed = new bool[Radii.Length];

        public VisitStage Stage { get; private set; } = VisitStage.Pond;
        public float Elapsed { get; private set; }

        public bool Has(int item) => item >= 0 && item < placed.Length && placed[item];
        public Vector3 Position(int item) => positions[item];

        public bool CanPlace(int item, Vector3 local)
        {
            if (item < 0 || item >= Radii.Length || !Accepts(item))
                return false;

            float radius = Radii[item];
            if (!(Mathf.Abs(local.x) + radius <= 0.65f + EdgeTolerance &&
                  Mathf.Abs(local.z) + radius <= 0.4f + EdgeTolerance))
                return false;

            local.y = 0f;
            if ((item == Plant || item == Stone) &&
                Vector3.Distance(local, positions[Pond]) > 0.30f + EdgeTolerance)
                return false;

            for (int other = 0; other < placed.Length; other++)
            {
                if (other == item || !placed[other])
                    continue;

                float separation = radius + Radii[other];
                if (Vector3.Distance(local, positions[other]) < separation - EdgeTolerance)
                    return false;
            }
            return true;
        }

        private bool Accepts(int item)
        {
            return (Stage == VisitStage.Pond && item == Pond) ||
                   (Stage == VisitStage.Plant && item == Plant) ||
                   (Stage == VisitStage.Stone && item == Stone) ||
                   (Stage == VisitStage.Free && item == ExtraPlant);
        }

        public bool Place(int item, Vector3 local)
        {
            if (!CanPlace(item, local))
                return false;

            local.y = 0f;
            positions[item] = local;
            placed[item] = true;
            switch (item)
            {
                case Pond: Enter(VisitStage.Plant); break;
                case Plant: Enter(VisitStage.Arriving); break;
                case Stone: Enter(VisitStage.Sitting); break;
            }
            return true;
        }

        public void Tick(float dt)
        {
            if (dt <= 0f)
                return;

            Elapsed += dt;
            if (Stage == VisitStage.Arriving && Elapsed >= 3f)
                Advance(VisitStage.Splashing, 3f);
            if (Stage == VisitStage.Splashing && Elapsed >= 4f)
                Advance(VisitStage.Looking, 4f);
            if (Stage == VisitStage.Looking && Elapsed >= 2f)
                Advance(VisitStage.Stone, 2f);
            if (Stage == VisitStage.Sitting && Elapsed >= 2f)
                Advance(VisitStage.Free, 2f);
        }

        private void Enter(VisitStage stage)
        {
            Stage = stage;
            Elapsed = 0f;
        }

        private void Advance(VisitStage stage, float duration)
        {
            Stage = stage;
            Elapsed -= duration;
        }
    }
}
