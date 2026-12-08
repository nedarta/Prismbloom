using System.Collections;
using System.IO;
using NUnit.Framework;
using Prismbloom.Core;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.TestTools;

namespace Prismbloom.Tests
{
    /// <summary>
    /// Renders the 3D board of a solved level into a 1080x1920 RenderTexture and saves
    /// it under docs/screenshots for visual review. Also acts as a rendering smoke test:
    /// it fails if the board cannot build or the capture is empty.
    /// </summary>
    public class SliceCaptureTests
    {
        [UnityTest]
        public IEnumerator CaptureSolvedLevelSixBoard()
        {
            var art = ArtLibrary.Load();

            var cameraGo = new GameObject("Capture Camera");
            var camera = cameraGo.AddComponent<Camera>();
            camera.orthographic = true;
            camera.transform.rotation = Quaternion.Euler(32f, 45f, 0f);
            camera.transform.position = new Vector3(0f, 0.25f, 0f) - camera.transform.forward * 24f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Hex("#1E1430");
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.allowHDR = false;
            var data = camera.GetUniversalAdditionalCameraData();
            data.renderShadows = true;

            GameApp.SetupLighting();
            var skyGo = new GameObject("Sky");
            var sky = skyGo.AddComponent<SkyView>();
            var skyMat = new Material(Resources.Load<Shader>("Shaders/GradientSky")) { name = "Gradient Sky" };
            skyMat.SetColor("_TopColor", Palette.Hex("#15102B"));
            skyMat.SetColor("_MidColor", Palette.Hex("#3E2859"));
            skyMat.SetColor("_BottomColor", Palette.Hex("#A9666E"));
            skyMat.SetFloat("_Stars", 0.55f);
            sky.Init(skyMat);

            var level = LevelJson.Parse(Resources.Load<TextAsset>("Levels/level_06").text, 6);
            var solution = LevelSearch.Solve(level);
            Assert.IsTrue(solution.Solved);
            foreach (var solved in solution.FinalLevel.Tiles)
            {
                var live = level.TileAt(solved.Pos);
                if (live != null) live.Orientation = solved.Orientation;
            }

            // Assign the portrait target before building so the camera fits the board
            // to a 9:16 frame rather than the editor's game view.
            var rt = new RenderTexture(1080, 1920, 24, RenderTextureFormat.ARGB32);
            camera.targetTexture = rt;

            var boardGo = new GameObject("Board");
            var board = boardGo.AddComponent<BoardView3D>();
            board.InputEnabled = false;
            board.Build(level, art, camera);
            Assert.IsTrue(board.IsSolved, "Solved level 6 should report solved in the 3D view");

            yield return null;
            yield return null;

            var tex = ReadTexture(rt);
            var nonBlack = CountNonBackground(tex);
            Assert.Greater(nonBlack, 1000, "Captured frame looks empty");

            var dir = Path.Combine(ProjectRoot(), "docs", "screenshots");
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, "3d-slice-level6.png"), tex.EncodeToPNG());

            camera.targetTexture = null;
            Object.Destroy(rt);
            Object.Destroy(tex);
            Object.Destroy(boardGo);
            Object.Destroy(skyGo);
            Object.Destroy(cameraGo);
        }

        private static Texture2D ReadTexture(RenderTexture rt)
        {
            var previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            return tex;
        }

        private static int CountNonBackground(Texture2D tex)
        {
            var count = 0;
            var pixels = tex.GetPixels();
            for (var i = 0; i < pixels.Length; i += 7)
            {
                var p = pixels[i];
                if (p.r + p.g + p.b > 0.45f || p.a < 0.99f) count++;
            }
            return count;
        }

        private static string ProjectRoot()
        {
            var dir = Directory.GetCurrentDirectory();
            while (!string.IsNullOrEmpty(dir))
            {
                if (Directory.Exists(Path.Combine(dir, "Assets")) && Directory.Exists(Path.Combine(dir, "Tools"))) return dir;
                dir = Path.GetDirectoryName(dir);
            }
            return Directory.GetCurrentDirectory();
        }
    }
}
