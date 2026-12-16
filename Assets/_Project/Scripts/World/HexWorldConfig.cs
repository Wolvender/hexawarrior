using System;
using UnityEngine;

namespace HexaWarrior.World
{
    [CreateAssetMenu(menuName = "HexaWarrior/Hex World Config")]
    public sealed class HexWorldConfig : ScriptableObject
    {
        [SerializeField] private int seed = 1234;

        [Tooltip("Centre to corner, in metres. Tile models must be built to this size.")]
        [SerializeField, Min(0.1f)] private float hexRadius = 1f;

        [Tooltip("Hexes along one side of a chunk.")]
        [SerializeField, Range(2, 32)] private int chunkSize = 6;

        [SerializeField] private TerrainSettings terrain = new TerrainSettings();

        [Tooltip("One per biome.")]
        [SerializeField] private HexTileType[] tileTypes = new HexTileType[0];

        // Built on first use and dropped when settings change, because it remembers where mountains are.
        [NonSerialized] private HexTerrain generator;

        public int Seed => seed;
        public float HexRadius => hexRadius;
        public int ChunkSize => chunkSize;
        public int TileTypeCount => tileTypes.Length;

        /// <summary>The same hex always gives the same ground, so walking back shows the same world.</summary>
        public TerrainCell GetCell(Vector2Int hex)
        {
            if (generator == null) generator = new HexTerrain(seed, hexRadius, terrain);
            return generator.Sample(hex);
        }

        private void OnEnable() => generator = null;
        private void OnValidate() => generator = null;

        public TerrainCell GetCellAt(Vector3 position)
        {
            return GetCell(HexMath.FromWorld(position, hexRadius));
        }

        public HexTileType GetTileType(Biome biome)
        {
            for (int i = 0; i < tileTypes.Length; i++)
            {
                if (tileTypes[i].Biome == biome) return tileTypes[i];
            }

            return tileTypes[0];
        }
    }
}
