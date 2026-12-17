using UnityEngine;

namespace Kongjwi
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class BalanceCharacter : MonoBehaviour
    {
        public BalanceSettings settings;
        public Rigidbody2D body;
        public FootMotor leftFoot, rightFoot;
        public CoopInput input;
        public GameSession session;
        public WaterVessel water;
        public CharacterVisual visual;
        public float LastStride { get; private set; }
        // A foot touched down; the float is how fast it hit (m/s). GameFeel turns this into dust and a camera kick.
        public event System.Action<FootMotor, float> FootLanded;
        public void OnFootLanded(FootMotor foot, float impact)
        {
            float size = Mathf.InverseLerp(settings.minStride, settings.maxStride, LastStride);
            session.sound.PlayStep(foot == leftFoot ? 0 : 1, .5f, size);
            StepSway(size);
            water.OnLanded(impact);
            FootLanded?.Invoke(foot, impact);
        }
        public Vector2 Hip => body.position + (Vector2)(Quaternion.Euler(0, 0, body.rotation) * new Vector3(0, settings.hipOffset, 0));
        public Vector2 CenterOfMass => body.worldCenterOfMass;
        public float SupportLeft { get; private set; }
        public float SupportRight { get; private set; }
        public int SupportCount { get; private set; }
        public bool Walking => leftFoot.Swinging || rightFoot.Swinging;
        public bool WaitingForWeightTransfer => PendingFoot >= 0 && !Walking && !CanStartStep(PendingFoot);
        // Steps pressed but not taken yet, oldest first. Each one expires after BalanceSettings.stepBufferSeconds.
        struct BufferedStep { public int side; public float pressedAt; }
        readonly System.Collections.Generic.List<BufferedStep> buffer = new System.Collections.Generic.List<BufferedStep>();
        public int PendingFoot => buffer.Count > 0 ? buffer[0].side : -1;
        public int PendingCount => buffer.Count;
        public int PendingCountFor(int side) { int count = 0; foreach (var step in buffer) if (step.side == side) count++; return count; }
        // How long the next buffered step has been stuck with no step under way (the only waiting that can expire it).
        float frontBlocked;
        // Recent presses and what became of them, newest last. Shown by GameHud when its input debug is on.
        public readonly System.Collections.Generic.List<string> InputLog = new System.Collections.Generic.List<string>();
        void LogInput(int side, string what)
        {
            InputLog.Add($"{Time.time:0.00}s  {(side == 0 ? "왼발" : side == 1 ? "오른발" : "-")}  {what}");
            if (InputLog.Count > 10) InputLog.RemoveAt(0);
#if UNITY_EDITOR
            if (settings.logStepInput) Debug.Log("[Kongjwi step] " + InputLog[InputLog.Count - 1]);
#endif
        }
        string BlockReason(int side)
        {
            var stance = side == 0 ? rightFoot : leftFoot;
            if (Walking) return "다른 발이 아직 움직이는 중";
            if (!stance.Grounded) return "받치는 발이 땅에 안 붙음";
            return "받치는 발이 착지 중";
        }
        public int LastFoot { get; private set; } = -1;
        // Press time of the last step actually taken; strides come from the rhythm between taken presses.
        float lastTakenPress = -1, groundContact, lyingDown, steerHeld, steerSide;
        public float SteerStrength { get; private set; }
        // 헛디뎌 구멍에 걸린 발(땅에도 없고 움직이지도 않는 발)이 있으면 그 발이 다음 차례다. 화면 예고도 그 발을 가리켜서 빼내는 키를 알려 준다.
        public int NextFoot => !leftFoot.Grounded && !leftFoot.Swinging ? 0 : !rightFoot.Grounded && !rightFoot.Swinging ? 1 : LastFoot < 0 ? 0 : 1 - LastFoot;
        // The foot that stays down while `side` is lifted, and how far the weight is from being over it.
        // Negative: the body is still behind that foot, so lifting the other one tips it backwards.
        public float WeightOffsetFor(int side)
        {
            var stance = side == 0 ? rightFoot : leftFoot;
            return CenterOfMass.x - stance.body.position.x;
        }
        public bool WeightReadyFor(int side) { float offset = WeightOffsetFor(side); return offset >= -settings.weightReadyBehind && offset <= settings.weightReadyAhead; }
        float LastAcceptedPress => buffer.Count > 0 ? buffer[buffer.Count - 1].pressedAt : lastTakenPress;
        public float StrideIfPressedNow => LastAcceptedPress < 0 ? FirstStride : StrideFor(Time.time - LastAcceptedPress, buffer.Count > 0 || Walking);
        // A press made while another step is still under way never asks for less than the queued-step interval.
        float StrideFor(float interval, bool waited) => settings.strideFromHold ? settings.holdMinStride : settings.strideFromLean ? LeanStride() : settings.StrideAfter(waited ? Mathf.Max(interval, settings.queuedStepInterval) : interval);
        float FirstStride => settings.strideFromHold ? settings.holdMinStride : settings.strideFromLean ? LeanStride() : settings.firstStride;
        // Forward lean (screen right) lengthens the next step, leaning back shortens it: the upper body sets the pace.
        public float LeanStride()
        {
            float lean = -Mathf.DeltaAngle(0, body.rotation) / Mathf.Max(1, settings.leanStrideAngle);
            return lean >= 0 ? Mathf.Lerp(settings.uprightStride, settings.maxStride, lean) : Mathf.Lerp(settings.uprightStride, settings.minStride, -lean);
        }
        float StrideForBuffered(int index)
        {
            float previous = index > 0 ? buffer[index - 1].pressedAt : lastTakenPress;
            return previous < 0 ? FirstStride : StrideFor(buffer[index].pressedAt - previous, true);
        }
        // Where NextFoot would come down if it were pressed now. False when there is no ground there.
        public bool PreviewLanding(out Vector2 point, out int side)
        {
            // 꾹 누르는 중이면 지금 늘어나고 있는 발의 착지점을 보여 준다.
            if (Holding) { side = holdSide; var held = side == 0 ? leftFoot : rightFoot; point = held.Target; return held.TargetHasGround; }
            side = buffer.Count > 0 ? buffer[0].side : NextFoot;
            return LandingFor(side, buffer.Count > 0 ? StrideForBuffered(0) : StrideIfPressedNow, out point);
        }
        public bool LandingFor(int side, float stride, out Vector2 point)
        {
            var foot = side == 0 ? leftFoot : rightFoot;
            var other = side == 0 ? rightFoot : leftFoot;
            float x = Mathf.Clamp(other.body.position.x + stride, Hip.x - settings.maxFootReach, Hip.x + settings.maxFootReach);
            float y = Hip.y - settings.legLength;
            if (foot.TestGround(new Vector2(x, y), out point)) return true;
            // 쉬운 보정: 구멍 가장자리를 살짝 벗어난 걸음은 가까운 땅(앞쪽 먼저)으로 옮겨 디딘다.
            for (float d = .05f; d <= settings.landingSnapDistance + .001f; d += .05f)
            {
                float ahead = Mathf.Min(x + d, Hip.x + settings.maxFootReach);
                if (foot.TestGround(new Vector2(ahead, y), out point)) return true;
                if (foot.TestGround(new Vector2(x - d, y), out point)) return true;
            }
            foot.TestGround(new Vector2(x, y), out point);
            return false;
        }
        GameObject footContainer;
        bool inertiaInitialized;
        public bool Active { get; private set; }
        public void Configure(GameSession owner, CoopInput controls)
        {
            session = owner; input = controls; body.mass = settings.bodyMass;
            // Physics bodies must be siblings: a planted foot must not inherit torso translation/rotation.
            footContainer = new GameObject("Kongjwi Feet (Runtime Physics)");
            leftFoot.owner = rightFoot.owner = this;
            leftFoot.transform.SetParent(footContainer.transform, true);
            rightFoot.transform.SetParent(footContainer.transform, true);
            input.StepPressed += RequestStep;
            water.ResetWater();
            var start = settings.startFootOffset;
            leftFoot.ResetFoot((Vector2)transform.position + new Vector2(-start.x, start.y));
            rightFoot.ResetFoot((Vector2)transform.position + new Vector2(start.x, start.y));
            LastStride = settings.firstStride;
            Active = false; body.simulated = false;
        }
        void OnDestroy() { if (input) input.StepPressed -= RequestStep; if (footContainer) Destroy(footContainer); }
        public void SetActive(bool active)
        {
            Active = active; body.simulated = active;
            leftFoot.SetSimulation(active); rightFoot.SetSimulation(active);
            if (active && !inertiaInitialized)
            {
                body.inertia = Mathf.Max(.08f, body.inertia) * settings.bodyInertiaScale;
                inertiaInitialized = true;
            }
        }
        public bool RequestStepForTest(int side, float interval)
        {
            if (!Active || Walking || !CanStartStep(side)) return false;
            ExecuteStep(side, settings.Stride(interval), interval); return true;
        }
        public void RequestStep(int side)
        {
            if (!Active || session.State != SessionState.Playing) return;
            float now = Time.time;
            // A bounce on the same key (the foot already moving, or the last one waiting) is one press, not two.
            int latest = buffer.Count > 0 ? buffer[buffer.Count - 1].side : Walking ? LastFoot : -1;
            if (side == latest && now - LastAcceptedPress <= settings.franticTapWindow) { LogInput(side, "무시: 같은 키를 너무 빨리 다시 누름"); return; }
            if (buffer.Count == 0 && StepSlotFree(side))
            {
                float interval = lastTakenPress < 0 ? -1 : now - lastTakenPress;
                float stride = interval < 0 ? FirstStride : StrideFor(interval, Walking);
                lastTakenPress = now;
                ExecuteStep(side, stride, interval);
                LogInput(side, "바로 실행");
                return;
            }
            // Keep the newest intent: when the buffer is full the oldest press gives way.
            if (buffer.Count >= Mathf.Max(1, settings.stepBufferSize)) { LogInput(buffer[0].side, "삭제: 예약이 꽉 차서 가장 오래된 입력"); RemoveFront(); }
            if (buffer.Count == 0) frontBlocked = 0;
            buffer.Add(new BufferedStep { side = side, pressedAt = now });
            LogInput(side, $"예약 {buffer.Count}번째 ({BlockReason(buffer[0].side)})");
            // Answer the press right away: the foot still in the air drops straight onto its spot.
            if (settings.hurrySwingOnPress && ((leftFoot.Hurry() ? 1 : 0) | (rightFoot.Hurry() ? 1 : 0)) != 0) LogInput(side, "앞 발 빨리 내림");
        }
        void RemoveFront() { buffer.RemoveAt(0); frontBlocked = 0; }
        // Only time the next step spends stuck while nothing is moving counts towards expiry: waiting behind
        // other buffered steps or behind a swing that is still landing never throws a press away.
        void DropExpired(float dt)
        {
            if (buffer.Count == 0) { frontBlocked = 0; return; }
            if (Walking || StepSlotFree(buffer[0].side)) return;
            // 받치는 발이 착지 중일 뿐이면 기다린다(버리지 않음). 받치는 발이 아예 땅에 없을 때만(구멍에 걸림 등) 시간을 센다.
            var stance = buffer[0].side == 0 ? rightFoot : leftFoot;
            if (stance.Grounded) { frontBlocked = 0; return; }
            frontBlocked += dt;
            if (settings.stepBufferSeconds > 0 && frontBlocked > settings.stepBufferSeconds)
            {
                LogInput(buffer[0].side, "만료: " + BlockReason(buffer[0].side));
                RemoveFront();
            }
        }
        // With early handoff, the next foot may leave while the moving one is a hair above its landing spot.
        bool StepSlotFree(int side)
        {
            if (!Walking) return CanStartStep(side);
            var moving = side == 0 ? rightFoot : leftFoot;
            var self = side == 0 ? leftFoot : rightFoot;
            // While mashing, the next foot may leave a little earlier so the steps keep up with the presses.
            float handoff = Scrambling || IsScramble((buffer.Count > 0 ? buffer[0].pressedAt : Time.time) - lastTakenPress) ? Mathf.Max(settings.earlyHandoffHeight, settings.scrambleHandoffHeight) : settings.earlyHandoffHeight;
            return handoff > 0 && !self.Swinging && self.Grounded && moving.NearLanding(handoff);
        }
        // True while the lower-body player is mashing: steps become short, low and quick so every press shows.
        public bool Scrambling { get; private set; }
        bool IsScramble(float interval) => settings.scrambleInterval > 0 && interval >= 0 && interval < settings.scrambleInterval;
        void ExecuteStep(int side, float stride, float interval = -1)
        {
            var foot = side == 0 ? leftFoot : rightFoot;
            bool ground = LandingFor(side, stride, out var target);
            float t = Mathf.InverseLerp(settings.minStride, settings.maxStride, stride);
            Scrambling = IsScramble(interval);
            float duration = Scrambling ? Mathf.Lerp(settings.scrambleStepDuration, settings.minStepDuration, t) : Mathf.Lerp(settings.minStepDuration, settings.maxStepDuration, t);
            float lift = Scrambling ? settings.scrambleFootLift : Mathf.Lerp(settings.minFootLift, settings.maxFootLift, t);
            foot.Swing(target, duration, lift, ground);
            LastStride = stride; LastFoot = side;
            if (settings.strideFromHold && input) { holdSide = side; UpdateHold(); }
            // No artificial rotation impulse: shifting foot support produces the wobble.
            session.sound.PlayStep(side, .45f + t * .25f, t);
        }
        void FixedUpdate()
        {
            if (!Active || session.State != SessionState.Playing) return;
            float dt = Time.fixedDeltaTime;
            leftFoot.Tick(dt); rightFoot.Tick(dt);
            if (Holding) UpdateHold();
            DropExpired(dt);
            if (buffer.Count > 0 && StepSlotFree(buffer[0].side))
            {
                var next = buffer[0];
                float stride = StrideForBuffered(0);
                float interval = lastTakenPress < 0 ? -1 : next.pressedAt - lastTakenPress;
                RemoveFront();
                lastTakenPress = next.pressedAt;
                ExecuteStep(next.side, stride, interval);
                LogInput(next.side, $"예약 실행 (누른 뒤 {Time.time - next.pressedAt:0.00}초)");
            }
            float steering = input.ConsumeUpper();
            // 한 몸처럼: 상체 키를 누르는 순간 다리 힘이 뚝 빠지지 않고 부드럽게 넘겨준다.
            float yieldTarget = steering != 0 ? settings.stanceYieldWhileSteering : 1;
            stanceYield = settings.stanceYieldBlendSeconds <= 0 ? yieldTarget : Mathf.MoveTowards(stanceYield, yieldTarget, dt / settings.stanceYieldBlendSeconds);
            bool leftSupport = CanSupport(leftFoot), rightSupport = CanSupport(rightFoot);
            int supports = (leftSupport ? 1 : 0) + (rightSupport ? 1 : 0);
#if UNITY_EDITOR
            if (ProgressStore.ValidationMode && SupportCount > 0 && supports == 0) Debug.Log($"SUPPORT_LOST pos={body.position} angle={body.rotation:0.0} L={leftFoot.body.position} g={leftFoot.Grounded} swing={leftFoot.Swinging} block={leftFoot.Blocked} R={rightFoot.body.position} g={rightFoot.Grounded} swing={rightFoot.Swinging} block={rightFoot.Blocked}");
#endif
            SupportCount = supports;
            SupportLeft = leftSupport ? leftFoot.body.position.x : rightFoot.body.position.x;
            SupportRight = rightSupport ? rightFoot.body.position.x : leftFoot.body.position.x;
            if (SupportLeft > SupportRight) { float swap = SupportLeft; SupportLeft = SupportRight; SupportRight = swap; }
            if (supports > 0)
            {
                if (leftSupport) SupportLeg(leftFoot, supports, ref stanceTargetLeft, !supportedLeft, dt);
                if (rightSupport) SupportLeg(rightFoot, supports, ref stanceTargetRight, !supportedRight, dt);
                // Translation comes from contact reactions and leg muscles, never a lean-based propulsion force.
                BodyFollowAssist(leftSupport, rightSupport);
            }
            supportedLeft = leftSupport; supportedRight = rightSupport;
            // Manual counter-torque takes priority; assistance only catches small grounded wobbles.
            // A tap is a nudge and a hold is a shove: the same key gives fine trim and an emergency save.
            steerHeld = steering != 0 && Mathf.Sign(steering) == steerSide ? steerHeld + dt : 0;
            steerSide = steering != 0 ? Mathf.Sign(steering) : 0;
            float grip = settings.steerRampSeconds <= 0 ? 1 : Mathf.Lerp(settings.steerTapStrength, 1, steerHeld / settings.steerRampSeconds);
            SteerStrength = steering != 0 ? grip : 0;
            float tilt = Mathf.DeltaAngle(0, body.rotation);
            float maxControl = grip * settings.inertialSteeringTorque * (supports > 0 ? 1 : settings.airSteerRatio);
            float control = -steering * maxControl;
            // 쉬운 보정: 상체 키를 꾹 눌러도 steerLeanLimit 각도까지만 숙이고 거기서 멈춘다(무한히 돌아 뒤집히지 않게).
            if (settings.steerLeanLimit > 0 && steering != 0)
            {
                float targetTilt = -Mathf.Sign(steering) * settings.steerLeanLimit;
                control = Mathf.Clamp((targetTilt - tilt) * settings.steerLeanSpring - body.angularVelocity * settings.steerLeanDamping, -maxControl, maxControl);
            }
            // Pushing back against a fall gets stronger the closer the fall is: the upper body can save a bad step.
            Rescuing = control * tilt < 0 && Mathf.Abs(tilt) > settings.rescueStartAngle;
            if (Rescuing) control *= Mathf.Lerp(1, settings.rescueBoost, Mathf.InverseLerp(settings.rescueStartAngle, settings.fallTiltAngle, Mathf.Abs(tilt)));
            // 한 몸처럼: 상체 힘이 한 프레임에 확 들어가지 않고 짧게 이어서 들어간다.
            steerTorque = settings.steerSmoothing <= 0 ? control : Mathf.Lerp(steerTorque, control, 1 - Mathf.Exp(-dt / settings.steerSmoothing));
            body.AddTorque(steerTorque + GentleAssistTorque(steering) - body.angularVelocity * Mathf.Deg2Rad * settings.releaseAngularDrag + SpinBrake());
            if (session.CurrentStage.wind > 0) body.AddForce(Vector2.right * session.WindNow);
            if (body.position.y < settings.fallY) session.Fall(session.messages.fellInHole);
            // A body propped up at a steep angle never touches the ground, so it must not hang there forever.
            lyingDown = Mathf.Abs(Mathf.DeltaAngle(0, body.rotation)) > settings.fallTiltAngle ? lyingDown + dt : 0;
            if (lyingDown >= settings.fallTiltSeconds + (Rescuing ? settings.rescueGraceSeconds : 0)) session.Fall(session.messages.fellOver);
            water.Tick(dt);
        }
        // 발이 땅에 닿을 때마다 상체가 살짝 흔들린다. 이미 기운 쪽으로 더 밀리기 쉬워서 1P가 A/D로 잡아줘야 한다.
        void StepSway(float strideSize)
        {
            if (settings.stepSwayImpulse <= 0 || session.State != SessionState.Playing) return;
            float tilt = Mathf.DeltaAngle(0, body.rotation);
            float lean = Mathf.Clamp(tilt / Mathf.Max(1, settings.stepSwayFollowAngle), -1, 1);
            float dir = Random.value * 2 - 1 + lean * settings.stepSwayFollowTilt;
            float size = settings.stepSwayImpulse * Mathf.Lerp(.6f, 1.2f, strideSize);
            body.AddTorque(Mathf.Clamp(dir, -1, 1) * size, ForceMode2D.Impulse);
        }
        // 꾹 누르는 동안 보폭이 holdMinStride에서 holdMaxStride까지 늘어난다.
        int holdSide = -1;
        public bool Holding => holdSide >= 0;
        public float HoldStride(float held) => Mathf.Lerp(settings.holdMinStride, settings.holdMaxStride, settings.holdFullSeconds <= 0 ? 1 : held / settings.holdFullSeconds);
        void UpdateHold()
        {
            var foot = holdSide == 0 ? leftFoot : rightFoot;
            if (!foot.Extending) { holdSide = -1; return; }
            float held = input.HeldSeconds(holdSide);
            bool still = input.StepHeld(holdSide) && held < settings.holdFullSeconds;
            float stride = HoldStride(held);
            bool ground = LandingFor(holdSide, stride, out var target);
            // 구멍 가장자리 보정으로 목표가 앞으로 밀렸으면 실제로 가는 거리만큼 발을 높이 든다(구멍 턱에 걸리지 않게).
            var other = holdSide == 0 ? rightFoot : leftFoot;
            float t = Mathf.InverseLerp(settings.minStride, settings.maxStride, Mathf.Max(stride, target.x - other.body.position.x));
            float lift = Scrambling ? settings.scrambleFootLift : Mathf.Lerp(settings.minFootLift, settings.maxFootLift, t);
            float duration = Scrambling ? Mathf.Lerp(settings.scrambleStepDuration, settings.minStepDuration, t) : Mathf.Lerp(settings.minStepDuration, settings.maxStepDuration, t);
            foot.Extend(target, ground, still, lift, duration);
            LastStride = stride;
            if (!still) holdSide = -1;
        }
        // 모드/아이템이 더하는 상체 보정: 혼자 하기(AssistBonus), 떡 먹은 동안(SteadyBonus).
        [System.NonSerialized] public float AssistBonus, SteadyBonus, SteadyUntil;
        public bool Steady => Time.time < SteadyUntil;
        float Assist => settings.balanceAssist + AssistBonus + (Steady ? SteadyBonus : 0);
        // The upper body is pushing against a fall right now.
        public bool Rescuing { get; private set; }
        float stanceYield = 1;
        float GentleAssistTorque(float steering)
        {
            if (SupportCount == 0 || Assist <= 0) return 0;
            float angle = Mathf.DeltaAngle(0, body.rotation);
            float tiltWeight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(settings.assistFullAngle, settings.assistFadeAngle, Mathf.Abs(angle)));
            float outside = Mathf.Max(SupportLeft - CenterOfMass.x, CenterOfMass.x - SupportRight, 0);
            float contactWeight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(settings.assistOutsideStart, settings.assistOutsideEnd, outside));
            float inputWeight = 1 - Mathf.Clamp01(Mathf.Abs(steering));
            float midpoint = (SupportLeft + SupportRight) * .5f;
            float desiredAngle = Mathf.Clamp((CenterOfMass.x - midpoint) * settings.assistLeanFromOffset + body.linearVelocity.x * settings.assistLeanFromVelocity, -settings.assistMaxLean, settings.assistMaxLean);
            float torque = (desiredAngle - angle * Mathf.Deg2Rad) * settings.assistSpring
                - body.angularVelocity * Mathf.Deg2Rad * settings.assistDamping;
            return Mathf.Clamp(torque, -settings.assistMaxTorque, settings.assistMaxTorque)
                * Assist * tiltWeight * contactWeight * inputWeight;
        }
        // 쉬운 보정: 발이 앞으로 나가면 몸통이 뒤에 남지 않고 디딘 발 위로 따라오게 살살 끌어 준다.
        void BodyFollowAssist(bool leftSupport, bool rightSupport)
        {
            if (settings.bodyFollowAssist <= 0) return;
            float back = leftSupport && rightSupport ? Mathf.Min(leftFoot.body.position.x, rightFoot.body.position.x) : (leftSupport ? leftFoot : rightFoot).body.position.x;
            float front = leftSupport && rightSupport ? Mathf.Max(leftFoot.body.position.x, rightFoot.body.position.x) : back;
            float target = Mathf.Lerp(back, front, settings.followFrontBias) + (Walking ? settings.followLeadWhileStepping : 0);
            float force = (target - CenterOfMass.x) * settings.followSpring - body.linearVelocity.x * settings.followDamping;
            body.AddForce(Vector2.right * Mathf.Clamp(force, -settings.followMaxForce, settings.followMaxForce) * settings.bodyFollowAssist);
        }
        // 한 몸처럼: 다리가 상체를 세우는 목표 각도를 발마다 부드럽게 따라가게 한다.
        // 발이 막 디뎠을 땐 지금 몸 각도에서 시작하니 착지 순간 상체가 휙 꺾이지 않는다.
        float stanceTargetLeft, stanceTargetRight, steerTorque;
        bool supportedLeft, supportedRight;
        // 너무 빨리 도는 것만 눌러 준다(획 꺾임 방지). 천천히 기우는 건 그대로라 넘어질 땐 넘어진다.
        float SpinBrake()
        {
            float spin = body.angularVelocity, excess = Mathf.Abs(spin) - settings.comfortSpin;
            return excess > 0 && settings.spinBrake > 0 ? -Mathf.Sign(spin) * excess * Mathf.Deg2Rad * settings.spinBrake : 0;
        }
        void SupportLeg(FootMotor foot, int supports, ref float smoothTarget, bool justLanded, float dt)
        {
            Vector2 delta = Hip - foot.body.position;
            float length = Mathf.Max(.01f, delta.magnitude);
            Vector2 axis = delta / length;
            Vector2 relativeVelocity = body.GetPointVelocity(Hip) - foot.body.linearVelocity;
            float axialSpeed = Vector2.Dot(relativeVelocity, axis);
            float force = ((settings.legLength - length) * settings.legAxialSpring - axialSpeed * settings.legAxialDamping) / supports;
            force = Mathf.Clamp(force, 0, settings.maxSupportForce / supports);
            Vector2 reaction = axis * force;
            float legAngle = Mathf.Atan2(-axis.x, axis.y) * Mathf.Rad2Deg;
            // Aim the torso between the leg's slant and upright: a leg left behind the hip no longer folds the torso forward.
            float targetAngle = Mathf.LerpAngle(legAngle, 0, settings.stanceUprightBias);
            if (justLanded) smoothTarget = body.rotation;
            smoothTarget = settings.stanceTargetSmoothing <= 0 ? targetAngle : Mathf.LerpAngle(smoothTarget, targetAngle, 1 - Mathf.Exp(-dt / settings.stanceTargetSmoothing));
            float error = Mathf.DeltaAngle(smoothTarget, body.rotation) * Mathf.Deg2Rad;
            float legAngularVelocity = (delta.x * relativeVelocity.y - delta.y * relativeVelocity.x) / (length * length);
            float motor = Mathf.Clamp(error * settings.stanceAngularSpring + (body.angularVelocity * Mathf.Deg2Rad - legAngularVelocity * (1 - settings.stanceUprightBias)) * settings.stanceAngularDamping,
                -settings.maximumStanceTorque, settings.maximumStanceTorque) / supports * stanceYield;
            reaction += new Vector2(-axis.y, axis.x) * (motor / length);
            body.AddForceAtPosition(reaction, Hip);
            body.AddTorque(-motor);
            foot.body.AddForce(-reaction);
        }
        bool CanSupport(FootMotor foot) => foot.Grounded && Hip.y > foot.body.position.y + settings.supportMinHipHeight && Vector2.Distance(Hip, foot.body.position) < settings.legLength * settings.legReachMultiplier;
        bool CanStartStep(int side)
        {
            var stance = side == 0 ? rightFoot : leftFoot;
            return stance.ReadyToSupportStep;
        }
        void OnCollisionStay2D(Collision2D collision)
        {
            if (!Active || session.State != SessionState.Playing) return;
            if (((1 << collision.gameObject.layer) & leftFoot.groundMask) == 0) return;
            groundContact += Time.fixedDeltaTime;
            if (groundContact >= settings.fallContactDelay) session.Fall(session.messages.fellOver);
        }
        void OnCollisionExit2D(Collision2D collision) { groundContact = 0; }
        public void Trip(Vector2 obstacle)
        {
            if (!Active) return;
            body.AddForceAtPosition(new Vector2(-settings.toadImpulse, settings.toadImpulse * settings.toadUpwardRatio), Hip, ForceMode2D.Impulse);
            body.AddTorque((body.rotation > 0 ? 1 : -1) * settings.toadTorque, ForceMode2D.Impulse);
            session.Notify(session.messages.steppedOnToad);
        }
        public int Missteps { get; private set; }
        public void Misstep(Vector2 foot)
        {
            if (!Active || session.State != SessionState.Playing) return;
            Missteps++;
            float toward = foot.x >= body.position.x ? 1 : -1;
            body.AddForce(new Vector2(toward * settings.misstepImpulse, -settings.misstepImpulse * .25f), ForceMode2D.Impulse);
            body.AddTorque(-toward * settings.misstepTorque, ForceMode2D.Impulse);
            session.Notify(session.messages.misstep);
        }
        public void Ragdoll()
        {
            Active = false; buffer.Clear(); frontBlocked = 0; body.simulated = true;
            leftFoot.Release(); rightFoot.Release();
        }
    }
}
