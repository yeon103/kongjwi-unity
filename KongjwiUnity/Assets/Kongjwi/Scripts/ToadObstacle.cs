using UnityEngine;

namespace Kongjwi
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ToadObstacle : MonoBehaviour
    {
        public Rigidbody2D body;
        public Collider2D hitbox;
        public SpriteRenderer art;
        [Tooltip("발이 이 속도(m/s)보다 빠르게 올라가는 중이면 두꺼비를 스쳐도 밟은 것으로 치지 않습니다. 발을 들어 넘어가는 걸음을 살려 줍니다.")]
        [Min(0)] public float risingFootGrace = .05f;
        public bool Launched { get; private set; }
        void OnTriggerEnter2D(Collider2D other) { Touch(other); }
        // 올라가며 스쳐서 무시된 발이 그대로 두꺼비 위로 내려오면 그때 밟은 것으로 친다.
        void OnTriggerStay2D(Collider2D other) { Touch(other); }
        void Touch(Collider2D other)
        {
            if (Launched) return;
            var foot = other.GetComponent<FootMotor>();
            var player = other.GetComponent<BalanceCharacter>();
            if (!foot && !player) return;
            if (foot && foot.Swinging && foot.body.linearVelocity.y > risingFootGrace) return;
            var session = FindAnyObjectByType<GameSession>();
            if (!session || session.State != SessionState.Playing) return;
            player = session.Character;
            // 깨진 독을 나를 때는 두꺼비가 친구: 넘어뜨리지 않고 독 구멍을 막아 준다.
            if (player.water.cargo == CargoKind.CrackedJar)
            {
                Launched = true; hitbox.enabled = false;
                player.water.Plug(session.cargoTuning.toadPlugSeconds);
                session.Notify($"두꺼비가 독 구멍을 막아 줬어요! {session.cargoTuning.toadPlugSeconds:0}초");
                session.sound.PlayPitched(GameSound.Clear, .5f, 1.5f);
                Destroy(gameObject);
                return;
            }
            player.Trip(transform.position);
            Stats.Add("toads");
            Launched = true; hitbox.enabled = false;
            if (art) { float width=art.bounds.size.x; art.sprite=SuppliedArt.Sprite("ToadLaunch"); if(art.sprite) art.transform.localScale=Vector3.one*(width/art.sprite.bounds.size.x); }
            body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 1;
            body.linearVelocity = player.settings.toadLaunch; body.angularVelocity = player.settings.toadLaunchSpin;
            session.sound.Play(GameSound.Toad);
            Destroy(gameObject, player.settings.toadDespawnSeconds);
        }
    }
}

