using UnityEngine;

namespace Kongjwi
{
    public enum GameSound { Step, Toad, Fall, Clear, Click }
    [RequireComponent(typeof(AudioSource))]
    public sealed class GameSoundPlayer : MonoBehaviour
    {
        const string MutedKey = "Kongjwi.Sound.muted";
        public AudioSource source;
        [Range(0, 1)] public float volume = .35f;
        public bool muted;
        public AudioClip step, toad, fall, clear, click;
        [Tooltip("물이 넘칠 때 나는 소리의 크기. 0이면 끕니다.")]
        [Range(0, 1)] public float spillVolume = .55f;
        [Tooltip("넘침 소리가 커지고 작아지는 속도.")]
        [Min(0)] public float spillFadeSpeed = 2.5f;
        [Tooltip("물이 멈춘 뒤 넘침 소리가 사라지는 속도.")]
        [Min(0)] public float spillDecaySpeed = 5;
        [Header("배경음악 / Music")]
        [Tooltip("배경음악 크기. 0이면 끕니다. 길마다 다른 곡이 코드로 만들어집니다(StageMusic).")]
        [Range(0, 1)] public float musicVolume = .32f;
        [Tooltip("곡이 바뀌거나 쉬기·넘어짐 때 소리가 줄고 커지는 데 걸리는 시간(초).")]
        [Min(.05f)] public float musicFadeSeconds = 1.2f;
        [Header("발소리 음높이 / Step pitch")]
        [Tooltip("작은 걸음일 때(x)와 큰 걸음일 때(y)의 음높이. 큰 걸음이 더 묵직하게 들립니다.")]
        public Vector2 stepPitchBySize = new Vector2(1.1f, .88f);
        [Tooltip("왼발 / 오른발 소리를 조금 다르게 해서 '척, 척' 리듬이 들리게 합니다.")]
        public float leftFootPitch = 1, rightFootPitch = 1.07f;
        [Tooltip("매번 살짝 달라지는 음높이 폭. 같은 소리 반복 느낌을 줄입니다.")]
        [Range(0, .2f)] public float pitchJitter = .04f;
        AudioSource[] pitched;
        int nextPitched;
        AudioSource spillSource;
        float spillTarget;
        void Awake()
        {
            if (PlayerPrefs.HasKey(MutedKey)) muted = PlayerPrefs.GetInt(MutedKey) != 0;
            if (!GetComponent<StageMusic>()) gameObject.AddComponent<StageMusic>().sound = this;
        }
        public void SetMuted(bool value)
        {
            muted = value;
            PlayerPrefs.SetInt(MutedKey, value ? 1 : 0); PlayerPrefs.Save();
        }
        AudioClip Clip(GameSound sound) => sound switch { GameSound.Step => step, GameSound.Toad => toad, GameSound.Fall => fall, GameSound.Clear => clear, _ => click };
        public void Play(GameSound sound, float gain = 1)
        {
            if (muted || !source) return;
            var clip = Clip(sound);
            if (clip) source.PlayOneShot(clip, volume * gain);
        }
        // One-shot at its own pitch, on a small pool of sources so overlapping steps do not bend each other.
        public void PlayPitched(GameSound sound, float gain, float pitch)
        {
            if (muted || !source) return;
            var clip = Clip(sound);
            if (!clip) return;
            if (pitched == null)
            {
                pitched = new AudioSource[4];
                for (int i = 0; i < pitched.Length; i++)
                {
                    var s = gameObject.AddComponent<AudioSource>();
                    s.playOnAwake = false; s.outputAudioMixerGroup = source.outputAudioMixerGroup; s.spatialBlend = source.spatialBlend;
                    pitched[i] = s;
                }
            }
            var player = pitched[nextPitched]; nextPitched = (nextPitched + 1) % pitched.Length;
            player.pitch = pitch;
            player.PlayOneShot(clip, volume * gain);
        }
        public void PlayStep(int side, float gain, float size)
        {
            float pitch = Mathf.Lerp(stepPitchBySize.x, stepPitchBySize.y, Mathf.Clamp01(size)) * (side == 0 ? leftFootPitch : rightFootPitch);
            PlayPitched(GameSound.Step, gain, pitch * (1 + Random.Range(-pitchJitter, pitchJitter)));
        }
        // Called on every physics tick that loses water; the sound fades by itself when the calls stop.
        public void Spill(float intensity) { spillTarget = Mathf.Max(spillTarget, Mathf.Clamp01(intensity)); }
        void Update()
        {
            if (spillTarget <= 0 && !spillSource) return;
            if (!spillSource)
            {
                spillSource = gameObject.AddComponent<AudioSource>();
                spillSource.clip = MakeSpillLoop(); spillSource.loop = true; spillSource.playOnAwake = false; spillSource.volume = 0;
            }
            float goal = muted || spillTarget <= 0 ? 0 : (.35f + .65f * spillTarget) * volume * spillVolume;
            spillSource.volume = Mathf.MoveTowards(spillSource.volume, goal, Time.unscaledDeltaTime * spillFadeSpeed);
            spillTarget = Mathf.MoveTowards(spillTarget, 0, Time.unscaledDeltaTime * spillDecaySpeed);
            if (spillSource.volume > .001f) { if (!spillSource.isPlaying) spillSource.Play(); }
            else if (spillSource.isPlaying) spillSource.Stop();
        }
        // Short splashing loop: filtered noise for the pour plus a few rising droplets.
        static AudioClip MakeSpillLoop()
        {
            const int Rate = 22050; int count = (int)(Rate * 1.4f);
            var data = new float[count]; var random = new System.Random(7);
            float low = 0, band = 0;
            for (int i = 0; i < count; i++)
            {
                float white = (float)random.NextDouble() * 2 - 1;
                low += (white - low) * .32f; band += (low - band) * .06f;
                float swell = .55f + .45f * Mathf.Sin(i * Mathf.PI * 2 * 3 / count) * Mathf.Sin(i * Mathf.PI * 2 * 7 / count);
                data[i] = (low - band) * .5f * swell;
            }
            for (int drop = 0; drop < 9; drop++)
            {
                int start = random.Next(count - Rate / 5); int length = Rate / 14 + random.Next(Rate / 14);
                float frequency = 520 + (float)random.NextDouble() * 900, phase = 0, gain = .16f + (float)random.NextDouble() * .14f;
                for (int i = 0; i < length; i++)
                {
                    float t = i / (float)length;
                    phase += Mathf.PI * 2 * frequency * (1 + t * .9f) / Rate;
                    data[start + i] += Mathf.Sin(phase) * gain * Mathf.Sin(t * Mathf.PI) * (1 - t);
                }
            }
            int fade = Rate / 20;
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; data[i] *= k; data[count - 1 - i] *= k; }
            var clip = AudioClip.Create("Water spill (generated)", count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
