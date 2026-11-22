using CatFishSlap.Phase2;
using CatFishSlap.Phase3;
using Unity.Netcode;
using UnityEngine;

namespace CatFishSlap.Phase5
{
    // Local, cosmetic playback. The public controller result is the sole source for outcome cues.
    public sealed class SfxDirector : MonoBehaviour
    {
        public const string VolumeKey = "CFS.SfxVolume";
        private GameAudioLibrary library;
        private AudioSource[] sources;
        private MatchFlowController match;
        private bool connected;
        private int lastRpsTurn = -1, lastPrivateFishId, lastSlapId = -1;
        private int lastLockTurn = -1;
        private int lastFishCount, lastFishWeight;
        private RpsPhase previousPhase;
        private int lastFishEventSerial;
        private float lastHoverAt = -100f, lastSliderAt = -100f;
        private float lastDrawAt = -100f;
        private int nextSource;
        public float Volume { get; private set; }
        public int PlayedCount { get; private set; }
        public SfxCue LastCue { get; private set; }
        public GameAudioLibrary Library => library;

        public void Initialize(GameAudioLibrary asset)
        {
            library = asset;
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(VolumeKey, 0.7f));
            sources = new AudioSource[3];
            var voices = new GameObject("SfxVoices");
            voices.transform.SetParent(transform, false);
            for (var i = 0; i < sources.Length; i++)
            {
                sources[i] = voices.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].loop = false;
                sources[i].spatialBlend = 0;
                sources[i].priority = 128 + i;
                sources[i].volume = Volume;
            }
            match = FindFirstObjectByType<MatchFlowController>();
            if (library == null) Debug.LogError("[CFS-SFX] GameAudioLibrary missing from Resources.");
        }

        public void SetVolume(float value)
        {
            Volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, Volume);
            if (sources != null) foreach (var source in sources) source.volume = Volume;
            if (Volume <= 0 && sources != null)
                foreach (var source in sources) source.Stop();
        }

        public bool Play(SfxCue cue, float gain = 1f)
        {
            if (library == null || sources == null || Volume <= 0) return false;
            var clip = library.Clip(cue);
            if (clip == null) return false;
            if (cue == SfxCue.Hover)
            {
                if (Time.unscaledTime - lastHoverAt < 0.085f) return false;
                lastHoverAt = Time.unscaledTime;
                gain *= 0.38f;
            }
            var source = sources[nextSource++ % sources.Length];
            source.pitch = 1f;
            source.PlayOneShot(clip, Mathf.Clamp01(gain));
            PlayedCount++;
            LastCue = cue;
            Debug.Log("[CFS-SFX] " + cue);
            return true;
        }

        public void SliderFeedback()
        {
            if (Time.unscaledTime - lastSliderAt < 0.12f) return;
            lastSliderAt = Time.unscaledTime;
            Play(SfxCue.Hover, 0.7f);
        }

        private void PlayGenericDraw(float gain)
        {
            // Owner-only packet and public collection count can arrive on different frames.
            if (Time.unscaledTime - lastDrawAt < 0.28f) return;
            lastDrawAt = Time.unscaledTime;
            Play(SfxCue.Draw, gain);
        }

        private void Update()
        {
            var nowConnected = match != null && match.IsSpawned &&
                NetworkManager.Singleton != null && NetworkManager.Singleton.IsConnectedClient;
            if (!nowConnected)
            {
                if (connected) ResetSession();
                return;
            }
            if (!connected)
            {
                connected = true;
                previousPhase = match.Phase;
                lastFishEventSerial = match.LastFishEventSerial;
                var packet = match.LocalFish;
                lastPrivateFishId = packet.HasLastDraw ? packet.LastDraw.InstanceId : 0;
                lastRpsTurn = match.Phase == RpsPhase.RPSResult ? match.Result.TurnId : -1;
                lastSlapId = match.MatchPublic.SlapId;
                var fishState = match.FishPublic;
                lastFishCount = fishState.Player1FishCount + fishState.Player2FishCount;
                lastFishWeight = fishState.Player1WeightKg + fishState.Player2WeightKg;
                return;
            }
            var phase = match.Phase;
            if (phase != previousPhase)
            {
                if (phase == RpsPhase.SlapPending || phase == RpsPhase.SlapPatternSelection)
                    if (previousPhase != RpsPhase.SlapPending && previousPhase != RpsPhase.SlapPatternSelection)
                        Play(SfxCue.SlapStart, 0.72f);
                if (phase == RpsPhase.SlapResult) Play(SfxCue.Confirm, 0.48f);
                if (phase == RpsPhase.RoundComplete && match.MatchPublic.MatchWinner == 0)
                {
                    var localPlayer = NetworkManager.Singleton.IsHost ? 1 : 2;
                    Play(match.MatchPublic.RoundWinner == localPlayer ? SfxCue.Confirm : SfxCue.Back, 0.68f);
                }
                previousPhase = phase;
            }
            if (phase == RpsPhase.RPSResult && match.Result.Resolved && match.Result.TurnId != lastRpsTurn)
            {
                lastRpsTurn = match.Result.TurnId;
                Play(SfxCue.Reveal, 0.7f);
                var result = match.Result;
                if (result.Winner == 0) Play(SfxCue.Click, 0.55f);
                else
                {
                    var card = result.Winner == 1 ? result.Player1Card : result.Player2Card;
                    Play(card.Symbol == RpsSymbol.Rock ? SfxCue.Rock :
                        card.Symbol == RpsSymbol.Paper ? SfxCue.Paper : SfxCue.Scissors, 0.72f);
                }
            }
            if (phase == RpsPhase.RPSSelection && match.TurnId != lastLockTurn)
            {
                var mineLocked = NetworkManager.Singleton.IsHost ? match.HostLocked : match.ClientLocked;
                if (mineLocked)
                {
                    lastLockTurn = match.TurnId;
                    Play(SfxCue.Lock, 0.62f);
                }
            }
            var privateFish = match.LocalFish;
            if (privateFish.HasLastDraw && privateFish.LastDraw.InstanceId != lastPrivateFishId)
            {
                lastPrivateFishId = privateFish.LastDraw.InstanceId;
                PlayGenericDraw(0.55f); // Generic: the opponent never hears a private identity.
            }
            var fishStateNow = match.FishPublic;
            var fishCount = fishStateNow.Player1FishCount + fishStateNow.Player2FishCount;
            var fishWeight = fishStateNow.Player1WeightKg + fishStateNow.Player2WeightKg;
            if (fishCount > lastFishCount) PlayGenericDraw(0.35f);
            if (fishWeight > lastFishWeight && phase == RpsPhase.WeightUpdate)
                Play(SfxCue.Confirm, 0.38f);
            lastFishCount = fishCount;
            lastFishWeight = fishWeight;
            var publicEvent = match.LastFishEvent;
            if (match.LastFishEventSerial != lastFishEventSerial)
            {
                lastFishEventSerial = match.LastFishEventSerial;
                if (!string.IsNullOrEmpty(publicEvent))
                {
                    if (publicEvent.Contains("Pufferfish:") || publicEvent.Contains("drew Pufferfish"))
                        Play(SfxCue.Puffer, 0.65f);
                    else if (publicEvent.Contains("restored 1 HP") || publicEvent.Contains("gained 2kg at full HP"))
                        Play(SfxCue.Heal, 0.62f);
                    else if (publicEvent.Contains("Ink time penalty")) Play(SfxCue.Ink, 0.55f);
                    else if (publicEvent.Contains("doubled Fish progress")) Play(SfxCue.Whale, 0.65f);
                    else if (publicEvent.Contains("Wild Snake revealed")) Play(SfxCue.Snake, 0.58f);
                    else if (publicEvent.Contains("qualified for Slap")) Play(SfxCue.Confirm, 0.5f);
                }
            }
            if (match.MatchPublic.SlapId != lastSlapId)
                lastSlapId = match.MatchPublic.SlapId;
        }

        public void ResetSession()
        {
            connected = false;
            lastRpsTurn = -1;
            lastLockTurn = -1;
            lastPrivateFishId = 0;
            lastSlapId = -1;
            lastFishCount = lastFishWeight = 0;
            lastFishEventSerial = 0;
            lastDrawAt = -100f;
            if (sources != null) foreach (var source in sources) source.Stop();
        }
    }
}
