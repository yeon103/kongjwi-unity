using UnityEngine;

namespace Kongjwi
{
    public sealed class WaterVessel : MonoBehaviour
    {
        public BalanceCharacter character;
        public Transform waterSurface;
        public ParticleSystem spillParticles;
        public float Remaining { get; private set; } = 100;
        public float Slosh { get; private set; }
        float velocity, previousAngular;
        public void ResetWater() { Remaining = 100; Slosh = velocity = previousAngular = 0; }
        public void Tick(float dt)
        {
            var s = character.settings;
            float angular = character.body.angularVelocity;
            velocity += (-Slosh * s.sloshSpring - velocity * s.sloshDamping - (angular - previousAngular) * .12f) * dt;
            Slosh = Mathf.Clamp(Slosh + velocity * dt, -40, 40); previousAngular = angular;
            float tilt = Mathf.Abs(Mathf.DeltaAngle(0, character.body.rotation) + Slosh);
            float amount = Mathf.Max(0, tilt - s.spillAngle) / 30 * s.spillRate * dt;
            bool spilling = amount > .001f && Remaining > 0;
            Remaining = Mathf.Max(0, Remaining - amount);
            if (waterSurface)
            {
                var scale = waterSurface.localScale; scale.y = Mathf.Max(.001f, Remaining / 100 * .22f); waterSurface.localScale = scale;
                waterSurface.localRotation = Quaternion.Euler(0, 0, -character.body.rotation + Slosh);
            }
            if (spillParticles)
            {
                var emission = spillParticles.emission; emission.enabled = spilling;
            }
        }
        public void SetRemainingForValidation(float value) { Remaining = Mathf.Clamp(value, 0, 100); }
    }
}
