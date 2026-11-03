using UnityEngine;

namespace Kongjwi
{
    [RequireComponent(typeof(Rigidbody2D))]
    public sealed class ToadObstacle : MonoBehaviour
    {
        public Rigidbody2D body;
        public Collider2D hitbox;
        public SpriteRenderer art;
        public bool Launched { get; private set; }
        void OnTriggerEnter2D(Collider2D other)
        {
            if (Launched) return;
            var session = FindAnyObjectByType<GameSession>();
            if (!session || session.State != SessionState.Playing) return;
            var foot = other.GetComponent<FootMotor>();
            var player = other.GetComponent<BalanceCharacter>();
            if (!foot && !player) return;
            player = session.Character;
            player.Trip(transform.position);
            Launched = true; hitbox.enabled = false;
            if (art) { float width=art.bounds.size.x; art.sprite=SuppliedArt.Sprite("ToadLaunch"); if(art.sprite) art.transform.localScale=Vector3.one*(width/art.sprite.bounds.size.x); }
            body.bodyType = RigidbodyType2D.Dynamic; body.gravityScale = 1;
            body.linearVelocity = player.settings.toadLaunch; body.angularVelocity = -620;
            session.sound.Play(GameSound.Toad);
            Destroy(gameObject, 5);
        }
    }
}

