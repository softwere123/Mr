using System;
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
        internal const int Stone = 2;
        public const int ExtraPlant = 3;
        public const int ItemCount = 6;
        private const float EdgeTolerance = 0.00001f;
        private readonly Vector3[] positions = new Vector3[ItemCount];
        private readonly bool[] placed = new bool[ItemCount];

        public VisitStage Stage { get; private set; } = VisitStage.Pond;
        public float Elapsed { get; private set; }
        public int ExtraPlants { get; private set; }
        public bool MovedPlant { get; private set; }
        public int NextPlant => Mathf.Min(ExtraPlant + ExtraPlants, ItemCount - 1);
        public char Section => Stage != VisitStage.Free ? 'A' : ExtraPlants == 0 ? 'B' : 'C';
        public static float Radius(int item) => item == Pond ? .19f : item == Stone ? .085f : .06f;

        public bool Has(int item) => item >= 0 && item < placed.Length && placed[item];
        public Vector3 Position(int item) => positions[item];

        public bool CanPlace(int item, Vector3 local)
        {
            if (item < 0 || item >= ItemCount || !Accepts(item))
                return false;
            return Fits(item, local);
        }

        private bool Fits(int item, Vector3 local)
        {
            float radius = Radius(item);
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

                float separation = radius + Radius(other);
                if (Vector3.Distance(local, positions[other]) < separation - EdgeTolerance)
                    return false;
            }
            return true;
        }

        public Vector3? SuggestSeat(Func<Vector3, bool> clearFloor)
        {
            if (Stage != VisitStage.Looking && Stage != VisitStage.Stone) return null;
            Vector3 direction = (positions[Pond] - positions[Plant]).normalized;
            for (int i = 0; i < 24; i++)
            {
                Vector3 offset = Quaternion.Euler(0, i * 15, 0) * direction;
                Vector3 candidate = positions[Pond] + offset * .28f;
                if (Fits(Stone, candidate) && clearFloor(candidate)) return candidate;
            }
            return null;
        }

        private bool Accepts(int item)
        {
            return (Stage == VisitStage.Pond && item == Pond) ||
                   (Stage == VisitStage.Plant && item == Plant) ||
                   (Stage == VisitStage.Stone && item == Stone) ||
                   (Stage == VisitStage.Free && item >= ExtraPlant && item <= NextPlant);
        }

        public bool Place(int item, Vector3 local)
        {
            if (!CanPlace(item, local))
                return false;

            local.y = 0f;
            if (item >= ExtraPlant)
            {
                if (!placed[item]) ExtraPlants++;
                else if (Vector3.Distance(local, positions[item]) > .05f) MovedPlant = true;
            }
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
