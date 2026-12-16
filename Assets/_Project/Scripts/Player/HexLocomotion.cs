using System;
using HexaWarrior.World;
using UnityEngine;

namespace HexaWarrior.Player
{
    public enum MoveState { Walking, Wading, Swimming, Climbing }

    [Serializable]
    public sealed class MoveSettings
    {
        [Min(0f)] public float walkSpeed = 6f;
        [Min(0f)] public float sprintSpeed = 14f;
        [Range(0f, 1f)] public float wadeFactor = 0.7f;
        [Range(0f, 1f)] public float swimFactor = 0.45f;
        [Min(0f)] public float climbSpeed = 2.5f;
        [Min(0f)] public float fallSpeed = 9f;
        [Tooltip("Highest ledge you can walk up without climbing.")]
        [Min(0f)] public float stepHeight = 0.65f;
        [Tooltip("How far below the water surface the feet hang while swimming.")]
        [Min(0f)] public float swimDepth = 0.9f;
        [Min(0f)] public float bodyRadius = 0.35f;
    }

    /// <summary>Walking, swimming and climbing over the hex heights, without physics.</summary>
    public static class HexLocomotion
    {
        private const float MaxSubStep = 0.2f;

        /// <param name="direction">Flat and normalised, or zero when there is no input.</param>
        public static MoveState Move(ref Vector3 position, Vector3 direction, bool sprint, bool climb,
            float deltaTime, HexWorldConfig world, MoveSettings settings)
        {
            MoveState state = StateAt(position, world);
            float speed = sprint ? settings.sprintSpeed : settings.walkSpeed;
            if (state == MoveState.Wading) speed *= settings.wadeFactor;
            if (state == MoveState.Swimming) speed *= settings.swimFactor;

            float distance = direction == Vector3.zero ? 0f : speed * deltaTime;
            int steps = Mathf.Max(1, Mathf.CeilToInt(distance / MaxSubStep));
            bool climbing = false;

            for (int i = 0; i < steps && distance > 0f; i++)
            {
                Vector3 step = direction * (distance / steps);
                if (TryStep(ref position, step, world, settings)) continue;

                if (climb)
                {
                    float ledge = StandHeight(Ahead(position + step, direction, settings), world, settings);
                    position.y = Mathf.Min(ledge, position.y + settings.climbSpeed * deltaTime);
                    climbing = true;
                    break;
                }

                // Blocked: slide along the wall on whichever axis is still free.
                if (!TryStep(ref position, new Vector3(step.x, 0f, 0f), world, settings))
                {
                    TryStep(ref position, new Vector3(0f, 0f, step.z), world, settings);
                }
            }

            if (climbing) return MoveState.Climbing;

            Settle(ref position, direction, deltaTime, world, settings);
            return StateAt(position, world);
        }

        /// <summary>Height of the feet when resting on this spot: the ground, or floating in deep water.</summary>
        public static float StandHeight(Vector3 position, HexWorldConfig world, MoveSettings settings)
        {
            TerrainCell cell = world.GetCellAt(position);
            if (!cell.IsWater) return cell.GroundHeight;
            return Mathf.Max(cell.GroundHeight, TerrainCell.WaterHeight - settings.swimDepth);
        }

        public static MoveState StateAt(Vector3 position, HexWorldConfig world)
        {
            TerrainCell cell = world.GetCellAt(position);
            if (!cell.IsWater || position.y >= TerrainCell.WaterHeight) return MoveState.Walking;
            return cell.Level < -1 ? MoveState.Swimming : MoveState.Wading;
        }

        private static Vector3 Ahead(Vector3 position, Vector3 direction, MoveSettings settings)
        {
            return position + direction * settings.bodyRadius;
        }

        private static bool TryStep(ref Vector3 position, Vector3 step, HexWorldConfig world, MoveSettings settings)
        {
            if (step == Vector3.zero) return false;

            Vector3 next = position + step;
            // A swimmer reaches from the water surface, so a low bank can be walked onto.
            float reach = world.GetCellAt(position).IsWater ? Mathf.Max(position.y, TerrainCell.WaterHeight) : position.y;
            float limit = reach + settings.stepHeight;
            if (StandHeight(next, world, settings) > limit) return false;
            if (StandHeight(Ahead(next, step.normalized, settings), world, settings) > limit) return false;

            position = next;
            float ground = StandHeight(position, world, settings);
            if (ground > position.y) position.y = ground;
            return true;
        }

        private static void Settle(ref Vector3 position, Vector3 direction, float deltaTime, HexWorldConfig world, MoveSettings settings)
        {
            float support = StandHeight(position, world, settings);
            if (direction != Vector3.zero)
            {
                // Hold on to a ledge the body already overlaps, instead of sliding back off it.
                float ahead = StandHeight(Ahead(position, direction, settings), world, settings);
                if (ahead > support) support = Mathf.Max(support, Mathf.Min(position.y, ahead));
            }

            position.y = position.y > support
                ? Mathf.Max(support, position.y - settings.fallSpeed * deltaTime)
                : support;
        }
    }
}
