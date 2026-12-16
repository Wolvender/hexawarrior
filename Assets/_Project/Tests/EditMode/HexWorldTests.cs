using System.Collections.Generic;
using HexaWarrior.Player;
using UnityEditor;
using HexaWarrior.World;
using NUnit.Framework;
using UnityEngine;

namespace HexaWarrior.Tests
{
    public sealed class HexWorldTests
    {
        [Test]
        public void HexSurvivesRoundTripThroughWorldSpace()
        {
            for (int q = -40; q <= 40; q++)
            for (int r = -40; r <= 40; r++)
            {
                var hex = new Vector2Int(q, r);
                Vector3 nudged = HexMath.ToWorld(hex, 1f) + new Vector3(0.4f, 0f, -0.3f);
                Assert.AreEqual(hex, HexMath.FromWorld(nudged, 1f));
            }
        }

        [TestCase(0, 0)]
        [TestCase(7, 0)]
        [TestCase(8, 1)]
        [TestCase(-1, -1)]
        [TestCase(-8, -1)]
        [TestCase(-9, -2)]
        public void ChunkCoordinatesHandleNegativeHexes(int hex, int chunk)
        {
            Assert.AreEqual(new Vector2Int(chunk, chunk), HexMath.ChunkOf(new Vector2Int(hex, hex), 8));
        }

        [Test]
        public void NoiseIsRepeatableAndInRange()
        {
            for (int i = -500; i < 500; i++)
            {
                float value = HexNoise.Sample(i * 0.37f, i * -0.91f, 5);
                Assert.That(value, Is.InRange(0f, 1f));
                Assert.AreEqual(value, HexNoise.Sample(i * 0.37f, i * -0.91f, 5));
            }
        }

        [TestCase("Tile_Grass")]
        [TestCase("Tile_Stone")]
        [TestCase("Tile_Water")]
        public void TilesStretchFromGroundToTheWorldFloor(string prefab)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Tiles/" + prefab + ".prefab");
            GameObject tile = Object.Instantiate(asset);
            var cell = new TerrainCell(Biome.Stone, 4);
            tile.transform.position = new Vector3(0f, cell.GroundHeight, 0f);
            tile.GetComponent<HexColumn>().Apply(cell);
            Bounds bounds = tile.transform.Find("Body").GetComponentInChildren<MeshRenderer>().bounds;
            Object.DestroyImmediate(tile);

            Assert.AreEqual(Mathf.Sqrt(3f), bounds.size.x, 0.01f);
            Assert.AreEqual(2f, bounds.size.z, 0.01f);
            Assert.AreEqual(cell.GroundHeight, bounds.max.y, 0.01f);
            Assert.AreEqual(TerrainCell.FloorHeight, bounds.min.y, 0.01f);
        }

        [Test]
        public void TheWorldHasWaterHillsAndOnlyAFewMountains()
        {
            var terrain = new HexTerrain(1234, 1f, new TerrainSettings());
            int water = 0, deep = 0, hills = 0, mountain = 0, highest = 0, total = 0;
            for (float x = -900f; x < 900f; x += 4f)
            for (float z = -900f; z < 900f; z += 4f)
            {
                TerrainCell cell = terrain.Sample(new Vector3(x, 0f, z));
                Assert.That(cell.Level, Is.InRange(-TerrainCell.MaxDepth, TerrainCell.MaxLevel));
                total++;
                highest = Mathf.Max(highest, cell.Level);
                if (cell.IsWater) water++;
                if (cell.Level <= -3) deep++;
                if (cell.Biome == Biome.Stone || cell.Biome == Biome.Snow) mountain++;
                else if (cell.Level > 0) hills++;
            }

            Assert.That(water / (float)total, Is.InRange(0.08f, 0.35f), "water share");
            Assert.That(mountain / (float)total, Is.InRange(0.005f, 0.07f), "mountain share");
            Assert.That(hills / (float)total, Is.InRange(0.08f, 0.45f), "hill share");
            Assert.GreaterOrEqual(highest, 16);
            Assert.Greater(deep, 0);
        }

        [TestCase(Biome.Grass, "Bush")]
        [TestCase(Biome.Forest, "Bush")]
        [TestCase(Biome.Dirt, "DeadPlant")]
        public void SomeButNotMostTilesCarryAPlant(Biome biome, string plant)
        {
            HexTileType type = Config().GetTileType(biome);
            int with = 0;
            for (uint i = 0; i < type.VariantCount; i++)
            {
                if (type.GetVariant(i).transform.Find(plant) != null) with++;
            }

            Assert.That(with / (float)type.VariantCount, Is.InRange(0.05f, 0.25f));
        }

        [Test]
        public void DirtIsAboutAFifthOfTheLand()
        {
            var terrain = new HexTerrain(1234, 1f, new TerrainSettings());
            int dirt = 0, land = 0;
            for (float x = -500f; x < 500f; x += 4f)
            for (float z = -500f; z < 500f; z += 4f)
            {
                TerrainCell cell = terrain.Sample(new Vector3(x, 0f, z));
                if (cell.IsWater) continue;
                land++;
                if (cell.Biome == Biome.Dirt) dirt++;
            }

            Assert.That(dirt / (float)land, Is.InRange(0.12f, 0.23f));
        }

        [Test]
        public void HillsCanBeWalkedAndNeverNeedClimbing()
        {
            var terrain = new HexTerrain(1234, 1f, new TerrainSettings { mountainChance = 0f });
            float step = Mathf.Sqrt(3f);
            for (float x = -300f; x < 300f; x += step)
            for (float z = -300f; z < 300f; z += step)
            {
                TerrainCell here = terrain.Sample(new Vector3(x, 0f, z));
                TerrainCell next = terrain.Sample(new Vector3(x + step, 0f, z));
                if (here.IsWater || next.IsWater) continue;
                Assert.LessOrEqual(Mathf.Abs(here.Level - next.Level), 1, $"wall at {x},{z}: {here.Biome} to {next.Biome}");
            }
        }

        private static readonly Vector2Int[] Regions =
        {
            new Vector2Int(0, 0), new Vector2Int(-4000, 1500), new Vector2Int(30000, -20000), new Vector2Int(-60000, -60000),
        };

        [TestCase(1234)]
        [TestCase(7)]
        public void GenerationRulesHoldNearAndFarFromTheStart(int seed)
        {
            var terrain = new HexTerrain(seed, 1f, new TerrainSettings());
            Vector2Int[] neighbours = { new Vector2Int(1, 0), new Vector2Int(1, -1), new Vector2Int(0, -1) };
            const int size = 220;

            foreach (Vector2Int origin in Regions)
            {
                var cells = new TerrainCell[size, size];
                for (int q = 0; q < size; q++)
                for (int r = 0; r < size; r++) cells[q, r] = terrain.Sample(origin + new Vector2Int(q, r));

                for (int q = 1; q < size - 1; q++)
                for (int r = 1; r < size - 1; r++)
                foreach (Vector2Int step in neighbours)
                {
                    TerrainCell a = cells[q, r];
                    TerrainCell b = cells[q + step.x, r + step.y];
                    string where = $"seed {seed}, hex {origin + new Vector2Int(q, r)}: {a.Biome} {a.Level} next to {b.Biome} {b.Level}";

                    Assert.IsTrue(Allowed(a.Biome, b.Biome), where);
                    if (!a.IsWater && !b.IsWater && !IsRock(a.Biome) && !IsRock(b.Biome))
                    {
                        Assert.LessOrEqual(Mathf.Abs(a.Level - b.Level), 1, "wall outside a mountain, " + where);
                    }
                }
            }
        }

        private static bool IsRock(Biome biome) => biome == Biome.Stone || biome == Biome.Snow;

        private static bool Allowed(Biome from, Biome to)
        {
            if (from == to) return true;
            if (IsRock(from)) return IsRock(to) || to == Biome.Forest;
            switch (from)
            {
                case Biome.Forest: return to == Biome.Grass || IsRock(to);
                case Biome.Grass: return to == Biome.Forest || to == Biome.Dirt || to == Biome.Sand;
                case Biome.Dirt: return to == Biome.Grass || to == Biome.Sand;
                case Biome.Sand: return to == Biome.Grass || to == Biome.Dirt || to == Biome.Water;
                default: return to == Biome.Sand;
            }
        }

        [Test]
        public void TheOrderOfAskingDoesNotChangeTheWorld()
        {
            var settings = new TerrainSettings();
            var forward = new HexTerrain(1234, 1f, settings);
            var backward = new HexTerrain(1234, 1f, settings);
            var hexes = new List<Vector2Int>();
            for (int q = -300; q < 300; q += 7)
            for (int r = -300; r < 300; r += 7) hexes.Add(new Vector2Int(q, r));

            var expected = new List<TerrainCell>();
            foreach (Vector2Int hex in hexes) expected.Add(forward.Sample(hex));
            for (int i = hexes.Count - 1; i >= 0; i--) Assert.AreEqual(expected[i], backward.Sample(hexes[i]));
        }

        private const float Frame = 1f / 60f;

        private static HexWorldConfig Config() =>
            AssetDatabase.LoadAssetAtPath<HexWorldConfig>("Assets/_Project/Data/HexWorldConfig.asset");

        /// <summary>Finds two neighbouring hexes, west to east, that satisfy the condition.</summary>
        private static Vector3 FindEdge(HexWorldConfig world, System.Func<TerrainCell, TerrainCell, bool> condition)
        {
            for (int r = -200; r < 200; r++)
            for (int q = -200; q < 200; q++)
            {
                var hex = new Vector2Int(q, r);
                if (condition(world.GetCell(hex), world.GetCell(hex + Vector2Int.right))) return HexMath.ToWorld(hex, world.HexRadius);
            }

            Assert.Fail("no such edge in the world");
            return default;
        }

        private static MoveState Walk(ref Vector3 position, bool climb, int frames, HexWorldConfig world)
        {
            var seen = MoveState.Walking;
            var settings = new MoveSettings();
            for (int i = 0; i < frames; i++)
            {
                MoveState state = HexLocomotion.Move(ref position, Vector3.right, false, climb, Frame, world, settings);
                if (state > seen) seen = state;
            }

            return seen;
        }

        [Test]
        public void ACliffBlocksWalkingButCanBeClimbed()
        {
            HexWorldConfig world = Config();
            Vector3 start = FindEdge(world, (a, b) => !a.IsWater && !b.IsWater && b.Level - a.Level >= 2);
            float ledge = world.GetCellAt(start + Vector3.right * Mathf.Sqrt(3f)).GroundHeight;
            start.y = world.GetCellAt(start).GroundHeight;

            Vector3 position = start;
            Walk(ref position, false, 40, world);
            Assert.Less(position.y, ledge - 0.5f, "walked up a cliff");
            Assert.Less(position.x, start.x + 0.9f, "walked into the cliff");

            position = start;
            bool reached = false;
            var settings = new MoveSettings();
            for (int i = 0; i < 900 && !reached; i++)
            {
                HexLocomotion.Move(ref position, Vector3.right, false, true, Frame, world, settings);
                reached = position.x > start.x + 1.2f && Mathf.Abs(position.y - ledge) < 0.01f;
            }

            Assert.IsTrue(reached, "never got on top of the ledge, ended at " + position);
        }

        [Test]
        public void DeepWaterIsSwumAndALowBankCanBeLeft()
        {
            HexWorldConfig world = Config();
            Vector3 start = FindEdge(world, (a, b) => a.IsWater && a.Level <= -3 && b.IsWater && b.Level <= -2);
            var settings = new MoveSettings();
            start.y = HexLocomotion.StandHeight(start, world, settings);
            Assert.AreEqual(MoveState.Swimming, HexLocomotion.StateAt(start, world));

            Vector3 shore = FindEdge(world, (a, b) => a.IsWater && a.Level <= -2 && !b.IsWater && b.Level == 0);
            shore.y = HexLocomotion.StandHeight(shore, world, settings);
            Walk(ref shore, false, 60, world);
            Assert.GreaterOrEqual(shore.y, -0.01f, "stuck in the water at the bank");
        }
    }
}
