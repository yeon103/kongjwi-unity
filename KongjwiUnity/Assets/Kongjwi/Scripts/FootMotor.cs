using UnityEngine;

namespace Kongjwi
{
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public sealed class FootMotor : MonoBehaviour
    {
        public Rigidbody2D body;
        public LayerMask groundMask = 1 << 6;
        public float footRadius = .12f;
        public bool Swinging { get; private set; }
        public bool Grounded { get; private set; }
        public bool ReadyToSupportStep
        {
            get
            {
                if (!Grounded) return false;
                if (Time.fixedTime >= plantedAt + LandingSettleSeconds) return true;
                // Let a clean contact transfer weight early, after one physics tick.
                return Time.fixedTime > plantedAt && Mathf.Abs(LandingSlideSpeed) <= (owner ? owner.settings.earlyTransferSlideSpeed : .40f);
            }
        }
        float LandingSlideSpeed => Vector2.Dot(body.linearVelocity, landingTangent);
        float LandingSettleSeconds => owner ? owner.settings.landingSettleSeconds : .08f;
        float plantedAt = float.NegativeInfinity;
        Vector2 landingTangent;
        [System.NonSerialized] public BalanceCharacter owner;
        public Vector2 Target { get; private set; }
        Vector2 from;
        float elapsed, duration, lift;
        enum Phase { Planted, Lifting, Reaching, Lowering, Falling }
        Phase phase;
        float lastTrip = -10;
        public bool Blocked { get; private set; }
        public string DebugState => $"{phase} grounded={Grounded} swinging={Swinging} blocked={Blocked} ready={ReadyToSupportStep} pos={body.position} v={body.linearVelocity}";
        public void SetSimulation(bool active)
        {
            body.simulated = active;
            if (active) MakeDynamic();
        }
        void MakeDynamic()
        {
            body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 1;
            body.mass = owner ? owner.settings.movingFootMass : .18f;
            body.linearDamping = owner ? owner.settings.footLinearDamping : .25f; body.constraints = RigidbodyConstraints2D.FreezeRotation;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }
        public bool TestGround(Vector2 at, out Vector2 point)
        {
            var hit = Physics2D.Raycast(at + Vector2.up * 2, Vector2.down, 5, groundMask);
            point = hit ? hit.point + Vector2.up * footRadius : at;
            return hit;
        }
        public void ResetFoot(Vector2 at)
        {
            plantedAt = float.NegativeInfinity;
            Swinging = false; Blocked = false; elapsed = 0; phase = Phase.Planted; holding = false;
            body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            Grounded = TestGround(at, out var onGround);
            body.position = Grounded ? onGround : at;
            body.linearVelocity = Vector2.zero;
            Target = body.position;
            if (owner && owner.Active) MakeDynamic();
        }
        bool targetHasGround = true, holding;
        public bool TargetHasGround => targetHasGround;
        // 아직 내려가기 전이라 보폭을 더 늘릴 수 있는 상태.
        public bool Extending => Swinging && phase != Phase.Lowering;
        // 키를 누르고 있는 동안 발 목표를 앞으로 밀어 준다. hold가 꺼지면 그때부터 평소처럼 내려간다.
        public void Extend(Vector2 target, bool hasGround, bool hold, float height, float seconds)
        {
            Target = target; targetHasGround = hasGround;
            lift = Mathf.Max(lift, height); duration = Mathf.Max(duration, seconds);
            if (holding && !hold) elapsed = Mathf.Min(elapsed, duration * (owner ? owner.settings.liftPhaseTime : .45f));
            holding = hold;
        }
        public void Swing(Vector2 target, float seconds, float height, bool hasGround = true)
        {
            targetHasGround = hasGround; holding = false;
            from = body.position; Target = target; duration = Mathf.Max(.1f, seconds);
            lift = height; elapsed = 0; Swinging = true; Grounded = false; Blocked = false;
            phase = Phase.Lifting;
            MakeDynamic();
        }
        static readonly RaycastHit2D[] contactHits = new RaycastHit2D[6];
        bool ContactAt(Vector2 at, out Vector2 contact)
        {
            float probe = owner ? owner.settings.contactProbe : .055f;
            float normal = owner ? owner.settings.contactNormalMinimum : .55f;
            // Sweep the sole itself, not a single ray under its centre: a foot resting on the corner of a
            // stone or on the lip of a hole is held up by the collider there, and must keep counting as
            // planted. A centre ray misses that corner, so the foot flickered between planted and falling
            // and the other foot could never start its step.
            const float Lift = .03f, Shrink = .92f;
            int count = Physics2D.CircleCast(at + Vector2.up * Lift, footRadius * Shrink, Vector2.down, new ContactFilter2D { useLayerMask = true, layerMask = groundMask, useTriggers = false }, contactHits, Lift + footRadius * (1 - Shrink) + probe);
            contact = at;
            // A foot pressed against the side of a stone can report that wall first; the ground under it still holds it.
            for (int i = 0; i < count; i++)
                if (contactHits[i].normal.y >= normal) { contact = contactHits[i].centroid; return true; }
            return false;
        }
        public void Tick(float dt)
        {
            if (Grounded)
            {
                if (!ContactAt(body.position, out _)) { Grounded = false; phase = Phase.Falling; }
                else if (Time.fixedTime < plantedAt + LandingSettleSeconds)
                {
                    // Bleed off swing speed on landing without pinning the foot to a point.
                    float speed = LandingSlideSpeed;
                    float gripMax = owner ? owner.settings.landingGripMaxForce : 3f;
                    float grip = Mathf.Clamp(-speed * body.mass * (owner ? owner.settings.landingGrip : 12), -gripMax, gripMax);
                    body.AddForce(landingTangent * grip);
                }
                return;
            }
            if (!Swinging && owner && owner.Active)
            {
                Vector2 leg = body.position - owner.Hip;
                float reach = owner.settings.legLength * owner.settings.legReachMultiplier;
                if (leg.magnitude > reach)
                    body.AddForce(-leg.normalized * (leg.magnitude - reach) * owner.settings.swingLegTether - body.linearVelocity * body.mass * owner.settings.swingLegTetherDamping);
            }
            if (Swinging)
            {
                var settings = owner ? owner.settings : null;
                float liftHeight = settings ? settings.liftPhaseHeight : .7f, liftTime = settings ? settings.liftPhaseTime : .45f;
                float reachTolerance = settings ? settings.reachTolerance : .1f, reachTimeout = settings ? settings.reachTimeoutMultiplier : 1.3f;
                elapsed += dt;
                bool belowLanding = body.position.y < Target.y - .02f;
                if (phase == Phase.Lifting && !belowLanding && (body.position.y >= from.y + lift * liftHeight || elapsed >= duration * liftTime)) phase = Phase.Reaching;
                if (phase == Phase.Reaching && !holding && (Mathf.Abs(body.position.x - Target.x) < reachTolerance || elapsed >= duration * reachTimeout)) phase = Phase.Lowering;
                // The foot came down where there is nothing to stand on: the weight was already on its way
                // there, so the body lurches after it and the foot is left hanging until it is stepped again.
                if (phase == Phase.Lowering && !targetHasGround && body.position.y <= Target.y + .04f)
                {
                    Swinging = false; phase = Phase.Falling;
                    if (owner) owner.Misstep(body.position);
                    return;
                }
                if (!holding && elapsed > duration * (settings ? settings.stepTimeoutMultiplier : 3))
                {
                    Swinging = false; phase = Phase.Falling; return;
                }
                Vector2 goal = phase == Phase.Lowering ? Target + (targetHasGround ? Vector2.down * (settings ? settings.landingPress : .04f) : Vector2.zero) : new Vector2(phase == Phase.Lifting ? from.x : Target.x, Mathf.Max(from.y, Target.y) + lift);
                Vector2 force = (goal - body.position) * (settings ? settings.footMuscleSpring : 45) - body.linearVelocity * (settings ? settings.footMuscleDamping : 5.5f);
                force.y += body.mass * -Physics2D.gravity.y;
                if (owner)
                {
                    Vector2 leg = body.position - owner.Hip;
                    float reach = settings.legLength * settings.legReachMultiplier;
                    if (leg.magnitude > reach) force -= leg.normalized * (leg.magnitude - reach) * settings.swingLegTether;
                }
                force = Vector2.ClampMagnitude(force, settings ? settings.maximumFootMuscleForce : 9);
                body.AddForce(force);
                // 한 몸처럼: 다리 힘을 엉덩이 한 점에만 주면 상체가 휙 돌아간다. 일부는 몸 중심으로 보내 몸 전체가 같이 움직이게 한다.
                if (owner && owner.Active) owner.body.AddForceAtPosition(-force * settings.footReaction, Vector2.Lerp(owner.CenterOfMass, owner.Hip, settings.footReactionAtHip));
            }
        }
        // The next step was pressed: skip the rest of the arc and come straight down onto the target.
        public bool Hurry()
        {
            if (!Swinging || phase == Phase.Lowering) return false;
            holding = false; phase = Phase.Lowering; return true;
        }
        // Coming down onto real ground and nearly there: close enough to hand the weight over early.
        public bool NearLanding(float height) => Swinging && phase == Phase.Lowering && targetHasGround && body.position.y - Target.y <= height;
        public void Release() { holding = false; Swinging = false; Grounded = false; phase = Phase.Falling; body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 1; }
        void OnCollisionStay2D(Collision2D collision)
        {
#if UNITY_EDITOR
            if (owner && ProgressStore.ValidationMode && phase == Phase.Lowering && !Grounded && collision.contactCount > 0) Debug.Log($"FOOT_CONTACT {name} normal={collision.GetContact(0).normal} layer={collision.gameObject.layer} active={owner.Active} pos={body.position}");
#endif
            if (!owner || !owner.Active || Grounded || (phase != Phase.Lowering && phase != Phase.Falling)) return;
            if (((1 << collision.gameObject.layer) & groundMask) == 0) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                Vector2 normal = collision.GetContact(i).normal;
                if (normal.y < owner.settings.contactNormalMinimum) continue;
                Target = body.position;
                plantedAt = Time.fixedTime;
                landingTangent = new Vector2(normal.y, -normal.x);
                Grounded = true; Swinging = false; phase = Phase.Planted;
                owner.OnFootLanded(this, collision.relativeVelocity.magnitude); break;
            }
        }
        void OnCollisionEnter2D(Collision2D contact)
        {
            if (!owner || !owner.Active || Time.time - lastTrip < owner.settings.tripCooldown || ((1 << contact.gameObject.layer) & groundMask) == 0) return;
            // Brushing the wall of a hole while a foot is pulled straight up out of it is not tripping on a stone.
            if (phase != Phase.Reaching && phase != Phase.Lowering) return;
            for (int i = 0; i < contact.contactCount; i++)
            {
                var point = contact.GetContact(i);
                if (Mathf.Abs(point.normal.x) < owner.settings.tripWallNormal) continue;
                lastTrip = Time.time;
                Blocked = true; phase = Phase.Lowering;
                Target = new Vector2(body.position.x, Mathf.Min(Target.y, from.y));
                owner.body.AddForceAtPosition(new Vector2(-owner.settings.toadImpulse * owner.settings.tripPushbackRatio, owner.settings.tripLift), owner.Hip, ForceMode2D.Impulse);
                owner.session.Notify(owner.session.messages.trippedOnLedge); break;
            }
        }
        void OnDrawGizmosSelected() { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(Target, footRadius); }
    }
}
