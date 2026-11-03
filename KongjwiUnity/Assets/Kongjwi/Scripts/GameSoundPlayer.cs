using UnityEngine;

namespace Kongjwi
{
    public enum GameSound { Step, Toad, Fall, Clear, Click }
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameSoundPlayer : MonoBehaviour
    {
        public AudioSource source;
        [Range(0, 1)] public float volume = .35f;
        public bool muted;
        public AudioClip step, toad, fall, clear, click;
        public void Play(GameSound sound, float gain = 1)
        {
            if (muted || !source) return;
            var clip = sound switch { GameSound.Step => step, GameSound.Toad => toad, GameSound.Fall => fall, GameSound.Clear => clear, _ => click };
            if (clip) source.PlayOneShot(clip, volume * gain);
        }
    }
}
