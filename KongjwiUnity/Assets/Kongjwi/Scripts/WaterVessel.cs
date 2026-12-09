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
        // 무엇을 나르는지. 물동이 말고는 줄어드는 이유가 다르다(충격, 식음, 흔들림, 새는 구멍).
        public CargoKind cargo;
        // 지금 짐이 줄고 있는 중인지와 머리 위에 띄울 말.
        public bool Troubled { get; private set; }
        public string Warning { get; private set; }
        public float PluggedUntil { get; private set; }
        public bool Plugged => Time.time < PluggedUntil;
        float averageSpeed, shockUntil;
        string shockText;
        // Signed angle the water surface makes with the rim; spilling starts past BalanceSettings.spillAngle.
        public float SurfaceTilt => character ? Mathf.DeltaAngle(0, character.body.rotation) + Slosh : 0;
        float velocity, previousAngular;
        public void ResetWater() { Remaining = 100; Slosh = velocity = previousAngular = 0; Spilling = Troubled = false; Warning = null; PluggedUntil = 0; averageSpeed = 1; shockUntil = 0; }
        // 발이 땅에 닿았다: 달걀은 깨지고 아기는 움찔한다.
        public void OnLanded(float impact)
        {
            var t = Tuning; if (t == null || !character.Active) return;
            if (cargo == CargoKind.Eggs && impact > t.eggBreakImpact) Shock((impact - t.eggBreakImpact) * t.eggLossPerImpact + 4, "달걀 깨졌다!");
            else if (cargo == CargoKind.Baby && impact > t.babyLandImpact) Shock((impact - t.babyLandImpact) * t.babyLandLoss + 2, "아기가 움찔!");
        }
        void Shock(float loss, string text)
        {
            Remaining = Mathf.Max(0, Remaining - loss); shockUntil = Time.time + .8f; shockText = text;
            var sound = character.session ? character.session.sound : null;
            if (sound) sound.PlayPitched(GameSound.Click, .8f, .55f);
        }
        // 두꺼비가 깨진 독 구멍을 막아 준다.
        public void Plug(float seconds) { PluggedUntil = Time.time + seconds; }
        CargoTuning Tuning => character && character.session ? character.session.cargoTuning : null;
        public void Tick(float dt)
        {
            var s = character.settings;
            float angular = character.body.angularVelocity;
            velocity += (-Slosh * s.sloshSpring - velocity * s.sloshDamping - (angular - previousAngular) * s.sloshFromRotation) * dt;
            Slosh = Mathf.Clamp(Slosh + velocity * dt, -s.maxSlosh, s.maxSlosh); previousAngular = angular;
            float tilt = Mathf.Abs(Mathf.DeltaAngle(0, character.body.rotation) + Slosh);
            float amount = Mathf.Max(0, tilt - s.spillAngle) / s.spillAngleRange * s.spillRate * dt * Cargo.SpillScale(cargo);
            string warning = amount > .001f ? cargo == CargoKind.Eggs ? "달걀이 굴러떨어져요!" : cargo == CargoKind.Soup ? "국이 넘쳐요!" : "물이 넘쳐요!" : null;
            var tune = Tuning;
            if (tune != null)
            {
                averageSpeed = Mathf.Lerp(averageSpeed, character.body.linearVelocity.x, 1 - Mathf.Exp(-dt));
                switch (cargo)
                {
                    case CargoKind.Soup:
                        if (averageSpeed < tune.soupMoveSpeed) { amount += tune.soupCoolRate * dt; warning ??= "국이 식어요! 걸어요!"; }
                        break;
                    case CargoKind.Baby:
                        float shake = Mathf.Abs(angular);
                        if (shake > tune.babyShake) { amount += Mathf.Min(3, (shake - tune.babyShake) / tune.babyShake) * tune.babyWakeRate * dt; warning ??= "아기가 깨려 해요!"; }
                        break;
                    case CargoKind.CrackedJar:
                        if (!Plugged) { amount += tune.leakRate * dt; warning ??= "독이 새요!"; }
                        break;
                }
                var stage = character.session.CurrentStage;
                if (stage && (stage.rules & GroundRule.Rain) != 0 && (cargo == CargoKind.Water || cargo == CargoKind.CrackedJar))
                    Remaining = Mathf.Min(100, Remaining + tune.rainRefill * dt);
            }
            if (Time.time < shockUntil) warning = shockText;
            Troubled = warning != null && Remaining > 0;
            Warning = Troubled ? warning : null;
            bool spilling = amount > .001f && Remaining > 0;
            Remaining = Mathf.Max(0, Remaining - amount);
            Spilling = spilling;
            var sound = character.session ? character.session.sound : null;
            if (sound && spilling && Cargo.Liquid(cargo) && tilt > s.spillAngle) sound.Spill(Mathf.Clamp01(amount / dt / Mathf.Max(.01f, s.spillRate) * 1.6f));
            if (waterSurface)
            {
                var scale = waterSurface.localScale; scale.y = Mathf.Max(.001f, Remaining / 100 * fullSurfaceHeight); waterSurface.localScale = scale;
                waterSurface.localRotation = Quaternion.Euler(0, 0, -character.body.rotation + Slosh);
            }
            if (spillParticles)
            {
                var emission = spillParticles.emission; emission.enabled = spilling && Cargo.Liquid(cargo) && tilt > s.spillAngle;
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
