using HexaWarrior.Player;
using HexaWarrior.World;
using UnityEngine;
using UnityEngine.UI;

namespace HexaWarrior.Debugging
{
    /// <summary>Shows how much of the world is alive, to check it stays flat while walking.</summary>
    public sealed class WorldStatsLabel : MonoBehaviour
    {
        [SerializeField] private HexWorldStreamer world;
        [SerializeField] private Text label;
        [SerializeField] private TestPlayerMover player;

        private void OnEnable()
        {
            world.Changed += Refresh;
            player.StateChanged += OnStateChanged;
            Refresh();
        }

        private void OnDisable()
        {
            world.Changed -= Refresh;
            player.StateChanged -= OnStateChanged;
        }

        private void OnStateChanged(MoveState state) => Refresh();

        private void Refresh()
        {
            label.text = $"Chunks: {world.LoadedChunkCount}\nTiles: {world.ActiveTileCount}\n{player.State}\nWASD move, Shift sprint, Space climb, scroll zoom";
        }
    }
}
