using UnityEngine;

namespace Kongjwi
{
    [CreateAssetMenu(menuName = "Kongjwi/Balance Settings")]
    public sealed class BalanceSettings : ScriptableObject
    {
        [Header("몸과 다리 / Body and legs")]
        [Min(.1f)] public float bodyMass = 2.8f;
        [Min(.5f)] public float legLength = 1.35f;
        public float hipOffset = -.45f;
        [HideInInspector] public float verticalSpring = 170;
        [HideInInspector] public float verticalDamping = 24;
        [HideInInspector] public float horizontalSpring = 32;
        [HideInInspector] public float horizontalDamping = 10;
        [Min(1)] public float maxSupportForce = 180;
        [Header("균형 / Balance")]
        [HideInInspector] public float upperTorque = 12;
        [HideInInspector] public float passiveUprightTorque = 4;
        [HideInInspector] public float angularDamping = 1.8f;
        [HideInInspector] public float leanCenterOffset = .14f;
        [Header("레퍼런스 보행 / Planted feet + whole-body balance")]
        [Min(1)] public float legAxialSpring = 240;
        [Min(0)] public float legAxialDamping = 22;
        [HideInInspector] public float legTensionLimit = 12;
        [HideInInspector] public float lateralLegReaction = .35f;
        [Header("접지 기반 다리 근육 / Contact-based leg muscles")]
        [Min(0)] public float stanceAngularSpring = 55;
        [Min(0)] public float stanceAngularDamping = 12;
        [Min(0)] public float maximumStanceTorque = 35;
        [Tooltip("디딘 다리가 상체를 어느 각도로 맞추려 하는지. 0이면 다리 기울기에 맞춰서, 다리가 몸 뒤에 남으면 상체가 앞으로 꺾입니다. 1이면 다리 기울기와 상관없이 상체를 똑바로 세우려 합니다.")]
        [Range(0, 1)] public float stanceUprightBias = .7f;
        [HideInInspector] public float balanceControlTorque = 42;
        [HideInInspector] public float balanceAngularDamping = 7;
        [HideInInspector] public float maximumControlLean = 26;
        [HideInInspector] public float leanAcceleration = 14;
        [HideInInspector] public float stanceDrag = 3;
        [HideInInspector] public float landingPrediction = .45f;
        [HideInInspector] public float maximumWalkingSpeed = 1.1f;
        [HideInInspector] public float stanceSpeedBrake = 16;
        [Range(.01f, .2f)] public float contactProbe = .055f;
        [Range(0, 1)] public float contactNormalMinimum = .55f;
        [Range(1, 1.5f)] public float legReachMultiplier = 1.18f;
        [Header("평지 보행 실험 / Inertia and weight transfer")]
        [Min(0)] public float inertialSteeringTorque = 38;
        [Min(0)] public float releaseAngularDrag = 3;
        [Tooltip("상체 키를 막 눌렀을 때의 힘 비율. 짧게 톡 누르면 이만큼만 듣습니다.")]
        [Range(.1f, 1)] public float steerTapStrength = .6f;
        [Tooltip("같은 쪽 키를 이 시간(초) 동안 누르고 있으면 힘이 100%가 됩니다. 0이면 누르자마자 100%.")]
        [Min(0)] public float steerRampSeconds = .15f;
        [Min(1)] public float bodyInertiaScale = 7;
        [Header("상체가 살리기 / Upper-body rescue")]
        [Tooltip("양발이 다 떠 있을 때도 상체 키가 이 비율만큼 듣습니다 (팔 휘젓기). 0이면 발이 떠 있을 땐 상체가 아무것도 못 합니다.")]
        [Range(0, 1)] public float airSteerRatio = .65f;
        [Tooltip("몸이 이 각도(도)보다 기울면, 쓰러지는 반대쪽으로 버티는 상체 힘이 커지기 시작합니다.")]
        [Range(5, 80)] public float rescueStartAngle = 22;
        [Tooltip("넘어지기 직전 각도에서 반대쪽으로 버티는 상체 힘의 배수.")]
        [Min(1)] public float rescueBoost = 2.2f;
        [Tooltip("상체가 반대쪽으로 버티고 있으면, 크게 누운 상태에서도 이만큼(초) 더 넘어지지 않고 버틸 기회를 줍니다.")]
        [Min(0)] public float rescueGraceSeconds = .45f;
        [Tooltip("상체 키를 누르는 동안 디딘 다리가 몸 각도를 붙잡는 힘의 비율. 낮을수록 상체 조작이 잘 먹습니다. 1이면 예전과 같습니다.")]
        [Range(0, 1)] public float stanceYieldWhileSteering = .45f;
        [Header("쉬운 보정: 몸 따라오기 / Body follows the feet")]
        [Tooltip("발이 앞으로 나갈 때 몸통이 디딘 발 위로 따라오게 끄는 보정의 세기. 0이면 끕니다(예전처럼 상체를 직접 기울여야 몸이 따라옴).")]
        [Range(0, 1)] public float bodyFollowAssist = 0;
        [Tooltip("몸이 따라갈 위치: 0이면 뒷발 위, 1이면 앞발 위.")]
        [Range(0, 1)] public float followFrontBias = .6f;
        [Tooltip("발이 움직이는 동안 목표를 이만큼(m) 앞으로 둡니다. 걸음에 맞춰 몸이 앞으로 실립니다.")]
        public float followLeadWhileStepping = .08f;
        [Min(0)] public float followSpring = 40;
        [Min(0)] public float followDamping = 8;
        [Min(0)] public float followMaxForce = 35;
        [Header("쉬운 보정: 상체 숙이기 한도 / Upper-body lean limit")]
        [Tooltip("상체 키를 꾹 누르고 있어도 이 각도(도)까지만 숙입니다. 0이면 한도 없이 계속 돌아갑니다(예전 방식).")]
        [Range(0, 60)] public float steerLeanLimit = 0;
        [Tooltip("목표 각도까지 끌어가는 힘(도당). 클수록 빨리 숙여집니다.")]
        [Min(0)] public float steerLeanSpring = 3;
        [Tooltip("숙이는 회전을 붙잡는 감쇠(도/초당). 클수록 덜 출렁입니다.")]
        [Min(0)] public float steerLeanDamping = .3f;
        [Header("쉬운 보정: 구멍 가장자리 착지 / Landing snap")]
        [Tooltip("발이 구멍에 떨어질 자리면, 이 거리(m) 안의 가까운 땅으로 옮겨 디딥니다(앞쪽 먼저). 0이면 끕니다.")]
        [Range(0, .5f)] public float landingSnapDistance = 0;
        [Header("한 몸처럼 / Upper and lower body as one")]
        [Tooltip("다리가 상체를 세우는 목표 각도가 바뀔 때 따라가는 시간(초). 클수록 착지·발 바꿈 때 상체가 덜 휙 꺾인다. 0이면 즉시.")]
        [Min(0)] public float stanceTargetSmoothing = 0;
        [Tooltip("상체 키를 누르고 뗄 때 다리 힘이 바뀌는 데 걸리는 시간(초). 0이면 즉시.")]
        [Min(0)] public float stanceYieldBlendSeconds = 0;
        [Tooltip("상체 키 힘이 들어가는 데 걸리는 시간(초). 0이면 즉시.")]
        [Min(0)] public float steerSmoothing = 0;
        [Tooltip("걷는 발이 몸을 당기는 힘을 어디에 줄지. 1=엉덩이(상체가 잘 돌아감), 0=몸 중심(몸 전체가 같이 움직임).")]
        [Range(0, 1)] public float footReactionAtHip = 1;
        [Tooltip("상체가 이 속도(도/초)보다 빨리 돌면 브레이크를 건다. 획 꺾임 방지.")]
        [Min(10)] public float comfortSpin = 140;
        [Tooltip("위 속도를 넘었을 때 브레이크 세기. 0이면 끔.")]
        [Min(0)] public float spinBrake = 0;
        [Header("상체 중심잡기 / Step sway")]
        [Tooltip("발이 닿을 때마다 상체를 흔드는 힘. 0이면 흔들림 없음. 클수록 1P가 A/D로 자주 잡아줘야 한다.")]
        [Min(0)] public float stepSwayImpulse = 0;
        [Tooltip("이미 기운 쪽으로 흔들림이 쏠리는 정도(0=완전 무작위, 1=기운 쪽으로 강하게).")]
        [Range(0, 1.5f)] public float stepSwayFollowTilt = .6f;
        [Tooltip("이 각도 이상 기울어 있으면 쏠림이 최대가 된다.")]
        [Range(1, 30)] public float stepSwayFollowAngle = 8;
        [Header("약한 균형 보정 / Gentle grounded assist")]
        [Range(0, 1)] public float balanceAssist = 1;
        [Min(0)] public float assistSpring = 18;
        [Min(0)] public float assistDamping = 10;
        [Min(0)] public float assistMaxTorque = 6;
        [Range(5, 40)] public float assistFadeAngle = 25;
        [HideInInspector] public float singleSupportSpeed = .6f;
        [HideInInspector] public float weightTransferWindow = .18f;
        [Min(.01f)] public float movingFootMass = .18f;
        [Min(1)] public float footMuscleSpring = 65;
        [Min(0)] public float footMuscleDamping = 6;
        [Min(1)] public float maximumFootMuscleForce = 14;
        [Min(1)] public float swingLegTether = 55;
        [Range(0, 1)] public float footReaction = 1;
        [Header("보폭은 상체 기울기로 / Stride from upper-body lean")]
        [Tooltip("켜면 보폭을 상체 기울기가 정합니다 (앞으로 기울수록 큰 걸음). 다리는 누를 때마다 바로 한 걸음 — 연타하면 그만큼 빨리 걷습니다. 끄면 예전처럼 누르는 간격이 보폭을 정합니다.")]
        public bool strideFromLean = true;
        [Tooltip("몸이 똑바로 서 있을 때의 보폭(m).")]
        [Min(.05f)] public float uprightStride = .35f;
        [Tooltip("앞으로 이 각도(도)만큼 기울면 가장 큰 보폭(Max Stride)이 됩니다. 뒤로 같은 만큼 기울면 가장 작은 보폭이 됩니다.")]
        [Range(2, 45)] public float leanStrideAngle = 14;
        [Header("꾹 누른 만큼 보폭 / Hold to stretch")]
        [Tooltip("켜면 발 키를 꾹 누른 시간만큼 다리가 벌어집니다. 톡 치면 짧은 걸음, 오래 누르면 큰 걸음. 키를 떼면 발이 내려갑니다.")]
        public bool strideFromHold = true;
        [Tooltip("톡 쳤을 때의 보폭(m).")]
        [Min(.05f)] public float holdMinStride = .3f;
        [Tooltip("끝까지 눌렀을 때의 보폭(m).")]
        [Min(.1f)] public float holdMaxStride = .85f;
        [Tooltip("이 시간(초)만큼 누르면 가장 큰 보폭이 되고, 더 누르고 있으면 발이 알아서 내려갑니다.")]
        [Min(0)] public float holdFullSeconds = .4f;
        [Header("입력 간격 → 보폭 / No rhythm window")]
        [Min(.05f)] public float minStride = .2f;
        [Min(.1f)] public float maxStride = .85f;
        [Min(0)] public float stridePerSecond = .5f;
        public float firstStride = .42f;
        [Tooltip("이 시간(초) 넘게 쉬면 다음 걸음이 첫걸음 보폭으로 돌아옵니다. 0이면 쉬어도 가장 큰 보폭이 유지됩니다.")]
        [Min(0)] public float restStrideSeconds = 2.2f;
        public float minStepDuration = .28f;
        public float maxStepDuration = .56f;
        public float minFootLift = .15f;
        public float maxFootLift = .65f;
        public float maxFootReach = 1.0f;
        [Header("물 / Water")]
        public float spillAngle = 16;
        public float spillRate = 14;
        public float sloshSpring = 12;
        public float sloshDamping = 3;
        [Header("실패와 회복 / Failure")]
        public float fallContactDelay = .14f;
        public float fallY = -3;
        public float fallAnimationSeconds = 1.1f;
        [Tooltip("몸이 이 각도 넘게 누운 채로 머물면 바닥에 닿지 않아도 넘어진 것으로 봅니다.")]
        [Range(45, 120)] public float fallTiltAngle = 80;
        [Min(.05f)] public float fallTiltSeconds = .35f;
        [Header("바람 / Wind")]
        [Tooltip("StageDefinition.wind 값에 곱해지는 힘(N). 몸 중심에 수평으로 작용합니다.")]
        [Min(0)] public float windForce = 2.5f;
        [Header("헛디딤 / Stepping into a gap")]
        [Tooltip("발이 땅 없는 곳으로 내려갔을 때 몸이 그쪽으로 쏠리는 세기. 0이면 구멍을 밟아도 몸이 흔들리지 않습니다.")]
        [Min(0)] public float misstepImpulse = 1.4f;
        [Min(0)] public float misstepTorque = 1.2f;
        [Header("장애물 / Toad")]
        public float toadImpulse = 2;
        public float toadTorque = 1.1f;
        [Tooltip("두꺼비를 밟았을 때 뒤로 밀리는 힘 중 위쪽 비율.")]
        public float toadUpwardRatio = .25f;
        public Vector2 toadLaunch = new Vector2(5, 9);
        [Tooltip("날아가는 두꺼비의 회전 속도(도/초).")]
        public float toadLaunchSpin = -620;
        [Min(0)] public float toadDespawnSeconds = 5;

        [Header("걸음 입력 처리 / Step input buffer")]
        [Tooltip("발이 움직이는 동안 눌러 둔 걸음을 몇 개까지 기억할지. 넘치면 가장 오래된 입력부터 버립니다.")]
        [Range(1, 6)] public int stepBufferSize = 2;
        [Tooltip("다음 차례가 된 예약 걸음이, 움직이는 발도 없는데 받치는 발이 땅에 없어서(구멍에 걸림 등) 이 시간(초) 넘게 못 나가면 버립니다. 앞 걸음이나 착지를 기다리는 시간은 세지 않습니다. 0이면 버리지 않습니다.")]
        [Min(0)] public float stepBufferSeconds = .6f;
        [Tooltip("에디터 콘솔에 걸음 입력 처리 결과를 찍습니다.")]
        public bool logStepInput;
        [Tooltip("같은 발 키를 이 시간(초) 안에 다시 누르면 한 번 누른 것으로 봅니다 (키 튐 방지).")]
        [Min(0)] public float franticTapWindow = .08f;
        [Tooltip("발이 움직이는 중에 다음 발을 누르면, 움직이던 발이 남은 궤적을 건너뛰고 바로 내려와 디딥니다. 끄면 앞 걸음이 끝까지 다 움직인 뒤에야 다음 발이 나갑니다.")]
        public bool hurrySwingOnPress = true;
        [Tooltip("내려가는 발이 목표 지점보다 이만큼(m) 더 아래를 향해 눌러서 땅에 확실히 닿게 합니다. 0이면 목표 높이에서 떠 있다가 시간 초과로 떨어질 수 있습니다.")]
        [Range(0, .1f)] public float landingPress = .04f;

        [Header("연타 종종걸음 / Panic mashing")]
        [Tooltip("이전 걸음과 이 시간(초)보다 빨리 누르면 '연타'로 보고, 낮고 빠른 종종걸음으로 바로바로 내딛습니다. 0이면 끕니다.")]
        [Min(0)] public float scrambleInterval = .26f;
        [Tooltip("종종걸음 한 번이 걸리는 시간(초). 작을수록 연타 속도를 잘 따라갑니다.")]
        [Min(.05f)] public float scrambleStepDuration = .13f;
        [Tooltip("종종걸음 때 발을 드는 높이(m).")]
        [Min(0)] public float scrambleFootLift = .09f;
        [Tooltip("종종걸음 중에는 내려가던 발이 땅에서 이 높이(m) 안이면 다음 발이 미리 떠납니다. 클수록 연타가 잘 먹지만 양발이 같이 떠서 휘청이기 쉽습니다.")]
        [Range(0, .3f)] public float scrambleHandoffHeight = .07f;
        [Tooltip("발이 움직이는 중에 눌러 둔 걸음은 입력 간격을 최소 이 값(초)으로 쳐서 보폭을 정합니다.")]
        [Min(0)] public float queuedStepInterval = .24f;
        [Tooltip("내려가던 발이 땅에서 이 높이(m) 안까지 오면 다음 발을 미리 들 수 있습니다. 0이면 완전히 디딘 뒤에만 듭니다. 너무 크면 양발이 동시에 떠서 넘어지기 쉽습니다.")]
        [Range(0, .3f)] public float earlyHandoffHeight = 0;
        [Tooltip("쉰 뒤 보폭이 첫걸음 보폭으로 돌아가는 데 걸리는 시간(초).")]
        [Min(.01f)] public float restStrideBlendSeconds = .5f;
        [Tooltip("시작할 때 양발이 몸 중심에서 떨어진 위치 (좌우 간격, 아래 거리).")]
        public Vector2 startFootOffset = new Vector2(.22f, -1.8f);

        [Header("체중 이동 판정 / Weight transfer")]
        [Tooltip("받치는 발보다 몸 중심이 이만큼(m) 뒤에 있어도 다음 발을 들 수 있습니다.")]
        [Min(0)] public float weightReadyBehind = .1f;
        [Tooltip("받치는 발보다 몸 중심이 이만큼(m) 앞까지 '준비됨'으로 봅니다.")]
        [Min(0)] public float weightReadyAhead = .3f;
        [Tooltip("엉덩이가 발보다 최소 이만큼(m) 높아야 그 발이 몸을 받칩니다.")]
        [Min(0)] public float supportMinHipHeight = .15f;

        [Header("발 착지 / Foot landing")]
        [Tooltip("착지 직후 미끄러짐을 잡는 시간(초). 이 시간이 지나야 확실히 디딘 것으로 봅니다.")]
        [Min(0)] public float landingSettleSeconds = .08f;
        [Tooltip("착지 후 미끄러지는 속도가 이 값 이하면 바로 다음 발로 체중을 옮길 수 있습니다.")]
        [Min(0)] public float earlyTransferSlideSpeed = .4f;
        [Min(0)] public float landingGrip = 12;
        [Min(0)] public float landingGripMaxForce = 3;
        [Min(0)] public float footLinearDamping = .25f;
        [Tooltip("공중에 뜬 발이 다리 길이를 넘었을 때 당겨오는 감쇠.")]
        [Min(0)] public float swingLegTetherDamping = 6;
        [Tooltip("발을 이만큼 들었을 때(최대 높이 대비) 앞으로 뻗기 시작합니다.")]
        [Range(0, 1)] public float liftPhaseHeight = .7f;
        [Tooltip("걸음 시간 중 이 비율이 지나면 높이와 상관없이 앞으로 뻗습니다.")]
        [Range(0, 1)] public float liftPhaseTime = .45f;
        [Tooltip("목표 지점과 이 거리(m) 안이면 발을 내리기 시작합니다.")]
        [Min(0)] public float reachTolerance = .1f;
        [Tooltip("걸음 시간의 이 배수가 지나면 목표에 못 닿아도 발을 내립니다.")]
        [Min(1)] public float reachTimeoutMultiplier = 1.3f;
        [Tooltip("걸음 시간의 이 배수가 지나도 못 디디면 발을 떨어뜨립니다.")]
        [Min(1)] public float stepTimeoutMultiplier = 3;

        [Header("돌턱 걸림 / Tripping on a ledge")]
        [Tooltip("벽면의 기울기(법선 x)가 이 값 이상이면 돌턱에 걸린 것으로 봅니다.")]
        [Range(0, 1)] public float tripWallNormal = .7f;
        [Min(0)] public float tripCooldown = .4f;
        [Tooltip("돌턱에 걸렸을 때 뒤로 밀리는 힘 (두꺼비 충격량에 대한 비율).")]
        [Min(0)] public float tripPushbackRatio = .3f;
        public float tripLift = .1f;

        [Header("약한 균형 보정 세부 / Assist details")]
        [Tooltip("이 각도(도)까지는 보정이 100% 작동하고, assistFadeAngle까지 점점 줄어듭니다.")]
        [Range(0, 40)] public float assistFullAngle = 10;
        [Tooltip("몸 중심이 발 밖으로 이 거리(m)를 넘기 시작하면 보정이 줄어듭니다.")]
        [Min(0)] public float assistOutsideStart = .08f;
        [Tooltip("몸 중심이 발 밖으로 이 거리(m)를 넘으면 보정이 꺼집니다.")]
        [Min(0)] public float assistOutsideEnd = .32f;
        [Min(0)] public float assistLeanFromOffset = .8f;
        [Min(0)] public float assistLeanFromVelocity = .45f;
        [Tooltip("보정이 몸을 기울이려는 최대 각도(라디안).")]
        [Min(0)] public float assistMaxLean = .12f;

        [Header("물 세부 / Water details")]
        [Tooltip("몸이 급히 돌 때 물이 출렁이는 정도.")]
        [Min(0)] public float sloshFromRotation = .12f;
        [Min(0)] public float maxSlosh = 40;
        [Tooltip("넘침 각도를 이만큼(도) 넘으면 spillRate 속도로 쏟아집니다.")]
        [Min(1)] public float spillAngleRange = 30;
        [Tooltip("별 2개를 받는 최소 물 양(%).")]
        [Range(0, 100)] public float twoStarWater = 100f / 3f;
        [Tooltip("별 3개를 받는 최소 물 양(%).")]
        [Range(0, 100)] public float threeStarWater = 200f / 3f;

        [Header("바람 세부 / Wind gusts")]
        [Min(0)] public float windGustFrequency = .9f;
        [Min(0)] public float windSwellFrequency = .37f;
        [Tooltip("바람이 가장 약할 때의 세기 비율.")]
        [Range(0, 1)] public float windCalmFloor = .6f;

        [Header("도착 / Finish")]
        [Tooltip("몸이 이 각도(도) 안으로 서 있어야 도착으로 인정합니다.")]
        [Range(0, 90)] public float finishMaxTilt = 45;

        // Stride for a press that comes this long after the previous accepted one.
        public float StrideAfter(float interval)
        {
            float stride = Stride(interval);
            if (restStrideSeconds <= 0 || interval <= restStrideSeconds) return stride;
            return Mathf.Lerp(stride, firstStride, Mathf.SmoothStep(0, 1, (interval - restStrideSeconds) / restStrideBlendSeconds));
        }
        public float Stride(float interval) => Mathf.Clamp(minStride + Mathf.Max(0, interval) * stridePerSecond, minStride, maxStride);
        public float QueuedStride => Stride(queuedStepInterval);
        public int StarsFor(float water) => water <= 0 ? 0 : water < twoStarWater ? 1 : water < threeStarWater ? 2 : 3;
        public static int Stars(float water) => water <= 0 ? 0 : water < 100f / 3f ? 1 : water < 200f / 3f ? 2 : 3;
    }
}
