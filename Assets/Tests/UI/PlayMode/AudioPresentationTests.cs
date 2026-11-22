using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using CatFishSlap.Art;
using CatFishSlap.Phase1;
using CatFishSlap.Phase2;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatFishSlap.Phase5.Tests
{
    public sealed class AudioPresentationTests
    {
        private bool hadSfx, hadMusic;
        private float savedSfx, savedMusic;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            hadSfx = PlayerPrefs.HasKey(SfxDirector.VolumeKey);
            hadMusic = PlayerPrefs.HasKey("CFS.MusicVolume");
            savedSfx = PlayerPrefs.GetFloat(SfxDirector.VolumeKey);
            savedMusic = PlayerPrefs.GetFloat("CFS.MusicVolume");
            yield return SceneManager.LoadSceneAsync("MultiplayerGame", LoadSceneMode.Single);
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator CleanUp()
        {
            if (hadSfx) PlayerPrefs.SetFloat(SfxDirector.VolumeKey, savedSfx);
            else PlayerPrefs.DeleteKey(SfxDirector.VolumeKey);
            if (hadMusic) PlayerPrefs.SetFloat("CFS.MusicVolume", savedMusic);
            else PlayerPrefs.DeleteKey("CFS.MusicVolume");
            foreach (var manager in UnityEngine.Object.FindObjectsByType<NetworkManager>(FindObjectsSortMode.None))
            {
                if (manager.IsListening) manager.Shutdown();
                UnityEngine.Object.Destroy(manager.gameObject);
            }
            yield return null;
        }

        [Test]
        public void LibraryHasEveryCuratedCue()
        {
            var director = UnityEngine.Object.FindFirstObjectByType<SfxDirector>();
            Assert.That(director, Is.Not.Null);
            Assert.That(director.Library, Is.Not.Null);
            foreach (SfxCue cue in Enum.GetValues(typeof(SfxCue)))
                Assert.That(director.Library.Clip(cue), Is.Not.Null, cue.ToString());
            Assert.That(Enum.GetValues(typeof(SfxCue)).Length, Is.EqualTo(24));
        }

        [UnityTest]
        public IEnumerator EveryCueContainsAudibleSamplesAndCanBeDispatched()
        {
            var director = UnityEngine.Object.FindFirstObjectByType<SfxDirector>();
            director.SetVolume(0.7f);
            foreach (SfxCue cue in Enum.GetValues(typeof(SfxCue)))
            {
                var clip = director.Library.Clip(cue);
                Assert.That(clip, Is.Not.Null, cue.ToString());
                clip.LoadAudioData();
                var deadline = Time.realtimeSinceStartup + 5f;
                while (clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < deadline)
                    yield return null;
                Assert.That(clip.loadState, Is.EqualTo(AudioDataLoadState.Loaded), cue.ToString());
                Assert.That(clip.samples, Is.GreaterThan(0), cue.ToString());
                var samples = new float[clip.samples * clip.channels];
                Assert.That(clip.GetData(samples, 0), Is.True, cue.ToString());
                float peak = 0;
                foreach (var sample in samples)
                {
                    Assert.That(float.IsNaN(sample) || float.IsInfinity(sample), Is.False, cue.ToString());
                    peak = Mathf.Max(peak, Mathf.Abs(sample));
                }
                Assert.That(peak, Is.GreaterThan(0.001f), cue + " is silent");
                yield return new WaitForSecondsRealtime(0.1f);
                var before = director.PlayedCount;
                Assert.That(director.Play(cue), Is.True, cue.ToString());
                Assert.That(director.PlayedCount, Is.EqualTo(before + 1));
                Assert.That(director.LastCue, Is.EqualTo(cue));
                Debug.Log("[CFS-AUDIO-QA] " + cue + " samples=" + clip.samples + " peak=" + peak);
            }
        }

        [Test]
        public void RepeatedIdenticalPublicFishEventsHaveDistinctSerials()
        {
            var match = UnityEngine.Object.FindFirstObjectByType<MatchFlowController>();
            Assert.That(match, Is.Not.Null);
            var record = typeof(MatchFlowController).GetMethod("RecordFishEvent",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(record, Is.Not.Null);
            var before = match.LastFishEventSerial;
            record.Invoke(match, new object[] { "Pufferfish: POP" });
            Assert.That(match.LastFishEventSerial, Is.EqualTo(before + 1));
            record.Invoke(match, new object[] { "Pufferfish: POP" });
            Assert.That(match.LastFishEventSerial, Is.EqualTo(before + 2));
            Assert.That(match.LastFishEvent, Is.EqualTo("Pufferfish: POP"));
        }

        [Test]
        public void DisabledMenuButtonRespondsOnceWithoutSpamming()
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var director = canvas.GetComponent<SfxDirector>();
            director.SetVolume(0.7f);
            var buttonObject = new GameObject("DisabledFeedbackTest", typeof(RectTransform), typeof(Image),
                typeof(Button), typeof(MenuButtonFeedback));
            buttonObject.transform.SetParent(canvas.transform, false);
            var button = buttonObject.GetComponent<Button>();
            var feedback = buttonObject.GetComponent<MenuButtonFeedback>();
            feedback.Configure(Color.blue, Color.cyan);
            button.interactable = false;
            var before = director.PlayedCount;
            var pointer = new PointerEventData(EventSystem.current);
            feedback.OnPointerDown(pointer);
            feedback.OnPointerDown(pointer);
            Assert.That(director.PlayedCount, Is.EqualTo(before + 1));
            Assert.That(director.LastCue, Is.EqualTo(SfxCue.Disabled));
            UnityEngine.Object.Destroy(buttonObject);
        }

        [Test]
        public void OptionsSlidersAreSeparateAndSfxMuteSuppressesPlayback()
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.GetComponentInChildren<MainMenuPresentation>(true);
            menu.Show(MainMenuPresentation.Page.Options, true);
            var options = menu.transform.Find("MenuShell/MenuContent/OptionsPanel");
            Assert.That(options, Is.Not.Null);
            var music = options.Find("MusicVolume/Slider").GetComponent<Slider>();
            var sfx = options.Find("SfxVolume/Slider").GetComponent<Slider>();
            var director = canvas.GetComponent<SfxDirector>();
            Assert.That(music, Is.Not.SameAs(sfx));
            sfx.value = 0.6f;
            music.value = 0.23f;
            Assert.That(director.Volume, Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(PlayerPrefs.GetFloat("CFS.MusicVolume"), Is.EqualTo(0.23f).Within(0.001f));
            Assert.That(PlayerPrefs.GetFloat(SfxDirector.VolumeKey), Is.EqualTo(0.6f).Within(0.001f));
            sfx.value = 0;
            var before = director.PlayedCount;
            Assert.That(director.Play(SfxCue.Click), Is.False);
            Assert.That(director.PlayedCount, Is.EqualTo(before));
            Assert.That(music.value, Is.EqualTo(0.23f).Within(0.001f));
        }

        [UnityTest]
        public IEnumerator PrivateDrawAndPublicCountDoNotDoublePlay()
        {
            var director = UnityEngine.Object.FindFirstObjectByType<SfxDirector>();
            director.SetVolume(0.7f);
            var playDraw = typeof(SfxDirector).GetMethod("PlayGenericDraw",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(playDraw, Is.Not.Null);
            var before = director.PlayedCount;
            playDraw.Invoke(director, new object[] { 0.55f });
            yield return new WaitForSecondsRealtime(0.08f);
            playDraw.Invoke(director, new object[] { 0.35f });
            Assert.That(director.PlayedCount, Is.EqualTo(before + 1));
            yield return new WaitForSecondsRealtime(0.30f);
            playDraw.Invoke(director, new object[] { 0.55f });
            Assert.That(director.PlayedCount, Is.EqualTo(before + 2));
        }

        [UnityTest]
        public IEnumerator BothVolumeTracksReceivePointerRaycasts()
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var menu = canvas.GetComponentInChildren<MainMenuPresentation>(true);
            menu.Show(MainMenuPresentation.Page.Options, true);
            yield return null; // Let the layout groups calculate final rects.
            var options = menu.transform.Find("MenuShell/MenuContent/OptionsPanel");
            foreach (var name in new[] { "MusicVolume", "SfxVolume" })
            {
                var slider = options.Find(name + "/Slider").GetComponent<Slider>();
                var rect = (RectTransform)slider.transform;
                Assert.That(rect.rect.width, Is.GreaterThan(100));
                Assert.That(rect.rect.height, Is.GreaterThan(10));
                var screenPoint = RectTransformUtility.WorldToScreenPoint(null,
                    rect.TransformPoint(rect.rect.center));
                var pointer = new PointerEventData(EventSystem.current) { position = screenPoint };
                var hits = new List<RaycastResult>();
                EventSystem.current.RaycastAll(pointer, hits);
                Assert.That(hits.Count, Is.GreaterThan(0), name + " had no UI hit target");
                Assert.That(hits[0].gameObject, Is.EqualTo(slider.gameObject),
                    name + " did not receive the pointer at its visible track");
            }
        }

        [UnityTest]
        public IEnumerator ReusedBurstIsClickThroughAndCleansUp()
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var go = new GameObject("BurstTest", typeof(RectTransform));
            go.transform.SetParent(canvas.transform, false);
            var burst = go.AddComponent<PooledUiBurst>();
            burst.Initialize();
            burst.Trigger(Color.cyan, Vector2.zero, 90, 0.2f);
            Assert.That(burst.Active, Is.True);
            foreach (var image in go.GetComponentsInChildren<Image>())
                Assert.That(image.raycastTarget, Is.False);
            yield return new WaitForSecondsRealtime(0.25f);
            Assert.That(burst.Active, Is.False);
            foreach (var image in go.GetComponentsInChildren<Image>())
                Assert.That(image.enabled, Is.False);
            burst.Trigger(Color.yellow, Vector2.zero, 100, 0.2f);
            Assert.That(burst.Active, Is.True);
            UnityEngine.Object.Destroy(go);
        }

        [UnityTest]
        public IEnumerator SwordTrailAppearsOnlyDuringSlashAndResets()
        {
            var canvas = UnityEngine.Object.FindFirstObjectByType<Canvas>();
            var prefab = canvas.GetComponent<GameplayBoardView>().Library.slapRound.fisherCat1;
            var cat = UnityEngine.Object.Instantiate(prefab, canvas.transform).GetComponent<FisherCatAnimator>();
            cat.Attack(0);
            yield return new WaitForSecondsRealtime(0.31f);
            var trail = cat.transform.Find("SwordTrail0").GetComponent<Image>();
            Assert.That(trail.enabled, Is.True);
            Assert.That(trail.raycastTarget, Is.False);
            cat.Block(0);
            yield return null;
            Assert.That(trail.enabled, Is.False);
            yield return new WaitForSecondsRealtime(0.54f);
            Assert.That(cat.ShieldShatterCount, Is.EqualTo(1));
            cat.Block(1);
            yield return new WaitForSecondsRealtime(0.54f);
            Assert.That(cat.ShieldShatterCount, Is.EqualTo(2));
            cat.Block(0);
            yield return new WaitForSecondsRealtime(0.54f);
            Assert.That(cat.ShieldShatterCount, Is.EqualTo(3));
            UnityEngine.Object.Destroy(cat.gameObject);
        }
    }
}
