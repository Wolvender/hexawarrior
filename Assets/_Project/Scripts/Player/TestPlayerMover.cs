using System;
using HexaWarrior.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HexaWarrior.Player
{
    /// <summary>
    /// Placeholder player: WASD relative to the screen, Shift to sprint, Space to climb.
    /// The object's origin is at the feet.
    /// </summary>
    public sealed class TestPlayerMover : MonoBehaviour
    {
        [SerializeField] private Transform viewCamera;
        [SerializeField] private HexWorldConfig world;
        [SerializeField] private MoveSettings movement = new MoveSettings();

        public event Action<MoveState> StateChanged;

        public MoveState State { get; private set; }

        private void Awake()
        {
            transform.position = FindSpawn(world);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            float x = 0f;
            float z = 0f;
            bool sprint = false;
            bool climb = false;

            if (keyboard != null)
            {
                x = Axis(keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed,
                         keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed);
                z = Axis(keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed,
                         keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed);
                sprint = keyboard.leftShiftKey.isPressed;
                climb = keyboard.spaceKey.isPressed;
            }

            Vector3 direction = Vector3.zero;
            if (x != 0f || z != 0f)
            {
                direction = Quaternion.Euler(0f, viewCamera.eulerAngles.y, 0f) * new Vector3(x, 0f, z).normalized;
                transform.rotation = Quaternion.LookRotation(direction);
            }

            Vector3 position = transform.position;
            MoveState state = HexLocomotion.Move(ref position, direction, sprint, climb, Time.deltaTime, world, movement);
            transform.position = position;

            if (state == State) return;
            State = state;
            StateChanged?.Invoke(state);
        }

        /// <summary>The dry, flat hex closest to the world origin.</summary>
        public static Vector3 FindSpawn(HexWorldConfig world)
        {
            for (int ring = 0; ring < 200; ring++)
            {
                for (int r = -ring; r <= ring; r++)
                {
                    for (int q = -ring; q <= ring; q++)
                    {
                        if (Mathf.Max(Mathf.Abs(q), Mathf.Abs(r)) != ring) continue;

                        var hex = new Vector2Int(q, r);
                        TerrainCell cell = world.GetCell(hex);
                        if (!cell.IsWater && cell.Level == 0) return HexMath.ToWorld(hex, world.HexRadius);
                    }
                }
            }

            return Vector3.zero;
        }

        private static float Axis(bool positive, bool negative)
        {
            return (positive ? 1f : 0f) - (negative ? 1f : 0f);
        }
    }
}
