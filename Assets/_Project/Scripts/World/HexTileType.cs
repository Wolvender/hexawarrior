using UnityEngine;

namespace HexaWarrior.World
{
    /// <summary>One kind of ground. The artist only has to drop prefabs into Variants.</summary>
    [CreateAssetMenu(menuName = "HexaWarrior/Hex Tile Type")]
    public sealed class HexTileType : ScriptableObject
    {
        [SerializeField] private Biome biome;

        [Tooltip("One is picked per hex. Listing a prefab twice makes it twice as likely.")]
        [SerializeField] private GameObject[] variants = new GameObject[0];

        [Tooltip("Turn each tile by a random multiple of 60 degrees.")]
        [SerializeField] private bool randomRotation = true;

        public Biome Biome => biome;
        public bool RandomRotation => randomRotation;
        public int VariantCount => variants.Length;

        public GameObject GetVariant(uint hash) => variants[hash % (uint)variants.Length];
    }
}
