using UnityEngine;

namespace CatFishSlap.Phase5
{
    public enum SfxCue
    {
        Hover, Click, Confirm, Back, Disabled, CardTap, Lock, Reveal,
        Rock, Paper, Scissors, Draw, Puffer, Heal, Ink, Whale, Snake,
        SlapStart, Slash, Hit, Block, Shatter, Victory, Defeat
    }

    [CreateAssetMenu(fileName = "GameAudioLibrary", menuName = "CatFishSlap/Game Audio Library")]
    public sealed class GameAudioLibrary : ScriptableObject
    {
        [Header("Menu and UI")]
        public AudioClip hover, click, confirm, back, disabled;
        [Header("RPS")]
        public AudioClip cardTap, lockCard, reveal, rock, paper, scissors;
        [Header("Fish")]
        public AudioClip draw, puffer, heal, ink, whale, snake;
        [Header("Slap")]
        public AudioClip slapStart, slash, hit, block, shatter;
        [Header("Results")]
        public AudioClip victory, defeat;

        public AudioClip Clip(SfxCue cue)
        {
            switch (cue)
            {
                case SfxCue.Hover: return hover;
                case SfxCue.Click: return click;
                case SfxCue.Confirm: return confirm;
                case SfxCue.Back: return back;
                case SfxCue.Disabled: return disabled;
                case SfxCue.CardTap: return cardTap;
                case SfxCue.Lock: return lockCard;
                case SfxCue.Reveal: return reveal;
                case SfxCue.Rock: return rock;
                case SfxCue.Paper: return paper;
                case SfxCue.Scissors: return scissors;
                case SfxCue.Draw: return draw;
                case SfxCue.Puffer: return puffer;
                case SfxCue.Heal: return heal;
                case SfxCue.Ink: return ink;
                case SfxCue.Whale: return whale;
                case SfxCue.Snake: return snake;
                case SfxCue.SlapStart: return slapStart;
                case SfxCue.Slash: return slash;
                case SfxCue.Hit: return hit;
                case SfxCue.Block: return block;
                case SfxCue.Shatter: return shatter;
                case SfxCue.Victory: return victory;
                case SfxCue.Defeat: return defeat;
                default: return null;
            }
        }
    }
}
