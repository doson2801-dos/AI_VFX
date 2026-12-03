using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace SlotFive.Tests
{
    /// <summary>Plays the real Slot Five scene, drives the player's sprite animation through every clip and saves
    /// screenshots of the fighter area (SF_CAPTURE_DIR, default Temp/SpriteAnimCapture). Trial check for the
    /// kimono swordsman B sprite sheets; skipped when Resources/SlotFive/PlayerSpriteAnim is missing.</summary>
    public class SpriteAnimInGameCapture
    {
        [UnityTest]
        public IEnumerator PlayerSpriteAnim_RunsInGame()
        {
            if (Resources.Load<SpriteAnimSet>("SlotFive/PlayerSpriteAnim") == null) { Assert.Ignore("no PlayerSpriteAnim"); yield break; }
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode("Assets/SlotFive/Scenes/SlotFive.unity",
                new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            for (int i = 0; i < 20; i++) yield return null;
            var game = Object.FindObjectOfType<SlotFiveGame>();
            Assert.NotNull(game, "SlotFiveGame in scene");
            var anim = (SpriteSheetAnimator)typeof(SlotFiveGame).GetField("_playerAnim", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(game);
            Assert.NotNull(anim, "player sprite animator attached");
            var canvas = game.GetComponentInChildren<Canvas>() ?? Object.FindObjectOfType<Canvas>();
            var cam = canvas.worldCamera != null ? canvas.worldCamera : Camera.main;
            string dir = System.Environment.GetEnvironmentVariable("SF_CAPTURE_DIR");
            if (string.IsNullOrEmpty(dir)) dir = "Temp/SpriteAnimCapture";
            Directory.CreateDirectory(dir);
            var log = new List<string>();
            int shot = 0;
            foreach (var clip in new[] { "idle", "attack", "skill", "hit", "run", "idle", "die" })
            {
                anim.Play(clip);
                int waited = 0;
                float t0 = Time.realtimeSinceStartup;
                while (anim.Current != clip && Time.realtimeSinceStartup - t0 < 6f) { waited++; yield return new WaitForSeconds(0.02f); }
                Assert.AreEqual(clip, anim.Current, $"reached {clip}");
                int lastFrame = -1, n = 0;
                float t1 = Time.realtimeSinceStartup;
                while (anim.Current == clip && n < 6 && Time.realtimeSinceStartup - t1 < 6f)
                {
                    if (anim.Frame != lastFrame)
                    {
                        lastFrame = anim.Frame; n++;
                        Capture(cam, Path.Combine(dir, $"{shot++:00}_{clip}_{anim.Frame}.png"));
                        log.Add($"{clip}:{anim.Frame}");
                    }
                    yield return new WaitForSeconds(0.01f);
                }
            }
            File.WriteAllLines(Path.Combine(dir, "sequence.txt"), log);
        }

        static void Capture(Camera cam, string path)
        {
            var rt = new RenderTexture(540, 960, 24);
            var prev = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = prev;
            RenderTexture.active = rt;
            var tex = new Texture2D(540, 960, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 540, 960), 0, 0); tex.Apply();
            RenderTexture.active = null;
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.Destroy(tex); rt.Release();
        }
    }
}
