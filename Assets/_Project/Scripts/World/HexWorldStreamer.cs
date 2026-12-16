using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

namespace HexaWarrior.World
{
    /// <summary>
    /// Keeps only the chunks around the camera alive. Tiles that leave the view are
    /// deactivated (so their scripts, animators and colliders stop) and reused.
    /// </summary>
    [DefaultExecutionOrder(100)] // after the camera has moved
    public sealed class HexWorldStreamer : MonoBehaviour
    {
        private sealed class Tile
        {
            public GameObject Instance;
            public HexColumn Column;
            public ObjectPool<Tile> Pool;
        }

        // Tallest thing expected on top of the highest ground, such as a tree.
        private const float PropHeight = 2.5f;
        private const float MaxHeight = TerrainCell.MaxLevel * TerrainCell.LevelHeight + PropHeight;

        [SerializeField] private HexWorldConfig config;
        [SerializeField] private Camera viewCamera;

        [Tooltip("Metres beyond the screen edge that get built. Raise it if tall models pop in.")]
        [SerializeField, Min(0f)] private float loadMargin = 3f;

        [Tooltip("Extra metres before a chunk is removed, so it does not flicker on the edge.")]
        [SerializeField, Min(0f)] private float unloadMargin = 3f;

        [SerializeField, Min(1)] private int chunksBuiltPerFrame = 2;

        private readonly Dictionary<Vector2Int, List<Tile>> loaded = new Dictionary<Vector2Int, List<Tile>>();
        private readonly Dictionary<GameObject, ObjectPool<Tile>> pools = new Dictionary<GameObject, ObjectPool<Tile>>();
        private readonly Stack<List<Tile>> spareLists = new Stack<List<Tile>>();
        private readonly List<Vector2Int> wanted = new List<Vector2Int>();
        private readonly List<Vector2Int> kept = new List<Vector2Int>();
        private readonly HashSet<Vector2Int> keptSet = new HashSet<Vector2Int>();
        private readonly List<Vector2Int> pending = new List<Vector2Int>();
        private readonly List<Vector2Int> expired = new List<Vector2Int>();

        private Comparison<Vector2Int> farthestFirst;
        private Vector3 focus;

        public event Action Changed;

        public int LoadedChunkCount => loaded.Count;
        public int PendingChunkCount => pending.Count;
        public int ActiveTileCount { get; private set; }
        public HexWorldConfig Config => config;

        private void Awake()
        {
            farthestFirst = CompareDistance;
        }

        private void Start()
        {
            if (config == null || viewCamera == null || config.TileTypeCount == 0)
            {
                Debug.LogError("HexWorldStreamer needs a config with tile types and a camera.", this);
                enabled = false;
                return;
            }

            // Build the whole first view at once so the game never starts on an empty screen.
            Refresh(int.MaxValue);
        }

        private void LateUpdate()
        {
            Refresh(chunksBuiltPerFrame);
        }

        private void Refresh(int budget)
        {
            ChunkVisibility.View view = ChunkVisibility.View.From(viewCamera);
            bool changed = Unload(view);
            changed |= Load(view, budget);
            if (changed) Changed?.Invoke();
        }

        private bool Unload(in ChunkVisibility.View view)
        {
            ChunkVisibility.Collect(view, loadMargin + unloadMargin, config.HexRadius, config.ChunkSize, kept,
                TerrainCell.FloorHeight, MaxHeight);
            keptSet.Clear();
            for (int i = 0; i < kept.Count; i++) keptSet.Add(kept[i]);

            expired.Clear();
            foreach (KeyValuePair<Vector2Int, List<Tile>> pair in loaded)
            {
                if (!keptSet.Contains(pair.Key)) expired.Add(pair.Key);
            }

            for (int i = 0; i < expired.Count; i++) Release(expired[i]);
            return expired.Count > 0;
        }

        private bool Load(in ChunkVisibility.View view, int budget)
        {
            ChunkVisibility.Collect(view, loadMargin, config.HexRadius, config.ChunkSize, wanted,
                TerrainCell.FloorHeight, MaxHeight);
            pending.Clear();
            for (int i = 0; i < wanted.Count; i++)
            {
                if (!loaded.ContainsKey(wanted[i])) pending.Add(wanted[i]);
            }

            if (pending.Count == 0) return false;

            // Nearest chunks first: sort farthest first and take from the end.
            Vector3 forward = view.Rotation * Vector3.forward;
            focus = view.Position - forward * (view.Position.y / forward.y);
            pending.Sort(farthestFirst);

            for (int built = 0; built < budget && pending.Count > 0; built++)
            {
                Build(pending[pending.Count - 1]);
                pending.RemoveAt(pending.Count - 1);
            }

            return true;
        }

        private int CompareDistance(Vector2Int a, Vector2Int b)
        {
            float distanceA = (ChunkVisibility.ChunkCentre(a, config.HexRadius, config.ChunkSize) - focus).sqrMagnitude;
            float distanceB = (ChunkVisibility.ChunkCentre(b, config.HexRadius, config.ChunkSize) - focus).sqrMagnitude;
            return distanceB.CompareTo(distanceA);
        }

        private void Build(Vector2Int chunk)
        {
            List<Tile> tiles = spareLists.Count > 0 ? spareLists.Pop() : new List<Tile>();
            int size = config.ChunkSize;

            for (int r = 0; r < size; r++)
            {
                for (int q = 0; q < size; q++)
                {
                    var hex = new Vector2Int(chunk.x * size + q, chunk.y * size + r);
                    TerrainCell cell = config.GetCell(hex);
                    HexTileType type = config.GetTileType(cell.Biome);
                    if (type.VariantCount == 0) continue;

                    uint hash = HexNoise.Hash(hex.x, hex.y, config.Seed);
                    ObjectPool<Tile> pool = PoolFor(type.GetVariant(hash));
                    Tile tile = pool.Get();

                    float yaw = type.RandomRotation ? (hash >> 8) % 6 * 60f : 0f;
                    Vector3 position = transform.position + HexMath.ToWorld(hex, config.HexRadius);
                    position.y += cell.GroundHeight;
                    tile.Instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
                    if (tile.Column != null) tile.Column.Apply(cell);
                    tile.Instance.SetActive(true);
                    tiles.Add(tile);
                }
            }

            ActiveTileCount += tiles.Count;
            loaded.Add(chunk, tiles);
        }

        private void Release(Vector2Int chunk)
        {
            List<Tile> tiles = loaded[chunk];
            for (int i = 0; i < tiles.Count; i++) tiles[i].Pool.Release(tiles[i]);

            ActiveTileCount -= tiles.Count;
            tiles.Clear();
            spareLists.Push(tiles);
            loaded.Remove(chunk);
        }

        private ObjectPool<Tile> PoolFor(GameObject prefab)
        {
            if (pools.TryGetValue(prefab, out ObjectPool<Tile> pool)) return pool;

            pool = new ObjectPool<Tile>(
                createFunc: () =>
                {
                    GameObject instance = Instantiate(prefab, transform);
                    return new Tile { Instance = instance, Column = instance.GetComponent<HexColumn>(), Pool = pool };
                },
                actionOnRelease: tile => tile.Instance.SetActive(false),
                actionOnDestroy: tile => Destroy(tile.Instance),
                defaultCapacity: 64,
                maxSize: 3000);
            pools.Add(prefab, pool);
            return pool;
        }
    }
}
