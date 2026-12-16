using System.Collections.Generic;
using System.IO;
using HexaWarrior.Debugging;
using HexaWarrior.Player;
using HexaWarrior.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace HexaWarrior.EditorTools
{
    /// <summary>
    /// Creates the blockout tiles and the test scene. Assets that already exist are
    /// left alone, so swapping in real art survives running this again.
    /// </summary>
    public static class TestFieldBuilder
    {
        private const string Root = "Assets/_Project";
        private const string Art = Root + "/Art/Placeholder";
        private const string Prefabs = Root + "/Prefabs/Tiles";
        private const string Data = Root + "/Data";
        private const string ScenePath = Root + "/Scenes/HexTestField.unity";
        private const string Models = "Assets/yoeri assets";


        [MenuItem("HexaWarrior/Create Test Field")]
        public static void Build()
        {
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            foreach (string folder in new[] { Art, Prefabs, Data, Root + "/Scenes" }) Directory.CreateDirectory(folder);
            AssetDatabase.Refresh();

            HexWorldConfig config = CreateConfig();
            if (!File.Exists(ScenePath)) CreateScene(config);
            else EditorSceneManager.OpenScene(ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static HexWorldConfig CreateConfig()
        {
            string path = Data + "/HexWorldConfig.asset";
            var existing = AssetDatabase.LoadAssetAtPath<HexWorldConfig>(path);
            if (existing != null) return existing;

            GameObject small = LoadModel("smallhex");
            GameObject medium = LoadModel("mediumhex");
            Material grass = CreateMaterial("Grass", new Color(0.33f, 0.55f, 0.24f));
            Material dirt = CreateMaterial("Dirt", new Color(0.55f, 0.42f, 0.27f));
            Material sand = CreateMaterial("Sand", new Color(0.82f, 0.72f, 0.48f));
            Material stone = CreateMaterial("Stone", new Color(0.52f, 0.52f, 0.55f));
            Material snow = CreateMaterial("Snow", new Color(0.92f, 0.94f, 0.97f));
            Material bed = CreateMaterial("RiverBed", new Color(0.36f, 0.34f, 0.27f));
            Material leaves = CreateMaterial("Leaves", new Color(0.07f, 0.21f, 0.13f));
            Material water = CreateWaterMaterial("Water", new Color(0.12f, 0.45f, 0.75f, 0.6f));

            Material bushLeaves = CreateMaterial("BushLeaves", new Color(0.21f, 0.43f, 0.13f));
            Material deadWood = CreateMaterial("DeadWood", new Color(0.27f, 0.19f, 0.12f));
            Mesh bush = LoadOrCreate(Art + "/Bush.asset", PlaceholderPlants.Bush);
            Mesh deadPlant = LoadOrCreate(Art + "/DeadPlant.asset", PlaceholderPlants.DeadPlant);

            // Higher hills are a little lighter, so their shape reads from above.
            Material[] greens = { grass, Shade("GrassHill1", 0.38f, 0.60f, 0.27f), Shade("GrassHill2", 0.44f, 0.65f, 0.30f), Shade("GrassHill3", 0.51f, 0.70f, 0.34f) };
            GameObject grassTile = AddShades(CreateTile("Tile_Grass", medium, grass, null, null, null), 0, 1, greens);
            GameObject grassBush = AddShades(AddPlant(CreateTile("Tile_Grass_Bush", medium, grass, null, null, null), bush, bushLeaves), 0, 1, greens);
            // Forest has its own dark ground, so it reads as forest even between the trees.
            Material[] darkGreens = { Shade("Forest", 0.17f, 0.34f, 0.17f), Shade("ForestHill1", 0.20f, 0.39f, 0.19f), Shade("ForestHill2", 0.23f, 0.43f, 0.21f), Shade("ForestHill3", 0.26f, 0.47f, 0.23f) };
            GameObject treeTile = AddShades(CreateTile("Tile_Forest_Tree", medium, darkGreens[0], leaves, null, null), 0, 1, darkGreens);
            GameObject floorTile = AddShades(CreateTile("Tile_Forest_Floor", medium, darkGreens[0], null, null, null), 0, 1, darkGreens);
            GameObject forestBush = AddShades(AddPlant(CreateTile("Tile_Forest_Bush", medium, darkGreens[0], null, null, null), bush, bushLeaves), 0, 1, darkGreens);
            Material[] browns = { dirt, Shade("DirtHill1", 0.60f, 0.47f, 0.31f), Shade("DirtHill2", 0.66f, 0.52f, 0.35f), Shade("DirtHill3", 0.72f, 0.58f, 0.40f) };
            GameObject dirtTile = AddShades(CreateTile("Tile_Dirt", medium, dirt, null, null, null), 0, 1, browns);
            GameObject deadTile = AddShades(AddPlant(CreateTile("Tile_Dirt_DeadPlant", medium, dirt, null, null, null), deadPlant, deadWood), 0, 1, browns);

            // One variant is picked per hex, so listing a tile more often makes it more common.
            var types = new List<HexTileType>
            {
                CreateType("Grass", Biome.Grass, Mix((grassTile, 7), (grassBush, 1))),
                // The bare floor tile is there so that not every forest hex has a tree.
                CreateType("Forest", Biome.Forest, Mix((treeTile, 4), (floorTile, 3), (forestBush, 1))),
                CreateType("Dirt", Biome.Dirt, Mix((dirtTile, 8), (deadTile, 1))),
                CreateType("Sand", Biome.Sand, CreateTile("Tile_Sand", medium, sand, null, null, null)),
                CreateType("Stone", Biome.Stone, AddShades(CreateTile("Tile_Stone", medium, stone, null, null, null), 2, 2,
                    // Foothills to summit: dark grey to mid grey.
                    Shade("Rock0", 0.22f, 0.22f, 0.23f),
                    Shade("Rock1", 0.26f, 0.26f, 0.27f),
                    Shade("Rock2", 0.30f, 0.30f, 0.31f),
                    Shade("Rock3", 0.34f, 0.34f, 0.35f),
                    Shade("Rock4", 0.39f, 0.39f, 0.40f),
                    Shade("Rock5", 0.44f, 0.44f, 0.45f),
                    Shade("Rock6", 0.49f, 0.49f, 0.50f),
                    Shade("Rock7", 0.55f, 0.55f, 0.56f))),
                CreateType("Snow", Biome.Snow, AddShades(CreateTile("Tile_Snow", medium, snow, null, null, null), TerrainCell.SnowLevel, 2,
                    Shade("Snow0", 0.64f, 0.65f, 0.66f),
                    Shade("Snow1", 0.73f, 0.74f, 0.75f),
                    Shade("Snow2", 0.83f, 0.84f, 0.85f),
                    Shade("Snow3", 0.93f, 0.94f, 0.95f))),
                CreateType("Water", Biome.Water, CreateTile("Tile_Water", medium, bed, null, small, water)),
            };

            var config = ScriptableObject.CreateInstance<HexWorldConfig>();
            var serialized = new SerializedObject(config);
            SetArray(serialized.FindProperty("tileTypes"), types.ToArray());
            serialized.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.CreateAsset(config, path);
            return config;
        }

        private static GameObject[] Mix(params (GameObject prefab, int times)[] parts)
        {
            var mix = new List<GameObject>();
            foreach ((GameObject prefab, int times) in parts)
            {
                for (int i = 0; i < times; i++) mix.Add(prefab);
            }

            return mix.ToArray();
        }

        /// <summary>Puts a plant on a tile, a bit off centre so turning the tile moves it around.</summary>
        private static GameObject AddPlant(GameObject prefab, Mesh mesh, Material material)
        {
            if (prefab.transform.Find(mesh.name) != null) return prefab;

            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            var plant = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer));
            plant.transform.SetParent(root.transform, false);
            plant.transform.localPosition = new Vector3(0.25f, 0f, 0.15f);
            plant.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = plant.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            // Too small for its shadow to be worth drawing.
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return saved;
        }

        private static Material Shade(string name, float r, float g, float b) => CreateMaterial(name, new Color(r, g, b));

        private static GameObject AddShades(GameObject prefab, int firstLevel, int levelsPerShade, params Material[] shades)
        {
            string path = AssetDatabase.GetAssetPath(prefab);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            var serialized = new SerializedObject(root.GetComponent<HexColumn>());
            SetArray(serialized.FindProperty("heightShades"), shades);
            serialized.FindProperty("firstShadeLevel").intValue = firstLevel;
            serialized.FindProperty("levelsPerShade").intValue = levelsPerShade;
            serialized.FindProperty("bodyRenderer").objectReferenceValue = root.transform.Find("Body").GetComponentInChildren<Renderer>();
            serialized.ApplyModifiedPropertiesWithoutUndo();
            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
            return saved;
        }

        private static HexTileType CreateType(string name, Biome biome, params GameObject[] variants)
        {
            return LoadOrCreate(Data + "/TileType_" + name + ".asset", () =>
            {
                var type = ScriptableObject.CreateInstance<HexTileType>();
                var serialized = new SerializedObject(type);
                serialized.FindProperty("biome").enumValueIndex = (int)biome;
                SetArray(serialized.FindProperty("variants"), variants);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return type;
            });
        }

        private static void SetArray(SerializedProperty array, Object[] values)
        {
            array.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static T LoadOrCreate<T>(string path, System.Func<T> create) where T : Object
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static Material CreateMaterial(string name, Color color)
        {
            return LoadOrCreate(Art + "/" + name + ".mat", () =>
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.05f);
                return material;
            });
        }

        private static GameObject LoadModel(string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "/" + name + ".fbx");
            if (model == null) throw new FileNotFoundException("Missing hex model: " + name);
            return model;
        }

        private static Material CreateWaterMaterial(string name, Color color)
        {
            return LoadOrCreate(Art + "/" + name + ".mat", () =>
            {
                var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.4f);
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.SetOverrideTag("RenderType", "Transparent");
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetShaderPassEnabled("ShadowCaster", false);
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                return material;
            });
        }

        /// <summary>Places the artist's model under a new pivot, centred, with its top at y = 0.</summary>
        private static Transform AddModel(Transform parent, string name, GameObject source, Material material, out float height)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(parent, false);

            var model = (GameObject)PrefabUtility.InstantiatePrefab(source);
            model.name = "Model";
            model.transform.SetParent(pivot, false);

            var renderer = model.GetComponentInChildren<MeshRenderer>();
            renderer.sharedMaterial = material;
            Bounds bounds = renderer.bounds;
            model.transform.position += new Vector3(-bounds.center.x, -bounds.max.y, -bounds.center.z);
            height = bounds.size.y;
            return pivot;
        }

        private static GameObject CreateTile(string name, GameObject source, Material ground, Material treeMaterial,
            GameObject waterSource, Material waterMaterial)
        {
            string path = Prefabs + "/" + name + ".prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            // The root sits at the top of the ground. The model stays linked to the FBX,
            // so a re-export from the artist shows up without rebuilding anything.
            var root = new GameObject(name);
            Transform body = AddModel(root.transform, "Body", source, ground, out float height);

            Transform water = null;
            if (waterSource != null)
            {
                water = AddModel(root.transform, "Water", waterSource, waterMaterial, out float waterHeight);
                water.localScale = new Vector3(1f, 0.02f / waterHeight, 1f);
                water.GetComponentInChildren<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            var column = root.AddComponent<HexColumn>();
            Assign(column, "body", body);
            Assign(column, "water", water);
            var serialized = new SerializedObject(column);
            serialized.FindProperty("bodyHeight").floatValue = height;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            if (treeMaterial != null)
            {
                GameObject tree = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                tree.name = "PlaceholderTree";
                Object.DestroyImmediate(tree.GetComponent<Collider>());
                tree.transform.SetParent(root.transform, false);
                tree.transform.localPosition = new Vector3(0f, 1.1f, 0f);
                tree.transform.localScale = new Vector3(0.7f, 1.1f, 0.7f);
                tree.GetComponent<MeshRenderer>().sharedMaterial = treeMaterial;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateScene(HexWorldConfig config)
        {
            string configPath = AssetDatabase.GetAssetPath(config);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Opening a scene unloads unused assets, so the old reference may be dead.
            config = AssetDatabase.LoadAssetAtPath<HexWorldConfig>(configPath);

            var sun = new GameObject("Sun", typeof(Light));
            var light = sun.GetComponent<Light>();
            light.type = LightType.Directional;
            light.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(50f, -20f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.58f, 0.58f, 0.60f);

            var player = new GameObject("Player");
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = "Model";
            Object.DestroyImmediate(body.GetComponent<Collider>());
            body.transform.SetParent(player.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.7f, 0.9f, 0.7f);
            // Second material: a silhouette that shows when a mountain or tree is in the way.
            body.GetComponent<MeshRenderer>().sharedMaterials = new[]
            {
                CreateMaterial("Player", new Color(0.85f, 0.3f, 0.2f)),
                LoadOrCreate(Art + "/PlayerSeeThrough.mat", () => new Material(Shader.Find("HexaWarrior/SeeThrough"))),
            };

            var cameraObject = new GameObject("IsometricCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            var camera = cameraObject.GetComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10f;
            camera.nearClipPlane = 1f;
            camera.farClipPlane = 200f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.07f, 0.08f, 0.1f);
            var follow = cameraObject.AddComponent<IsometricCamera>();
            Assign(follow, "target", player.transform);
            follow.Follow();

            var mover = player.AddComponent<TestPlayerMover>();
            Assign(mover, "viewCamera", cameraObject.transform);
            Assign(mover, "world", config);
            player.transform.position = TestPlayerMover.FindSpawn(config);
            follow.Follow();

            var world = new GameObject("World").AddComponent<HexWorldStreamer>();
            Assign(world, "config", config);
            Assign(world, "viewCamera", camera);

            var canvas = new GameObject("DebugCanvas", typeof(Canvas), typeof(CanvasScaler));
            canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var textObject = new GameObject("Stats", typeof(Text));
            textObject.transform.SetParent(canvas.transform, false);
            var text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 18;
            text.color = Color.white;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(12f, -12f);
            rect.sizeDelta = new Vector2(400f, 80f);

            var stats = canvas.AddComponent<WorldStatsLabel>();
            Assign(stats, "world", world);
            Assign(stats, "label", text);
            Assign(stats, "player", mover);

            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), ScenePath);
        }

        private static void Assign(Object component, string field, Object value)
        {
            var serialized = new SerializedObject(component);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
