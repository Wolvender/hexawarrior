using UnityEngine;

namespace HexaWarrior.World
{
    /// <summary>
    /// Stretches a tile down to the world floor. The root sits at the top of the ground;
    /// only what is under Body gets stretched, so trees and props keep their shape.
    /// </summary>
    public sealed class HexColumn : MonoBehaviour
    {
        [Tooltip("Pivot at the top of the ground, with the hex model below it.")]
        [SerializeField] private Transform body;

        [Tooltip("Height of the model under Body before stretching.")]
        [SerializeField, Min(0.01f)] private float bodyHeight = 1f;

        [Tooltip("Optional water surface for lakes and rivers.")]
        [SerializeField] private Transform water;

        [Tooltip("Optional: a material per terrace, lowest first, so heights are easy to read.")]
        [SerializeField] private Material[] heightShades = new Material[0];

        [Tooltip("Level that uses the first shade.")]
        [SerializeField] private int firstShadeLevel = 2;

        [SerializeField, Min(1)] private int levelsPerShade = 2;

        [SerializeField] private Renderer bodyRenderer;

        public void Apply(in TerrainCell cell)
        {
            float height = cell.GroundHeight - TerrainCell.FloorHeight;
            body.localScale = new Vector3(1f, height / bodyHeight, 1f);
            if (heightShades.Length > 0)
            {
                bodyRenderer.sharedMaterial = heightShades[Mathf.Clamp((cell.Level - firstShadeLevel) / levelsPerShade, 0, heightShades.Length - 1)];
            }

            if (water != null) water.localPosition = new Vector3(0f, TerrainCell.WaterHeight - cell.GroundHeight, 0f);
        }
    }
}
