using System;
using System.Collections.Generic;
using UnityEngine;

namespace HexaWarrior.World
{
    public enum Biome { Grass, Forest, Dirt, Sand, Stone, Snow, Water }

    /// <summary>The ground of one hex. Heights are whole steps of LevelHeight.</summary>
    public readonly struct TerrainCell
    {
        public const float LevelHeight = 0.6f;
        public const float WaterHeight = -0.2f;
        /// <summary>Every column reaches down to here, so there are never gaps under cliffs.</summary>
        public const float FloorHeight = -3f;
        public const int MaxLevel = 24;
        public const int SnowLevel = 18;
        public const int MaxDepth = 4;

        public readonly Biome Biome;
        public readonly int Level;

        public TerrainCell(Biome biome, int level)
        {
            Biome = biome;
            Level = level;
        }

        public bool IsWater => Biome == Biome.Water;
        public float GroundHeight => Level * LevelHeight;
    }

    [Serializable]
    public sealed class TerrainSettings
    {
        [Header("Mountains (each one is a single sharp peak, sometimes with a second)")]
        [Tooltip("The world is split in squares of this many metres, with at most one mountain each.")]
        [Min(40f)] public float mountainSpacing = 120f;
        [Tooltip("Chance that a square has a mountain.")]
        [Range(0f, 1f)] public float mountainChance = 0.8f;
        [Tooltip("Metres from the summit to the foot.")]
        [Range(8f, 30f)] public float mountainRadius = 18f;
        [Tooltip("Height of the summit in levels of 0.6 m.")]
        [Range(4, TerrainCell.MaxLevel)] public int mountainHeight = 24;
        [Range(0f, 1f)] public float secondPeakChance = 0.4f;

        [Header("Hills (low enough to walk up)")]
        [Min(8f)] public float hillSpacing = 24f;
        [Range(0f, 1f)] public float hillChance = 0.7f;
        [Range(0, 6)] public int hillHeight = 3;

        [Header("Lakes")]
        [Min(0.001f)] public float lakeScale = 0.018f;
        [Range(0f, 1f)] public float lakeThreshold = 0.34f;

        [Header("Rivers")]
        [Min(0.001f)] public float riverScale = 0.007f;
        [Range(0f, 0.2f)] public float riverWidth = 0.022f;

        [Header("Land")]
        [Min(0.001f)] public float moistureScale = 0.035f;
        [Tooltip("Below this moisture the ground is dirt, above Forest Above it is forest, grass in between.")]
        [Range(0f, 1f)] public float dirtBelow = 0.38f;
        [Range(0f, 1f)] public float forestAbove = 0.54f;
        [Range(0f, 0.2f)] public float beachWidth = 0.025f;
    }

    /// <summary>
    /// Turns a hex into ground. The answer depends only on the seed and the hex, never on the order
    /// hexes are asked for, so the world is the same however you travel through it.
    ///
    /// Rules that always hold:
    ///  1. A mountain only grows in forest and has forest all around it.
    ///  2. Forest only touches grass or a mountain; grass leads on to dirt or beach; only beach touches water.
    ///  3. The whole foot of a mountain is dry land, away from lakes and rivers.
    ///  4. Outside mountains, land changes one level per hex at most, so it can always be walked.
    /// </summary>
    public sealed class HexTerrain
    {
        private struct Mountain
        {
            public bool Exists;
            public float X, Z, Radius, Height;
            public float SecondX, SecondZ;
            public bool HasSecond;
            /// <summary>Forest is forced up to this distance from the first summit.</summary>
            public float Apron;
        }

        private struct Hill
        {
            public float X, Z, Radius, Height;
        }

        private const int PlacementTries = 12;
        private const float DryCheckStep = 4f;

        private static readonly Vector2Int[] Neighbours =
        {
            new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, -1),
            new Vector2Int(-1, 0), new Vector2Int(-1, 1), new Vector2Int(0, 1),
        };

        private readonly int seed;
        private readonly float hexRadius;
        private readonly TerrainSettings settings;
        private readonly Dictionary<Vector2Int, Mountain> mountains = new Dictionary<Vector2Int, Mountain>();
        private readonly Dictionary<Vector2Int, Hill> hills = new Dictionary<Vector2Int, Hill>();

        public HexTerrain(int seed, float hexRadius, TerrainSettings settings)
        {
            this.seed = seed;
            this.hexRadius = hexRadius;
            this.settings = settings;
        }

        public TerrainCell Sample(Vector3 position) => Sample(HexMath.FromWorld(position, hexRadius));

        // The chain from high to low: mountain, forest, grass, then dirt or beach, then water.
        // Each may only touch its own kind and the steps right next to it.
        public TerrainCell Sample(Vector2Int hex)
        {
            TerrainCell cell = Shored(hex);
            if (cell.Biome != Biome.Forest) return cell;

            // Forest never touches dirt or beach: put grass between them.
            for (int i = 0; i < Neighbours.Length; i++)
            {
                Biome other = Shored(hex + Neighbours[i]).Biome;
                if (other == Biome.Dirt || other == Biome.Sand) return new TerrainCell(Biome.Grass, cell.Level);
            }

            return cell;
        }

        /// <summary>Turns any land that touches water into beach.</summary>
        private TerrainCell Shored(Vector2Int hex)
        {
            TerrainCell cell = Raw(hex);
            if (cell.IsWater || cell.Biome == Biome.Sand) return cell;

            for (int i = 0; i < Neighbours.Length; i++)
            {
                if (Raw(hex + Neighbours[i]).IsWater) return new TerrainCell(Biome.Sand, cell.Level);
            }

            return cell;
        }

        /// <summary>The ground before looking at neighbours.</summary>
        private TerrainCell Raw(Vector2Int hex)
        {
            Vector3 position = HexMath.ToWorld(hex, hexRadius);
            float x = position.x;
            float z = position.z;

            int mountain = MountainLevel(x, z, out bool onApron);
            if (mountain > 0)
            {
                return new TerrainCell(mountain >= TerrainCell.SnowLevel ? Biome.Snow : Biome.Stone, mountain);
            }

            Water(x, z, out float lake, out float river);
            float depth = Mathf.Max(
                (settings.lakeThreshold - lake) / 0.12f,
                settings.riverWidth > 0f ? 1f - river / settings.riverWidth : 0f);
            if (depth > 0f)
            {
                int bed = Mathf.Clamp(Mathf.CeilToInt(depth * TerrainCell.MaxDepth), 1, TerrainCell.MaxDepth);
                return new TerrainCell(Biome.Water, -bed);
            }

            // Every dry hex takes the hill height, which is smooth, so there are no sudden walls.
            int hill = Mathf.RoundToInt(HillHeight(x, z));
            if (IsShore(lake, river)) return new TerrainCell(Biome.Sand, hill);

            float moisture = Moisture(x, z);
            if (onApron || moisture > settings.forestAbove) return new TerrainCell(Biome.Forest, hill);
            return new TerrainCell(moisture < settings.dirtBelow ? Biome.Dirt : Biome.Grass, hill);
        }

        private void Water(float x, float z, out float lake, out float river)
        {
            lake = Fractal(x * settings.lakeScale, z * settings.lakeScale, seed + 101);

            // A river follows the line where this noise crosses 0.5, which winds on forever.
            float warp = (Fractal(x * 0.04f, z * 0.04f, seed + 307) - 0.5f) * 20f;
            river = Mathf.Abs(Fractal((x + warp) * settings.riverScale, (z - warp) * settings.riverScale, seed + 211) - 0.5f);
        }

        /// <summary>True for water and the beach around it.</summary>
        private bool IsShore(float lake, float river)
        {
            return lake - settings.lakeThreshold < settings.beachWidth
                || river - settings.riverWidth < settings.beachWidth * 0.3f;
        }

        private float Moisture(float x, float z) =>
            Fractal(x * settings.moistureScale, z * settings.moistureScale, seed + 601);

        /// <summary>
        /// Lone mountains on a loose grid. The sides curve up to a sharp tip and the ground
        /// rises in terraces of two steps or more, so they have to be climbed.
        /// </summary>
        private int MountainLevel(float x, float z, out bool onApron)
        {
            onApron = false;
            float spacing = settings.mountainSpacing;
            // Bends the outline so the mountain is not a perfect circle.
            float wobble = 0.8f + Fractal(x * 0.11f, z * 0.11f, seed + 9) * 0.4f;
            float highest = 0f;

            int cellX = Mathf.FloorToInt(x / spacing);
            int cellZ = Mathf.FloorToInt(z / spacing);
            for (int j = cellZ - 1; j <= cellZ + 1; j++)
            {
                for (int i = cellX - 1; i <= cellX + 1; i++)
                {
                    Mountain m = MountainIn(new Vector2Int(i, j));
                    if (!m.Exists) continue;

                    float dx = x - m.X;
                    float dz = z - m.Z;
                    onApron |= dx * dx + dz * dz < m.Apron * m.Apron;
                    highest = Mathf.Max(highest, m.Height * Cone(dx, dz, m.Radius * wobble));
                    if (m.HasSecond)
                    {
                        highest = Mathf.Max(highest, m.Height * 0.7f * Cone(x - m.SecondX, z - m.SecondZ, m.Radius * 0.7f * wobble));
                    }
                }
            }

            return Mathf.Min(TerrainCell.MaxLevel, 2 * Mathf.RoundToInt(highest * 0.5f));
        }

        private Mountain MountainIn(Vector2Int cell)
        {
            if (mountains.TryGetValue(cell, out Mountain mountain)) return mountain;

            mountain = PlaceMountain(cell);
            mountains.Add(cell, mountain);
            return mountain;
        }

        /// <summary>Tries a few spots in the square and takes the first that is forest with dry ground around.</summary>
        private Mountain PlaceMountain(Vector2Int cell)
        {
            float spacing = settings.mountainSpacing;
            if (Part(HexNoise.Hash(cell.x, cell.y, seed + 401), 0) >= settings.mountainChance) return default;

            for (int attempt = 0; attempt < PlacementTries; attempt++)
            {
                uint hash = HexNoise.Hash(cell.x, cell.y, seed + 411 + attempt);
                float x = (cell.x + 0.2f + Part(hash, 0) * 0.6f) * spacing;
                float z = (cell.y + 0.2f + Part(hash, 8) * 0.6f) * spacing;
                if (Moisture(x, z) <= settings.forestAbove) continue;

                float size = 0.75f + Part(hash, 16) * 0.25f;
                uint second = HexNoise.Hash(cell.x, cell.y, seed + 431 + attempt);
                var mountain = new Mountain
                {
                    Exists = true,
                    X = x,
                    Z = z,
                    Radius = settings.mountainRadius * size,
                    Height = settings.mountainHeight * size,
                    HasSecond = Part(second, 0) < settings.secondPeakChance,
                };

                float angle = Part(second, 8) * Mathf.PI * 2f;
                mountain.SecondX = x + Mathf.Cos(angle) * mountain.Radius * 0.6f;
                mountain.SecondZ = z + Mathf.Sin(angle) * mountain.Radius * 0.6f;
                // Furthest any rock can be (wobble is at most 1.2), plus a ring of trees.
                mountain.Apron = mountain.Radius * (mountain.HasSecond ? 1.45f : 1.2f) + 4f;

                if (IsDry(x, z, mountain.Apron + DryCheckStep)) return mountain;
            }

            return default;
        }

        /// <summary>Rule 3: no water or beach anywhere within the circle.</summary>
        private bool IsDry(float centreX, float centreZ, float radius)
        {
            for (float dz = -radius; dz <= radius; dz += DryCheckStep)
            {
                for (float dx = -radius; dx <= radius; dx += DryCheckStep)
                {
                    if (dx * dx + dz * dz > radius * radius) continue;

                    Water(centreX + dx, centreZ + dz, out float lake, out float river);
                    if (IsShore(lake, river)) return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Small rounded bumps. The slope never exceeds half a level per metre, so neighbouring
        /// hexes differ by one level at most, whatever the settings are.
        /// </summary>
        private float HillHeight(float x, float z)
        {
            float highest = 0f;

            int cellX = Mathf.FloorToInt(x / settings.hillSpacing);
            int cellZ = Mathf.FloorToInt(z / settings.hillSpacing);
            for (int j = cellZ - 1; j <= cellZ + 1; j++)
            {
                for (int i = cellX - 1; i <= cellX + 1; i++)
                {
                    Hill hill = HillIn(new Vector2Int(i, j));
                    if (hill.Height <= 0f) continue;

                    float dx = x - hill.X;
                    float dz = z - hill.Z;
                    float slope = 1f - (dx * dx + dz * dz) / (hill.Radius * hill.Radius);
                    highest = Mathf.Max(highest, hill.Height * slope);
                }
            }

            return highest;
        }

        private Hill HillIn(Vector2Int cell)
        {
            if (hills.TryGetValue(cell, out Hill hill)) return hill;

            hill = PlaceHill(cell);
            hills.Add(cell, hill);
            return hill;
        }

        private Hill PlaceHill(Vector2Int cell)
        {
            float spacing = settings.hillSpacing;
            uint hash = HexNoise.Hash(cell.x, cell.y, seed + 701);
            if (Part(hash, 0) >= settings.hillChance) return default;

            float size = 0.5f + Part(hash, 24) * 0.5f;
            var hill = new Hill
            {
                X = (cell.x + Part(hash, 8)) * spacing,
                Z = (cell.y + Part(hash, 16)) * spacing,
                Radius = spacing * 0.6f * (0.6f + size * 0.4f),
            };
            hill.Height = Mathf.Min(settings.hillHeight * size, hill.Radius * 0.25f);

            // Hills stay clear of water, so a beach never ends in a wall.
            return IsDry(hill.X, hill.Z, hill.Radius) ? hill : default;
        }

        /// <summary>1 at the centre, 0 at the radius, curving up to a pointed tip.</summary>
        private static float Cone(float dx, float dz, float radius)
        {
            float slope = 1f - Mathf.Sqrt(dx * dx + dz * dz) / radius;
            return slope <= 0f ? 0f : slope * slope;
        }

        /// <summary>One byte of a hash as a number from 0 to 1.</summary>
        private static float Part(uint hash, int shift) => ((hash >> shift) & 0xff) / 256f;

        private static float Fractal(float x, float y, int seed)
        {
            return HexNoise.Sample(x, y, seed) * 0.65f
                 + HexNoise.Sample(x * 2.1f, y * 2.1f, seed + 1) * 0.25f
                 + HexNoise.Sample(x * 4.3f, y * 4.3f, seed + 2) * 0.1f;
        }
    }
}
