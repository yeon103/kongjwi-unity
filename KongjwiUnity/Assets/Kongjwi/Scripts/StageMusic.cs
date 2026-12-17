using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Kongjwi
{
    // 길마다 다른 국악풍 배경음악. 파일 없이 코드로 곡을 지어 반복 재생한다.
    // 같은 길은 언제나 같은 곡. 장단, 빠르기, 조(평조/계면조), 악기, 가락이 길마다 다르다.
    [DisallowMultipleComponent]
    public sealed class StageMusic : MonoBehaviour
    {
        const int Rate = 22050, MenuTrack = 100, EndlessTrack = 101;
        public GameSession session;
        public GameSoundPlayer sound;
        AudioSource current, previous;
        int playing = -1;
        readonly Dictionary<int, AudioClip> clips = new Dictionary<int, AudioClip>();
        readonly Dictionary<int, Task<float[]>> jobs = new Dictionary<int, Task<float[]>>();

        void Awake()
        {
            if (!sound) sound = GetComponent<GameSoundPlayer>();
            current = NewSource(); previous = NewSource();
        }
        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false; s.loop = true; s.volume = 0; s.spatialBlend = 0; s.priority = 0;
            return s;
        }

        int WantedTrack()
        {
            if (!session) return -1;
            if (session.State == SessionState.Menu) return MenuTrack;
            if (session.IsEndless) return EndlessTrack;
            return session.StageIndex;
        }
        float Duck()
        {
            switch (session.State)
            {
                case SessionState.Paused: return .45f;
                case SessionState.Falling: case SessionState.Failed: return .35f;
                case SessionState.Cleared: return .3f;
                default: return 1;
            }
        }

        void Update()
        {
            if (!session) session = FindFirstObjectByType<GameSession>();
            int want = WantedTrack();
            if (want < 0) return;
            // 길 지도에서 고른 길 곡은 미리 지어 둔다.
            if (want == MenuTrack) Prepare(session.IsEndless ? EndlessTrack : session.StageIndex);
            if (want != playing && Ready(want, out var clip))
            {
                (current, previous) = (previous, current);
                current.clip = clip; current.volume = 0; current.time = 0; current.Play();
                playing = want;
            }
            float target = sound && !sound.muted ? sound.musicVolume * Duck() : 0;
            float fade = Time.unscaledDeltaTime / Mathf.Max(.05f, sound ? sound.musicFadeSeconds : 1);
            current.volume = Mathf.MoveTowards(current.volume, target, fade * Mathf.Max(.05f, target));
            previous.volume = Mathf.MoveTowards(previous.volume, 0, fade * .6f);
            if (previous.isPlaying && previous.volume <= .001f) previous.Stop();
        }

        void Prepare(int track)
        {
            if (track < 0 || clips.ContainsKey(track) || jobs.ContainsKey(track)) return;
            var tune = TuneFor(track);
            jobs[track] = Task.Run(() => Compose(tune));
        }
        bool Ready(int track, out AudioClip clip)
        {
            if (clips.TryGetValue(track, out clip)) return true;
            Prepare(track);
            var job = jobs[track];
            if (!job.IsCompleted) return false;
            jobs.Remove(track);
            if (job.IsFaulted) { Debug.LogWarning("Music failed: " + job.Exception); clips[track] = clip = null; return false; }
            var data = job.Result;
            clip = AudioClip.Create("Music " + track + " (generated)", data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[track] = clip;
            return true;
        }

        // ------------------------------------------------------------ 곡 정보
        enum Inst { None, Gayageum, Daegeum, Haegeum, Bell }
        sealed class Tune
        {
            public int seed, root, beats, sub; public float bpm, density, drums = .6f; public bool gyemyeon;
            public Inst lead, counter; public string jangdan;
        }
        // 장단: D 덩(북편+채편), K 쿵(북편), T 덕(채편), 소문자는 여리게, . 쉼.
        const string Semachi = "D.DTK.T..", Gutgeori = "D.TK.TK.TT.T", Jajinmori = "D.KT.K.KT.t.", Hwimori = "D.KTD.KT",
            Sway = "D.tK.t", Jungmori = "D..t..K..T..", Lullaby = "k.....t.....", Waltz = "K.t.t.";

        static Tune T(int seed, bool gye, string jang, float bpm, Inst lead, Inst counter, int root, float density, float drums = .6f)
        {
            int beats, sub;
            switch (jang)
            {
                case Semachi: beats = 3; sub = 3; break;
                case Hwimori: beats = 4; sub = 2; break;
                case Sway: beats = 2; sub = 3; break;
                case Waltz: beats = 3; sub = 2; break;
                default: beats = 4; sub = 3; break;
            }
            return new Tune { seed = seed, gyemyeon = gye, jangdan = jang, beats = beats, sub = sub, bpm = bpm, lead = lead, counter = counter, root = root, density = density, drums = drums };
        }
        static Tune TuneFor(int track)
        {
            switch (track)
            {
                case 0: return T(11, false, Semachi, 84, Inst.Gayageum, Inst.Daegeum, 55, .45f, .5f);     // 우물 앞 첫걸음
                case 1: return T(23, false, Jajinmori, 100, Inst.Gayageum, Inst.Bell, 57, .6f);            // 두꺼비 마실길
                case 2: return T(37, false, Gutgeori, 72, Inst.Daegeum, Inst.Gayageum, 53, .45f);         // 구멍 난 논두렁
                case 3: return T(41, false, Sway, 64, Inst.Haegeum, Inst.Gayageum, 55, .5f);              // 출렁이는 고갯길
                case 4: return T(53, true, Jungmori, 76, Inst.Haegeum, Inst.Daegeum, 57, .5f);            // 집 앞이 제일 멀다
                case 5: return T(67, false, Jajinmori, 112, Inst.Gayageum, Inst.Bell, 60, .65f);          // 징검다리 개울가
                case 6: return T(71, false, Hwimori, 132, Inst.Gayageum, Inst.None, 62, .7f);             // 폴짝폴짝 두꺼비
                case 7: return T(83, false, Gutgeori, 84, Inst.Daegeum, Inst.Haegeum, 57, .55f);          // 바람 부는 장터 언덕
                case 8: return T(97, true, Semachi, 80, Inst.Gayageum, Inst.Daegeum, 52, .5f);            // 두꺼비 연못
                case 9: return T(101, false, Hwimori, 140, Inst.Haegeum, Inst.Gayageum, 58, .75f, 1);     // 원님 댁 큰 잔치
                case 10: return T(113, false, Semachi, 70, Inst.Bell, Inst.Gayageum, 60, .4f, .3f);       // 달걀 심부름
                case 11: return T(127, true, Sway, 56, Inst.Bell, Inst.Daegeum, 62, .35f, .25f);          // 꽁꽁 언 개울
                case 12: return T(131, false, Gutgeori, 78, Inst.Haegeum, Inst.Gayageum, 53, .5f);        // 뜨끈한 국 배달
                case 13: return T(149, true, Sway, 66, Inst.Gayageum, Inst.Haegeum, 55, .5f);             // 출렁출렁 흔들다리
                case 14: return T(151, true, Lullaby, 52, Inst.Daegeum, Inst.Bell, 57, .3f, .2f);         // 자장자장 밤길
                case 15: return T(163, true, Jungmori, 70, Inst.Gayageum, Inst.Haegeum, 52, .45f);        // 비 오는 날 깨진 독
                case 16: return T(179, true, Semachi, 76, Inst.Bell, Inst.Haegeum, 60, .45f, .45f);       // 얼음 위 국 배달
                case 17: return T(181, true, Hwimori, 128, Inst.Haegeum, Inst.Gayageum, 57, .7f, 1);      // 한밤의 잔치 준비
                case EndlessTrack: return T(193, false, Jajinmori, 116, Inst.Daegeum, Inst.Gayageum, 55, .6f);
                case MenuTrack: return T(7, false, Waltz, 76, Inst.Gayageum, Inst.Daegeum, 55, .4f, .35f);
                default: return T(200 + track, (track & 1) == 1, Gutgeori, 80, Inst.Gayageum, Inst.Daegeum, 55, .5f);
            }
        }

        // ------------------------------------------------------------ 작곡
        struct Note { public int at, len, degree; }
        static readonly int[] Pyeongjo = { 0, 2, 5, 7, 9 }, Gyemyeonjo = { 0, 3, 5, 7, 10 };

        static List<int> BarRhythm(Tune tune, System.Random r, bool final)
        {
            var lens = new List<int>();
            int free = final ? Mathf.Max(1, tune.beats / 2) : tune.beats;
            for (int b = 0; b < free; b++)
            {
                double x = r.NextDouble();
                if (tune.sub == 3)
                {
                    double p3 = .55 - .4 * tune.density;
                    if (x < p3) lens.Add(3);
                    else if (x < p3 + .3) { lens.Add(2); lens.Add(1); }
                    else if (x < p3 + .42) { lens.Add(1); lens.Add(2); }
                    else { lens.Add(1); lens.Add(1); lens.Add(1); }
                }
                else
                {
                    if (x < .62 - .4 * tune.density) lens.Add(2); else { lens.Add(1); lens.Add(1); }
                }
            }
            if (final) lens.Add((tune.beats - free) * tune.sub);
            return lens;
        }
        static List<Note> Phrase(Tune tune, System.Random r, int center, int end, int bars = 4)
        {
            var notes = new List<Note>();
            int barLen = tune.beats * tune.sub, d = center + r.Next(-1, 2);
            for (int bar = 0; bar < bars; bar++)
            {
                var lens = BarRhythm(tune, r, bar == bars - 1);
                int at = bar * barLen;
                for (int i = 0; i < lens.Count; i++)
                {
                    bool last = bar == bars - 1 && i == lens.Count - 1, beforeLast = bar == bars - 1 && i == lens.Count - 2;
                    float t = at / (float)(bars * barLen);
                    int target = center + Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * 2);
                    double x = r.NextDouble();
                    int step = x < .3 ? -1 : x < .6 ? 1 : x < .72 ? -2 : x < .84 ? 2 : x < .92 ? 0 : x < .96 ? 3 : -3;
                    if (Mathf.Abs(d + step - target) > 2 && r.NextDouble() < .7) step = -step;
                    d = Mathf.Clamp(d + step, 2, 11);
                    if (last) d = end;
                    else if (beforeLast) d = end + (r.NextDouble() < .5 ? 1 : -1);
                    bool rest = !last && !beforeLast && lens[i] == 1 && r.NextDouble() < .14 * (1 - tune.density);
                    notes.Add(new Note { at = at, len = lens[i], degree = rest ? -1 : d });
                    at += lens[i];
                }
            }
            return notes;
        }
        static List<Note> Splice(List<Note> head, List<Note> tail, int cut)
        {
            var notes = new List<Note>();
            foreach (var n in head) if (n.at < cut) notes.Add(n);
            foreach (var n in tail) if (n.at >= cut) notes.Add(n);
            return notes;
        }

        static float[] Compose(Tune tune)
        {
            var r = new System.Random(tune.seed);
            int barLen = tune.beats * tune.sub, phraseLen = barLen * 4;
            double subSeconds = 60.0 / tune.bpm / tune.sub;
            int total = (int)(phraseLen * 4 * subSeconds * Rate);
            var buf = new float[total];
            int[] scale = tune.gyemyeon ? Gyemyeonjo : Pyeongjo;
            int Midi(int degree, int baseNote) => baseNote + 12 * (degree / 5) + scale[degree % 5];
            int At(int sub) => (int)(sub * subSeconds * Rate);
            float Secs(int subs) => (float)(subs * subSeconds);

            // 노래꼴: A A' B A'' (넉 마디씩 네 토막)
            var a = Phrase(tune, r, 6, 5);
            var b = Phrase(tune, r, 8, 8);
            var a2 = Splice(a, Phrase(tune, r, 6, 5), barLen * 2);
            var a3 = Splice(a, Phrase(tune, r, 7, 5), barLen * 2);
            var form = new[] { a, a2, b, a3 };
            int leadBase = tune.root + 12;
            float leadGain = tune.lead == Inst.Haegeum ? .38f : tune.lead == Inst.Bell ? .42f : .5f;
            for (int p = 0; p < 4; p++)
            {
                int offset = p * phraseLen;
                foreach (var n in form[p])
                {
                    if (n.degree < 0) continue;
                    Tone(buf, At(offset + n.at), Freq(Midi(n.degree, leadBase)), Secs(n.len), leadGain * (n.at % barLen == 0 ? 1 : .85f), tune.lead, r);
                }
                // 받쳐 주는 악기: 마디 첫 음을 한 옥타브 아래에서 길게, 또는 뜯어서.
                if (tune.counter != Inst.None && p > 0)
                    for (int bar = 0; bar < 4; bar++)
                    {
                        int first = 5;
                        foreach (var n in form[p]) if (n.at >= bar * barLen && n.degree >= 0) { first = n.degree; break; }
                        int low = Mathf.Max(0, first - 5);
                        int start = offset + bar * barLen;
                        if (tune.counter == Inst.Daegeum || tune.counter == Inst.Haegeum)
                            Tone(buf, At(start), Freq(Midi(low, leadBase)), Secs(barLen) * .95f, .2f, tune.counter, r);
                        else
                        {
                            Tone(buf, At(start), Freq(Midi(low, leadBase)), Secs(tune.sub), .24f, tune.counter, r);
                            Tone(buf, At(start + barLen / 2), Freq(Midi(Mathf.Min(low + 3, 9), leadBase)), Secs(tune.sub), .18f, tune.counter, r);
                        }
                    }
                // 낮은 가야금 줄: 마디 첫 박에 으뜸음(또는 다섯째 음).
                for (int bar = 0; bar < 4; bar++)
                {
                    int note = tune.root - 12 + (p == 2 && (bar & 1) == 1 ? 7 : 0);
                    int start = offset + bar * barLen;
                    Tone(buf, At(start), Freq(note), Secs(barLen) * .9f, .34f, Inst.Gayageum, r);
                    if (tune.beats == 4 && tune.bpm > 110) Tone(buf, At(start + barLen / 2), Freq(note + 7), Secs(barLen / 2), .22f, Inst.Gayageum, r);
                }
                // 장구
                for (int bar = 0; bar < 4; bar++)
                    for (int s = 0; s < barLen; s++)
                    {
                        char c = tune.jangdan[s % tune.jangdan.Length];
                        bool fill = p == 3 && bar == 3 && s >= barLen - tune.sub && tune.drums >= .5f;
                        if (fill && c == '.') c = 't';
                        if (c == '.') continue;
                        float g = .55f * tune.drums * (char.IsLower(c) ? .5f : 1);
                        int at = At(offset + bar * barLen + s);
                        char u = char.ToUpper(c);
                        if (u == 'D' || u == 'K') Low(buf, at, g, r);
                        if (u == 'D' || u == 'T') High(buf, at, g * .8f, r);
                    }
            }
            Room(buf);
            float peak = 0;
            for (int i = 0; i < buf.Length; i++) peak = Mathf.Max(peak, Mathf.Abs(buf[i]));
            if (peak > 0) { float k = .85f / peak; for (int i = 0; i < buf.Length; i++) buf[i] *= k; }
            return buf;
        }

        // ------------------------------------------------------------ 소리
        static readonly float[] SinTable = BuildSin();
        static float[] BuildSin() { var t = new float[4096]; for (int i = 0; i < t.Length; i++) t[i] = Mathf.Sin(i * Mathf.PI * 2 / t.Length); return t; }
        static float Sin(double phase) => SinTable[(int)((phase - System.Math.Floor(phase)) * 4096) & 4095];
        static double Freq(int midi) => 440 * System.Math.Pow(2, (midi - 69) / 12.0);

        // 모든 소리는 곡 끝에서 처음으로 이어 쓴다(돌림 재생이 끊기지 않게).
        static void Tone(float[] buf, int start, double freq, float dur, float gain, Inst inst, System.Random r)
        {
            float[] ratios, amps, decays;
            float attack, tail, vibDepth = 0, vibRate = 5, vibDelay = .3f, slide = 0, slideTime = .1f, breath = 0;
            bool sustained = false;
            switch (inst)
            {
                case Inst.Daegeum:
                    ratios = new[] { 1f, 2, 3, 4 }; amps = new[] { 1f, .32f, .16f, .05f }; decays = new[] { .15f, .2f, .3f, .4f };
                    attack = .07f; tail = .18f; sustained = true; vibDepth = .22f; vibRate = 5.2f; vibDelay = .25f; breath = .06f; break;
                case Inst.Haegeum:
                    ratios = new[] { 1f, 2, 3, 4, 5, 6 }; amps = new[] { 1f, .55f, .45f, .32f, .18f, .1f }; decays = new[] { .2f, .25f, .3f, .35f, .4f, .5f };
                    attack = .09f; tail = .12f; sustained = true; vibDepth = .35f; vibRate = 5.8f; vibDelay = .15f; slide = -1.2f; slideTime = .1f; break;
                case Inst.Bell:
                    ratios = new[] { 1f, 2, 2.76f, 4.07f, 5.4f }; amps = new[] { 1f, .4f, .42f, .18f, .1f }; decays = new[] { 1.1f, 1.7f, 2.4f, 3.2f, 4.2f };
                    attack = .003f; tail = 1.6f; break;
                default:
                    ratios = new[] { 1f, 2, 3, 4, 5, 6 }; amps = new[] { 1f, .55f, .34f, .22f, .13f, .07f }; decays = new[] { 2.2f, 3.2f, 4.5f, 6, 8, 10 };
                    attack = .004f; tail = .5f; if (dur > .5f) { vibDepth = .45f; vibRate = 4.5f; vibDelay = .3f; } break;
            }
            int length = (int)((dur + tail) * Rate), n = buf.Length;
            var phases = new double[ratios.Length];
            float noiseLow = 0;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float env = t < attack ? t / attack : 1;
                if (sustained) { if (t > dur) env *= Mathf.Exp(-(t - dur) / tail * 4); }
                else if (inst != Inst.Bell && t > dur) env *= Mathf.Exp(-(t - dur) * 7);
                if (env < .0005f && t > attack) break;
                float st = 0;
                if (slide != 0 && t < slideTime) st += slide * (1 - t / slideTime);
                if (vibDepth > 0 && t > vibDelay) st += vibDepth * Mathf.Min(1, (t - vibDelay) * 3) * Mathf.Sin((t - vibDelay) * vibRate * Mathf.PI * 2);
                double f = freq * (1 + .05776 * st);
                float v = 0;
                for (int k = 0; k < ratios.Length; k++)
                {
                    phases[k] += f * ratios[k] / Rate;
                    float a = amps[k] * (sustained ? 1 : Mathf.Exp(-t * decays[k]));
                    v += Sin(phases[k]) * a;
                }
                if (inst == Inst.Gayageum && t < .02f) v += ((float)r.NextDouble() * 2 - 1) * .35f * (1 - t / .02f);
                if (breath > 0) { noiseLow += (((float)r.NextDouble() * 2 - 1) - noiseLow) * .08f; v += noiseLow * breath * (.25f + 1.5f * Mathf.Exp(-t * 8)); }
                buf[(start + i) % n] += v * env * gain * .35f;
            }
        }
        // 장구 북편(쿵): 낮게 떨어지는 울림.
        static void Low(float[] buf, int start, float gain, System.Random r)
        {
            int length = (int)(.35f * Rate), n = buf.Length; double phase = 0;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                double f = 70 + 80 * System.Math.Exp(-t * 28);
                phase += f / Rate;
                float v = Sin(phase) * Mathf.Exp(-t * 9) + ((float)r.NextDouble() * 2 - 1) * .15f * Mathf.Exp(-t * 60);
                buf[(start + i) % n] += v * gain;
            }
        }
        // 장구 채편(덕): 짧고 마른 소리.
        static void High(float[] buf, int start, float gain, System.Random r)
        {
            int length = (int)(.12f * Rate), n = buf.Length; double phase = 0; float lo = 0, lo2 = 0;
            for (int i = 0; i < length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)r.NextDouble() * 2 - 1;
                lo += (white - lo) * .5f; lo2 += (lo - lo2) * .08f;
                phase += 520.0 / Rate;
                float v = (lo - lo2) * 1.4f * Mathf.Exp(-t * 45) + Sin(phase) * .35f * Mathf.Exp(-t * 32);
                buf[(start + i) % n] += v * gain;
            }
        }
        // 작은 방 울림: 몇 갈래 메아리를 곡 처음과 끝이 이어지게 더한다.
        static void Room(float[] buf)
        {
            int n = buf.Length;
            int[] taps = { 37, 53, 79, 113, 167, 241, 331 };
            float[] gains = { .3f, .26f, .22f, .18f, .14f, .1f, .07f };
            var wet = new float[n];
            for (int k = 0; k < taps.Length; k++)
            {
                int d = taps[k] * Rate / 1000; float g = gains[k];
                for (int i = 0; i < n; i++) wet[i] += buf[(i - d + n) % n] * g;
            }
            float lo = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < n; i++) { lo += (wet[i] - lo) * .25f; if (pass == 1) buf[i] += lo * .45f; }
        }
    }
}
