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
        [System.NonSerialized] public BalanceCharacter owner;
        public Vector2 Target { get; private set; }
        Vector2 from;
        float elapsed, duration, lift;
        enum Phase { Planted, Lifting, Reaching, Lowering, Falling }
        Phase phase;
        float lastTrip = -10;
        public bool Blocked { get; private set; }
        public void SetSimulation(bool active)
        {
            body.simulated = active;
            if (active) MakeDynamic();
        }
        void MakeDynamic()
        {
            body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 1;
            body.mass = owner ? owner.settings.movingFootMass : .18f;
            body.linearDamping = .25f; body.constraints = RigidbodyConstraints2D.FreezeRotation;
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
            Swinging = false; Blocked = false; elapsed = 0; phase = Phase.Planted;
            body.bodyType = RigidbodyType2D.Kinematic; body.gravityScale = 0;
            Grounded = TestGround(at, out var onGround);
            body.position = Grounded ? onGround : at;
            body.linearVelocity = Vector2.zero;
            Target = body.position;
            if (owner && owner.Active) MakeDynamic();
        }
        public void Swing(Vector2 target, float seconds, float height)
        {
            from = body.position; Target = target; duration = Mathf.Max(.1f, seconds);
            lift = height; elapsed = 0; Swinging = true; Grounded = false; Blocked = false;
            phase = Phase.Lifting;
            MakeDynamic();
        }
        bool ContactAt(Vector2 at, out Vector2 contact)
        {
            float probe = owner ? owner.settings.contactProbe : .055f;
            float normal = owner ? owner.settings.contactNormalMinimum : .55f;
            var hit = Physics2D.Raycast(at + Vector2.up * .015f, Vector2.down, footRadius + probe + .015f, groundMask);
            contact = hit ? hit.point + Vector2.up * footRadius : at;
            return hit && hit.normal.y >= normal && Mathf.Abs(contact.y - at.y) <= probe;
        }
        public void Tick(float dt)
        {
            if (Grounded)
            {
                if (!ContactAt(body.position, out var contact)) { Grounded = false; phase = Phase.Falling; }
                return;
            }
            if (Swinging)
            {
                elapsed += dt;
                if (phase == Phase.Lifting && (body.position.y >= from.y + lift * .7f || elapsed >= duration * .45f)) phase = Phase.Reaching;
                if (phase == Phase.Reaching && (Mathf.Abs(body.position.x - Target.x) < .1f || elapsed >= duration * 1.3f)) phase = Phase.Lowering;
                if (elapsed > duration * 3)
                {
                    Swinging = false; phase = Phase.Falling; return;
                }
                Vector2 goal = phase == Phase.Lowering ? Target : new Vector2(phase == Phase.Lifting ? from.x : Target.x, Mathf.Max(from.y, Target.y) + lift);
                var settings = owner ? owner.settings : null;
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
                if (owner && owner.Active) owner.body.AddForceAtPosition(-force * settings.footReaction, owner.Hip);
            }
        }
        public void Release() { Swinging = false; Grounded = false; phase = Phase.Falling; body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 1; }
        void OnCollisionStay2D(Collision2D collision)
        {
#if UNITY_EDITOR
            if (owner && ProgressStore.ValidationMode && phase == Phase.Lowering && !Grounded && collision.contactCount > 0) Debug.Log($"FOOT_CONTACT {name} normal={collision.GetContact(0).normal} layer={collision.gameObject.layer} active={owner.Active} pos={body.position}");
#endif
            if (!owner || !owner.Active || Grounded || (phase != Phase.Lowering && phase != Phase.Falling)) return;
            if (((1 << collision.gameObject.layer) & groundMask) == 0) return;
            for (int i = 0; i < collision.contactCount; i++)
            {
                if (collision.GetContact(i).normal.y < owner.settings.contactNormalMinimum) continue;
                Target = body.position;
                Grounded = true; Swinging = false; phase = Phase.Planted;
                owner.session.sound.Play(GameSound.Step, .5f); break;
            }
        }
        void OnCollisionEnter2D(Collision2D contact)
        {
            if (!owner || !owner.Active || Time.time - lastTrip < .4f || ((1 << contact.gameObject.layer) & groundMask) == 0) return;
            for (int i = 0; i < contact.contactCount; i++)
            {
                var point = contact.GetContact(i);
                if (Mathf.Abs(point.normal.x) < .7f) continue;
                lastTrip = Time.time;
                Blocked = true; phase = Phase.Lowering;
                Target = new Vector2(body.position.x, Mathf.Min(Target.y, from.y));
                owner.body.AddForceAtPosition(new Vector2(-owner.settings.toadImpulse * .3f, .1f), owner.Hip, ForceMode2D.Impulse);
                owner.session.Notify("돌턱에 발이 걸렸어요! 중심을 잡아요."); break;
            }
        }
        void OnDrawGizmosSelected() { Gizmos.color = Color.cyan; Gizmos.DrawWireSphere(Target, footRadius); }
    }
}
