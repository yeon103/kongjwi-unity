using System.Collections.Generic;
using UnityEngine;

namespace Kongjwi
{
    // Moment-to-moment feedback: landing dust, camera kick and body squash, the jar trembling before it spills,
    // and a short slow-motion with a red edge when Kongjwi is about to topple. Every strength is an Inspector value.
    public sealed class GameFeel : MonoBehaviour
    {
        public GameSession session;
        public FollowCamera followCamera;

        [Header("착지 / Landing")]
        public bool landingFeedback = true;
        [Tooltip("이 속도(m/s) 이하로 닿은 발은 아주 약하게만 반응합니다.")]
        [Min(0)] public float minImpact = .5f;
        [Tooltip("이 속도(m/s) 이상으로 닿으면 최대 세기로 반응합니다.")]
        [Min(.1f)] public float fullImpact = 3f;
        [Range(0, 1)] public float strideWeight = .5f;
        [Min(0)] public int dustCount = 7;
        [Min(0)] public float dustSpeed = 1.1f;
        [Min(.05f)] public float dustLifetime = .45f;
        [Min(.01f)] public float dustSize = .16f;
        public Color dustColor = new Color(.80f, .68f, .52f, .85f);
        [Tooltip("최대 세기 착지 때 카메라가 흔들리는 거리(월드 단위).")]
        [Min(0)] public float landingShake = .04f;
        [Min(.01f)] public float shakeSeconds = .14f;
        [Tooltip("착지 때 상체가 눌리는 비율. 0.07이면 7% 납작해졌다 돌아옵니다.")]
        [Range(0, .3f)] public float squashAmount = .07f;
        [Min(.1f)] public float squashRecover = 12;

        [Header("물동이 경고 / Jar warning")]
        public bool jarWarning = true;
        [Tooltip("물이 넘치기 이 각도(도) 전부터 동이가 떨리고 물방울이 튑니다.")]
        [Min(0)] public float warnMargin = 7;
        [Min(0)] public float trembleAmount = .02f;
        [Min(0)] public float trembleSpeed = 55;
        [Min(0)] public float dropletsPerSecond = 16;
        public Color dropletColor = new Color(.45f, .78f, .95f, .95f);
        [Min(.01f)] public float dropletSize = .07f;
        [Tooltip("넘치기 직전 '찰랑' 소리 크기 (물 넘침 소리를 작게 미리 틉니다).")]
        [Range(0, 1)] public float warnSloshIntensity = .25f;

        [Header("아슬아슬 / Near fall")]
        public bool nearFallFeedback = true;
        [Tooltip("몸이 이 각도(도)를 넘으면 아슬아슬 연출이 시작되고, 넘어짐 각도에 가까울수록 세집니다.")]
        [Range(10, 90)] public float dangerStartAngle = 48;
        [Tooltip("가장 위험할 때의 시간 배율. 1이면 슬로모션을 쓰지 않습니다.")]
        [Range(.2f, 1)] public float slowTimeScale = .55f;
        [Tooltip("슬로모션이 한 번에 이어질 수 있는 최대 시간(실제 초).")]
        [Min(0)] public float slowMaxSeconds = .7f;
        [Min(0)] public float slowCooldown = 1.5f;
        public Color vignetteColor = new Color(.85f, .18f, .12f, .5f);
        [Tooltip("위험했다가 이 각도(도) 안으로 돌아오면 '휴~'를 띄웁니다.")]
        [Range(0, 45)] public float recoverAngle = 15;
        [Tooltip("이만큼 위험했어야 '휴~'가 뜹니다 (0~1, 1이 넘어지기 직전).")]
        [Range(0, 1)] public float recoverMinDanger = .45f;

        struct Bit { public Transform transform; public SpriteRenderer view; public Vector2 velocity; public float age, life, size, gravity; public bool alive; }
        readonly List<Bit> bits = new List<Bit>();
        Sprite dot;
        Texture2D vignette;
        BalanceCharacter watched;
        float shakeLeft, shakeAmp, squash, dropletDebt, slowFor, slowBlockedUntil, peakDanger, vignetteAlpha, baseFixedDelta;
        bool slowing;

        void Awake()
        {
            baseFixedDelta = Time.fixedDeltaTime;
            if (!session) session = GetComponent<GameSession>();
            if (!followCamera && session) followCamera = session.followCamera;
        }

        void OnDestroy()
        {
            Watch(null);
            if (slowing) { Time.timeScale = 1; Time.fixedDeltaTime = baseFixedDelta; }
        }

        void Watch(BalanceCharacter character)
        {
            if (watched) watched.FootLanded -= OnLanded;
            watched = character;
            if (watched) watched.FootLanded += OnLanded;
            peakDanger = squash = 0;
        }

        void OnLanded(FootMotor foot, float impact)
        {
            if (!landingFeedback || !watched) return;
            float hit = Mathf.InverseLerp(minImpact, fullImpact, impact);
            float stride = Mathf.InverseLerp(watched.settings.minStride, watched.settings.maxStride, watched.LastStride);
            float k = Mathf.Clamp01(Mathf.Lerp(hit, stride, strideWeight));
            if (k <= .02f) return;
            shakeAmp = Mathf.Max(shakeAmp * (shakeLeft / shakeSeconds), landingShake * k);
            shakeLeft = shakeSeconds;
            squash = Mathf.Max(squash, squashAmount * k);
            int count = Mathf.RoundToInt(dustCount * (.35f + .65f * k));
            Vector2 at = foot.body.position + Vector2.down * foot.footRadius * .8f;
            for (int i = 0; i < count; i++)
            {
                float side = i % 2 == 0 ? -1 : 1;
                var velocity = new Vector2(side * Random.Range(.35f, 1f), Random.Range(.15f, .6f)) * dustSpeed * (.5f + .5f * k);
                Spawn(at + new Vector2(side * Random.Range(0, .08f), 0), velocity, dustColor, dustSize * Random.Range(.7f, 1.3f), dustLifetime * Random.Range(.7f, 1.2f), -.6f);
            }
        }

        void LateUpdate()
        {
            if (!session) return;
            var character = session.Character;
            if (character != watched) Watch(character);
            var state = session.State;
            bool playing = state == SessionState.Playing && character && character.Active;
            float unscaled = Time.unscaledDeltaTime;

            float danger = 0, warn = 0;
            if (playing)
            {
                float angle = Mathf.Abs(Mathf.DeltaAngle(0, character.body.rotation));
                danger = Mathf.InverseLerp(dangerStartAngle, character.settings.fallTiltAngle, angle);
                peakDanger = Mathf.Max(peakDanger, danger);
                if (nearFallFeedback && peakDanger >= recoverMinDanger && angle <= recoverAngle)
                {
                    session.Notify(session.messages.phew);
                    session.sound.PlayPitched(GameSound.Click, .7f, 1.35f);
                    peakDanger = 0;
                }
                float tilt = Mathf.Abs(character.water.SurfaceTilt);
                float spillAngle = character.settings.spillAngle;
                warn = jarWarning && character.water.Remaining > 0 ? Mathf.InverseLerp(spillAngle - warnMargin, spillAngle, tilt) : 0;
            }
            else peakDanger = 0;

            UpdateSlowMotion(playing, state, danger, unscaled);
            vignetteAlpha = Mathf.MoveTowards(vignetteAlpha, nearFallFeedback ? danger : 0, unscaled * 4);

            // Jar: tremble, droplets and an early slosh sound just before the water goes over the rim.
            Vector3 tremble = Vector3.zero;
            if (warn > 0 && character)
            {
                float t = Time.unscaledTime * trembleSpeed;
                tremble = new Vector3(Mathf.Sin(t) * .6f, Mathf.Sin(t * 1.37f + 1), 0) * trembleAmount * warn;
                if (!character.water.Spilling) session.sound.Spill(warn * warnSloshIntensity);
                dropletDebt += dropletsPerSecond * warn * Time.deltaTime;
                Vector2 rim = JarRim(character);
                float lean = Mathf.Sign(character.water.SurfaceTilt);
                while (dropletDebt >= 1)
                {
                    dropletDebt -= 1;
                    var velocity = new Vector2(-lean * Random.Range(.4f, 1.2f), Random.Range(.6f, 1.6f));
                    Spawn(rim + new Vector2(Random.Range(-.12f, .12f), 0), velocity, dropletColor, dropletSize * Random.Range(.7f, 1.2f), Random.Range(.45f, .7f), 6);
                }
            }
            else dropletDebt = 0;

            // Body squash on landing, applied to the torso artwork from its waist pivot.
            squash = Mathf.MoveTowards(squash, 0, squash * squashRecover * Time.deltaTime + .0005f);
            var art = character ? character.GetComponent<UserCharacterArt>() : null;
            if (art)
            {
                art.feelOffset = tremble;
                art.feelScale = new Vector3(1 + squash * .6f, 1 - squash, 1);
            }

            // Camera kick.
            if (followCamera)
            {
                shakeLeft = Mathf.Max(0, shakeLeft - unscaled);
                float amp = shakeLeft > 0 ? shakeAmp * (shakeLeft / shakeSeconds) : 0;
                followCamera.shakeOffset = amp > 0 ? Random.insideUnitCircle * amp : Vector2.zero;
            }
            UpdateBits(Time.deltaTime);
        }

        void UpdateSlowMotion(bool playing, SessionState state, float danger, float unscaled)
        {
            // 콩쥐 도움말이 화면을 멈춘 동안에는 시간을 건드리지 않는다.
            if (Tutor.Frozen) return;
            if (!playing)
            {
                if (slowing)
                {
                    // Leave timeScale as the session wants it: frozen while paused, normal everywhere else.
                    Time.timeScale = state == SessionState.Paused ? 0 : 1;
                    Time.fixedDeltaTime = baseFixedDelta;
                    slowing = false;
                }
                slowFor = 0;
                return;
            }
            float target = 1;
            if (nearFallFeedback && slowTimeScale < 1 && danger > 0 && Time.unscaledTime >= slowBlockedUntil)
            {
                slowFor += unscaled;
                if (slowFor <= slowMaxSeconds) target = Mathf.Lerp(1, slowTimeScale, danger);
                else { slowBlockedUntil = Time.unscaledTime + slowCooldown; slowFor = 0; }
            }
            else if (danger <= 0 && slowFor > 0) { slowBlockedUntil = Time.unscaledTime + slowCooldown; slowFor = 0; }
            if (target < 1 || slowing)
            {
                Time.timeScale = target;
                // Keep physics steps evenly spaced in real time while slowed.
                Time.fixedDeltaTime = baseFixedDelta * target;
                slowing = target < 1;
            }
        }

        static Vector2 JarRim(BalanceCharacter character)
        {
            var torso = character.visual ? character.visual.artworkTorso : null;
            if (torso && torso.enabled && torso.sprite)
            {
                var bounds = torso.bounds;
                return new Vector2(bounds.center.x, bounds.max.y - bounds.size.y * .06f);
            }
            return (Vector2)character.transform.position + Vector2.up * .9f;
        }

        void Spawn(Vector2 at, Vector2 velocity, Color color, float size, float life, float gravity)
        {
            if (!dot) dot = MakeDot();
            int index = bits.FindIndex(b => !b.alive);
            Bit bit;
            if (index < 0)
            {
                if (bits.Count >= 96) return;
                var go = new GameObject("Feel bit") { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(transform, false);
                var view = go.AddComponent<SpriteRenderer>();
                view.sprite = dot; view.sortingOrder = 14;
                bit = new Bit { transform = go.transform, view = view };
                bits.Add(bit); index = bits.Count - 1;
            }
            else bit = bits[index];
            bit.transform.gameObject.SetActive(true);
            bit.transform.position = new Vector3(at.x, at.y, -.3f);
            bit.view.color = color;
            bit.velocity = velocity; bit.age = 0; bit.life = life; bit.size = size; bit.gravity = gravity; bit.alive = true;
            bits[index] = bit;
        }

        void UpdateBits(float dt)
        {
            for (int i = 0; i < bits.Count; i++)
            {
                var bit = bits[i];
                if (!bit.alive) continue;
                bit.age += dt;
                if (bit.age >= bit.life) { bit.alive = false; bit.transform.gameObject.SetActive(false); bits[i] = bit; continue; }
                bit.velocity += Vector2.down * bit.gravity * dt;
                bit.velocity *= 1 - Mathf.Clamp01(2.5f * dt);
                bit.transform.position += (Vector3)(bit.velocity * dt);
                float t = bit.age / bit.life;
                bit.transform.localScale = Vector3.one * bit.size * (1 + t * .6f) / dot.bounds.size.x;
                var c = bit.view.color; c.a = (1 - t) * (1 - t) * 0.95f; bit.view.color = c;
                bits[i] = bit;
            }
        }

        void OnGUI()
        {
            if (vignetteAlpha <= .01f || Event.current.type != EventType.Repaint) return;
            if (!vignette) vignette = MakeVignette();
            var old = GUI.color;
            GUI.color = new Color(vignetteColor.r, vignetteColor.g, vignetteColor.b, vignetteColor.a * vignetteAlpha);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignette, ScaleMode.StretchToFill);
            GUI.color = old;
        }

        static Sprite MakeDot()
        {
            const int N = 32;
            var texture = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01((1 - d) * 3)));
                }
            texture.Apply();
            return Sprite.Create(texture, new Rect(0, 0, N, N), new Vector2(.5f, .5f), N);
        }

        static Texture2D MakeVignette()
        {
            const int N = 64;
            var texture = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = Mathf.Abs(x + .5f - N / 2f) / (N / 2f), dy = Mathf.Abs(y + .5f - N / 2f) / (N / 2f);
                    float edge = Mathf.Max(dx, dy * .9f);
                    texture.SetPixel(x, y, new Color(1, 1, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.55f, 1f, edge))));
                }
            texture.Apply();
            return texture;
        }
    }
}
