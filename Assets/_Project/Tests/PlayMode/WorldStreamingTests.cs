#if UNITY_EDITOR
using System.Collections;
using HexaWarrior.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace HexaWarrior.Tests
{
    public sealed class WorldStreamingTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/HexTestField.unity";

        [UnityTest]
        public IEnumerator WalkingFarKeepsOnlyTheViewAlive()
        {
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var world = Object.FindAnyObjectByType<HexWorldStreamer>();
            Transform player = GameObject.Find("Player").transform;
            Assert.Greater(world.ActiveTileCount, 0);
            Vector3 spawn = player.position;
            for (int i = 0; i < 30; i++) yield return null;
            Capture("start_later");

            int most = 0;
            for (int step = 1; step <= 60; step++)
            {
                player.position = new Vector3(step * 25f, 0f, step * -13f);
                yield return Settle(world);
                most = Mathf.Max(most, world.ActiveTileCount);
            }

            int objects = world.transform.childCount;
            Debug.Log($"[HexaWarrior] most active tiles {most}, chunks {world.LoadedChunkCount}, pooled objects {objects}");
            Assert.Less(most, 6000);
            Assert.Less(objects, 12000);
            Assert.AreEqual(world.ActiveTileCount, ActiveChildren(world.transform), "something outside the view is still running");
            Capture("far");

            player.position = spawn;
            yield return Settle(world);
            yield return null;
            Capture("start_revisited");
        }

        private static IEnumerator Settle(HexWorldStreamer world)
        {
            for (int frame = 0; frame < 120; frame++)
            {
                yield return null;
                if (world.PendingChunkCount == 0) yield break;
            }

            Assert.Fail("chunks never finished loading");
        }

        private static int ActiveChildren(Transform parent)
        {
            int count = 0;
            foreach (Transform child in parent)
            {
                if (child.gameObject.activeSelf) count++;
            }

            return count;
        }

        private static void Capture(string name)
        {
            string folder = System.Environment.GetEnvironmentVariable("HEXA_SHOTS");
            if (string.IsNullOrEmpty(folder)) return;

            Camera camera = Camera.main;
            var target = new RenderTexture(1280, 720, 24);
            var request = new RenderPipeline.StandardRequest { destination = target };
            RenderPipeline.SubmitRenderRequest(camera, request);

            RenderTexture.active = target;
            var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
            image.Apply();
            RenderTexture.active = null;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder, name + ".png"), image.EncodeToPNG());
        }
    }
}
#endif
