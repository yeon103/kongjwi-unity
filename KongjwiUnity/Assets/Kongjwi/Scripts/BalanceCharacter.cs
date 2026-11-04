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
        public Vector2 Hip => body.position + (Vector2)(Quaternion.Euler(0, 0, body.rotation) * new Vector3(0, settings.hipOffset, 0));
        public Vector2 CenterOfMass => body.worldCenterOfMass;
        public float SupportLeft { get; private set; }
        public float SupportRight { get; private set; }
        public int SupportCount { get; private set; }
        public bool Walking => leftFoot.Swinging || rightFoot.Swinging;
        public bool WaitingForWeightTransfer => queued >= 0 && !Walking && !CanStartStep(queued);
        public int PendingFoot => queued;
        public int LastFoot { get; private set; } = -1;
        float lastInput = -1, groundContact;
        int queued = -1;
        float queuedStride;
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
            leftFoot.ResetFoot((Vector2)transform.position + new Vector2(-.22f, -1.8f));
            rightFoot.ResetFoot((Vector2)transform.position + new Vector2(.22f, -1.8f));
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
            ExecuteStep(side, settings.Stride(interval)); return true;
        }
        public void RequestStep(int side)
        {
            if (!Active || session.State != SessionState.Playing || (queued >= 0 && Walking)) return;
            float stride = lastInput < 0 ? settings.firstStride : settings.Stride(Time.time - lastInput);
            lastInput = Time.time;
            if (Walking || !CanStartStep(side)) { queued = side; queuedStride = stride; return; }
            queued = -1;
            ExecuteStep(side, stride);
        }
        void ExecuteStep(int side, float stride)
        {
            var foot = side == 0 ? leftFoot : rightFoot;
            var other = side == 0 ? rightFoot : leftFoot;
            float x = Mathf.Clamp(other.body.position.x + stride, Hip.x - settings.maxFootReach, Hip.x + settings.maxFootReach);
            foot.TestGround(new Vector2(x, Hip.y - settings.legLength), out var target);
            float t = Mathf.InverseLerp(settings.minStride, settings.maxStride, stride);
            foot.Swing(target, Mathf.Lerp(settings.minStepDuration, settings.maxStepDuration, t), Mathf.Lerp(settings.minFootLift, settings.maxFootLift, t));
            LastStride = stride; LastFoot = side;
            // No artificial rotation impulse: shifting foot support produces the wobble.
            session.sound.Play(GameSound.Step, .45f + t * .25f);
        }
        void FixedUpdate()
        {
            if (!Active || session.State != SessionState.Playing) return;
            float dt = Time.fixedDeltaTime;
            leftFoot.Tick(dt); rightFoot.Tick(dt);
            if (!Walking && queued >= 0 && CanStartStep(queued)) { int next = queued; queued = -1; ExecuteStep(next, queuedStride); }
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
                if (leftSupport) SupportLeg(leftFoot, supports);
                if (rightSupport) SupportLeg(rightFoot, supports);
                // Translation comes from contact reactions and leg muscles, never a lean-based propulsion force.
            }
            // Manual counter-torque takes priority; assistance only catches small grounded wobbles.
            float control = supports > 0 ? -input.Upper * settings.inertialSteeringTorque : 0;
            body.AddTorque(control + GentleAssistTorque() - body.angularVelocity * Mathf.Deg2Rad * settings.releaseAngularDrag);
            if (session.CurrentStage.wind > 0) body.AddForce(Vector2.right * Mathf.Sin(Time.time * 1.7f) * session.CurrentStage.wind);
            if (body.position.y < settings.fallY) session.Fall("구멍에 빠졌어요!");
            water.Tick(dt);
        }
        float GentleAssistTorque()
        {
            if (SupportCount == 0 || settings.balanceAssist <= 0) return 0;
            float angle = Mathf.DeltaAngle(0, body.rotation);
            float tiltWeight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(10, settings.assistFadeAngle, Mathf.Abs(angle)));
            float outside = Mathf.Max(SupportLeft - CenterOfMass.x, CenterOfMass.x - SupportRight, 0);
            float contactWeight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.08f, .32f, outside));
            float inputWeight = 1 - Mathf.Clamp01(Mathf.Abs(input.Upper));
            float midpoint = (SupportLeft + SupportRight) * .5f;
            float desiredAngle = Mathf.Clamp((CenterOfMass.x - midpoint) * .8f + body.linearVelocity.x * .45f, -.12f, .12f);
            float torque = (desiredAngle - angle * Mathf.Deg2Rad) * settings.assistSpring
                - body.angularVelocity * Mathf.Deg2Rad * settings.assistDamping;
            return Mathf.Clamp(torque, -settings.assistMaxTorque, settings.assistMaxTorque)
                * settings.balanceAssist * tiltWeight * contactWeight * inputWeight;
        }
        void SupportLeg(FootMotor foot, int supports)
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
            float error = Mathf.DeltaAngle(legAngle, body.rotation) * Mathf.Deg2Rad;
            float legAngularVelocity = (delta.x * relativeVelocity.y - delta.y * relativeVelocity.x) / (length * length);
            float motor = Mathf.Clamp(error * settings.stanceAngularSpring + (body.angularVelocity * Mathf.Deg2Rad - legAngularVelocity) * settings.stanceAngularDamping,
                -settings.maximumStanceTorque, settings.maximumStanceTorque) / supports;
            reaction += new Vector2(-axis.y, axis.x) * (motor / length);
            body.AddForceAtPosition(reaction, Hip);
            body.AddTorque(-motor);
            foot.body.AddForce(-reaction);
        }
        bool CanSupport(FootMotor foot) => foot.Grounded && Hip.y > foot.body.position.y + .15f && Vector2.Distance(Hip, foot.body.position) < settings.legLength * settings.legReachMultiplier;
        bool CanStartStep(int side)
        {
            var stance = side == 0 ? rightFoot : leftFoot;
            return stance.Grounded;
        }
        void OnCollisionStay2D(Collision2D collision)
        {
            if (!Active || session.State != SessionState.Playing) return;
            if (((1 << collision.gameObject.layer) & leftFoot.groundMask) == 0) return;
            groundContact += Time.fixedDeltaTime;
            if (groundContact >= settings.fallContactDelay) session.Fall("아이쿠, 콩쥐 꽈당!");
        }
        void OnCollisionExit2D(Collision2D collision) { groundContact = 0; }
        public void Trip(Vector2 obstacle)
        {
            if (!Active) return;
            body.AddForceAtPosition(new Vector2(-settings.toadImpulse, settings.toadImpulse * .25f), Hip, ForceMode2D.Impulse);
            body.AddTorque((body.rotation > 0 ? 1 : -1) * settings.toadTorque, ForceMode2D.Impulse);
            session.Notify("발목 잡혔다! 두꺼비는 퇴근!!!");
        }
        public void Ragdoll()
        {
            Active = false; queued = -1; body.simulated = true;
            leftFoot.Release(); rightFoot.Release();
        }
    }
}
