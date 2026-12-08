using UnityEngine;

namespace Kongjwi
{
    public sealed class WaterVessel : MonoBehaviour
    {
        public BalanceCharacter character;
        public Transform waterSurface;
        public ParticleSystem spillParticles;
        [Tooltip("물이 가득 찼을 때 물 표면 오브젝트의 Y 크기.")]
        [Min(.001f)] public float fullSurfaceHeight = .22f;
        public float Remaining { get; private set; } = 100;
        public float Slosh { get; private set; }
        public bool Spilling { get; private set; }
        // Signed angle the water surface makes with the rim; spilling starts past BalanceSettings.spillAngle.
        public float SurfaceTilt => character ? Mathf.DeltaAngle(0, character.body.rotation) + Slosh : 0;
        float velocity, previousAngular;
        public void ResetWater() { Remaining = 100; Slosh = velocity = previousAngular = 0; Spilling = false; }
        public void Tick(float dt)
        {
            var s = character.settings;
            float angular = character.body.angularVelocity;
            velocity += (-Slosh * s.sloshSpring - velocity * s.sloshDamping - (angular - previousAngular) * s.sloshFromRotation) * dt;
            Slosh = Mathf.Clamp(Slosh + velocity * dt, -s.maxSlosh, s.maxSlosh); previousAngular = angular;
            float tilt = Mathf.Abs(Mathf.DeltaAngle(0, character.body.rotation) + Slosh);
            float amount = Mathf.Max(0, tilt - s.spillAngle) / s.spillAngleRange * s.spillRate * dt;
            bool spilling = amount > .001f && Remaining > 0;
            Remaining = Mathf.Max(0, Remaining - amount);
            Spilling = spilling;
            var sound = character.session ? character.session.sound : null;
            if (sound && spilling) sound.Spill(Mathf.Clamp01(amount / dt / Mathf.Max(.01f, s.spillRate) * 1.6f));
            if (waterSurface)
            {
                var scale = waterSurface.localScale; scale.y = Mathf.Max(.001f, Remaining / 100 * fullSurfaceHeight); waterSurface.localScale = scale;
                waterSurface.localRotation = Quaternion.Euler(0, 0, -character.body.rotation + Slosh);
            }
            if (spillParticles)
            {
                var emission = spillParticles.emission; emission.enabled = spilling;
            }
        }
        // The run is over: nothing ticks the vessel any more, so the last frame's spill must not keep spraying.
        public void StopSpill()
        {
            Spilling = false;
            if (spillParticles) { var emission = spillParticles.emission; emission.enabled = false; }
        }
        public void Refill(float amount) { Remaining = Mathf.Clamp(Remaining + amount, 0, 100); }
        public void SetRemainingForValidation(float value) { Remaining = Mathf.Clamp(value, 0, 100); }
    }
}
