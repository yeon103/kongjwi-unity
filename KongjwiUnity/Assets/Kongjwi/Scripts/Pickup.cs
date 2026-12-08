using UnityEngine;

namespace Kongjwi
{
    public enum PickupKind { Coin, Water, RiceCake, Hourglass }

    // 길 위에 떠 있는 먹을 것. 콩쥐 몸이나 발이 닿으면 먹는다.
    public sealed class Pickup : MonoBehaviour
    {
        public PickupKind kind;
        SpriteRenderer view, glow;
        CircleCollider2D trigger;
        bool taken;
        float phase, takenAt;
        Vector3 rest;

        public static string ArtName(PickupKind kind) => kind switch
        {
            PickupKind.Water => "Water",
            PickupKind.RiceCake => "RiceCake",
            PickupKind.Hourglass => "Hourglass",
            _ => "Coin",
        };

        public static Pickup Spawn(PickupKind kind, Vector2 at, Transform parent)
        {
            var go = new GameObject("Pickup " + kind);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var pickup = go.AddComponent<Pickup>();
            pickup.kind = kind;
            pickup.trigger = go.AddComponent<CircleCollider2D>();
            pickup.trigger.isTrigger = true;
            pickup.trigger.radius = kind == PickupKind.Coin ? .3f : .36f;
            float size = kind == PickupKind.Coin ? .42f : .56f;
            if (kind != PickupKind.Coin)
            {
                var halo = new GameObject("Glow"); halo.transform.SetParent(go.transform, false);
                pickup.glow = halo.AddComponent<SpriteRenderer>();
                pickup.glow.sprite = ProcArt.Get("Glow"); pickup.glow.sortingOrder = 7;
                pickup.glow.color = kind == PickupKind.Water ? new Color(.6f, .85f, 1, .6f) : kind == PickupKind.RiceCake ? new Color(1, .8f, .85f, .6f) : new Color(1, .9f, .6f, .6f);
                halo.transform.localScale = Vector3.one * size * 2.2f / pickup.glow.sprite.bounds.size.x;
            }
            var art = new GameObject("Art"); art.transform.SetParent(go.transform, false);
            pickup.view = art.AddComponent<SpriteRenderer>();
            pickup.view.sprite = ProcArt.Get(ArtName(kind));
            pickup.view.sortingOrder = 8;
            art.transform.localScale = Vector3.one * size / pickup.view.sprite.bounds.size.x;
            pickup.rest = art.transform.localScale;
            pickup.phase = at.x * 1.7f;
            return pickup;
        }

        void Update()
        {
            if (!view) return;
            float t = Time.time + phase;
            if (!taken)
            {
                view.transform.localPosition = Vector3.up * Mathf.Sin(t * 2.6f) * .07f;
                var scale = rest;
                if (kind == PickupKind.Coin) scale.x *= Mathf.Max(.15f, Mathf.Abs(Mathf.Cos(t * 2.2f)));
                view.transform.localScale = scale;
                if (glow) { var g = glow.color; g.a = .45f + .2f * Mathf.Sin(t * 4); glow.color = g; }
                return;
            }
            float k = (Time.time - takenAt) / .45f;
            view.transform.localPosition = Vector3.up * k * .9f;
            view.transform.localScale = rest * (1 + k * .6f);
            var c = view.color; c.a = 1 - k; view.color = c;
            if (glow) { var g = glow.color; g.a = (1 - k) * .6f; glow.color = g; }
            if (k >= 1) Destroy(gameObject);
        }

        void OnTriggerEnter2D(Collider2D other) { TryTake(other); }
        void OnTriggerStay2D(Collider2D other) { TryTake(other); }
        void TryTake(Collider2D other)
        {
            if (taken) return;
            var character = other.GetComponent<BalanceCharacter>();
            if (!character) { var foot = other.GetComponent<FootMotor>(); if (foot) character = foot.owner; }
            if (!character || !character.session || character.session.State != SessionState.Playing || !character.Active) return;
            taken = true; takenAt = Time.time; trigger.enabled = false;
            character.session.Collect(kind, transform.position);
        }
    }
}
