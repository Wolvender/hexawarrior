using UnityEngine;

namespace HexaWarrior.World
{
    /// <summary>
    /// Seeded value noise. Unlike Mathf.PerlinNoise it does not repeat every 256 units,
    /// and it gives the same result on every machine.
    /// </summary>
    public static class HexNoise
    {
        public static float Sample(float x, float y, int seed)
        {
            int x0 = Mathf.FloorToInt(x);
            int y0 = Mathf.FloorToInt(y);
            float tx = Mathf.SmoothStep(0f, 1f, x - x0);
            float ty = Mathf.SmoothStep(0f, 1f, y - y0);

            float bottom = Mathf.Lerp(Value(x0, y0, seed), Value(x0 + 1, y0, seed), tx);
            float top = Mathf.Lerp(Value(x0, y0 + 1, seed), Value(x0 + 1, y0 + 1, seed), tx);
            return Mathf.Lerp(bottom, top, ty);
        }

        public static uint Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed;
                h ^= (uint)x * 0x8da6b343u;
                h = (h << 13) | (h >> 19);
                h ^= (uint)y * 0xd8163841u;
                h *= 0x7feb352du;
                h ^= h >> 15;
                h *= 0x846ca68bu;
                h ^= h >> 16;
                return h;
            }
        }

        private static float Value(int x, int y, int seed)
        {
            return (Hash(x, y, seed) & 0xffffff) / (float)0xffffff;
        }
    }
}
