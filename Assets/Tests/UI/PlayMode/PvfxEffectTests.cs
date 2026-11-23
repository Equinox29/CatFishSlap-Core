using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace CatFishSlap.Phase5.Tests
{
    public sealed class PvfxEffectTests
    {
        private static readonly string[] Effects =
        {
            "hit-spark", "crit-hit", "block-guard", "parry", "punch-hit", "shockwave-ring", "quickdraw-slash",
            "sword-combo", "heal-plus", "heart-pickup", "star-burst-pickup", "level-up", "water-splash",
            "ripple", "bubble-burst", "stun-stars"
        };

        [Test]
        public void EveryBundledEffectLoadsWithFrames()
        {
            foreach (var effect in Effects)
                Assert.That(PvfxEffectPlayer.FrameCount(effect), Is.GreaterThan(4), effect);
            Assert.That(PvfxEffectPlayer.FrameCount("does-not-exist"), Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator EffectPlaysThenDisappearsAndIsClickThrough()
        {
            PlayerPrefs.SetInt("CFS_ReducedMotion", 0);
            var root = new GameObject("PvfxTest", typeof(RectTransform));
            var player = root.AddComponent<PvfxEffectPlayer>();
            player.Initialize();
            Assert.That(player.Play("hit-spark", Vector2.zero, 2f), Is.True);
            Assert.That(player.Play("missing-effect", Vector2.zero, 2f), Is.False);
            Assert.That(player.ActiveCount, Is.EqualTo(1));
            var image = root.transform.GetChild(0).GetComponent<Image>();
            Assert.That(image.enabled, Is.True);
            Assert.That(image.raycastTarget, Is.False);
            Assert.That(image.sprite, Is.Not.Null);
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.That(player.ActiveCount, Is.EqualTo(0));
            Assert.That(image.enabled, Is.False);
            Object.Destroy(root);
        }
    }
}
