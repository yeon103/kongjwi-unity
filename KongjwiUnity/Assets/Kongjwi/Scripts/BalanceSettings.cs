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
        [Min(1)] public float bodyInertiaScale = 7;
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
        [Header("입력 간격 → 보폭 / No rhythm window")]
        [Min(.05f)] public float minStride = .2f;
        [Min(.1f)] public float maxStride = .85f;
        [Min(0)] public float stridePerSecond = .5f;
        public float firstStride = .42f;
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
        [Header("장애물 / Toad")]
        public float toadImpulse = 2.0f;
        public float toadTorque = 1.1f;
        public Vector2 toadLaunch = new Vector2(5, 9);

        public float Stride(float interval) => Mathf.Clamp(minStride + Mathf.Max(0, interval) * stridePerSecond, minStride, maxStride);
        public static int Stars(float water) => water <= 0 ? 0 : water < 100f / 3f ? 1 : water < 200f / 3f ? 2 : 3;
    }
}
