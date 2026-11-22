using System;
using UnityEditor;
using UnityEngine;

namespace CatFishSlap.Phase5.Editor
{
    public static class AudioLibraryInstaller
    {
        private const string AssetPath = "Assets/Audio/SFX/Resources/GameAudioLibrary.asset";

        [MenuItem("CatFishSlap/Audio/Install Phase 7E Library")]
        public static void Install()
        {
            var library = AssetDatabase.LoadAssetAtPath<GameAudioLibrary>(AssetPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<GameAudioLibrary>();
                AssetDatabase.CreateAsset(library, AssetPath);
            }
            library.hover = Clip("UI/Hover"); library.click = Clip("UI/Click");
            library.confirm = Clip("UI/Confirm"); library.back = Clip("UI/Back");
            library.disabled = Clip("UI/Disabled");
            library.cardTap = Clip("RPS/CardTap"); library.lockCard = Clip("RPS/Lock");
            library.reveal = Clip("RPS/Reveal"); library.rock = Clip("RPS/Rock");
            library.paper = Clip("RPS/Paper"); library.scissors = Clip("RPS/Scissors");
            library.draw = Clip("Fish/Draw"); library.puffer = Clip("Fish/Puffer");
            library.heal = Clip("Fish/Heal"); library.ink = Clip("Fish/Ink");
            library.whale = Clip("Fish/Whale"); library.snake = Clip("Fish/Snake");
            library.slapStart = Clip("Slap/Start"); library.slash = Clip("Slap/Slash");
            library.hit = Clip("Slap/Hit"); library.block = Clip("Slap/Block");
            library.shatter = Clip("Slap/Shatter");
            library.victory = Clip("Results/Victory"); library.defeat = Clip("Results/Defeat");
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            for (var i = 0; i < Enum.GetValues(typeof(SfxCue)).Length; i++)
            {
                var cue = (SfxCue)i;
                var clip = library.Clip(cue);
                if (clip == null) throw new InvalidOperationException("Missing cue " + cue);
                if (clip.length > 4f) throw new InvalidOperationException("SFX too long: " + cue + " " + clip.length);
                Debug.Log("[CFS-SFX] CLIP " + cue + " " + clip.length.ToString("F2") + "s");
            }
            Debug.Log("[CFS-SFX] Installed 24 verified clips in " + AssetPath);
        }

        private static AudioClip Clip(string name)
        {
            var path = "Assets/Audio/SFX/" + name + ".ogg";
            var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip == null) throw new InvalidOperationException("Missing imported audio " + path);
            return clip;
        }
    }
}
