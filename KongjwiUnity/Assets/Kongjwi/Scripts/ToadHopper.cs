using UnityEngine;

namespace Kongjwi
{
    // 움직이는 두꺼비: 제자리 근처를 폴짝폴짝 왔다 갔다 한다. 밟히면(ToadObstacle.Launched) 멈춘다.
    [RequireComponent(typeof(ToadObstacle))]
    public sealed class ToadHopper : MonoBehaviour
    {
        [Tooltip("처음 자리에서 좌우로 얼마나 멀리까지 다니는지(m).")]
        public float range = 1f;
        [Tooltip("한 번 뛸 때 가는 거리(m).")]
        public float hopDistance = .45f;
        public float hopHeight = .32f;
        public float hopSeconds = .4f;
        [Tooltip("한 번 뛰고 쉬는 시간(초). 매번 조금씩 달라진다.")]
        public float restSeconds = 1.1f;
        ToadObstacle toad;
        float originX, baseY, timer, hopT;
        int direction = -1;
        bool hopping;
        Vector2 from, to;
        Vector3 artScale;

        void Start()
        {
            toad = GetComponent<ToadObstacle>();
            originX = transform.position.x; baseY = transform.position.y;
            timer = Random.Range(.2f, restSeconds);
        }

        void FixedUpdate()
        {
            if (!toad || toad.Launched || !toad.body) { enabled = false; return; }
            float dt = Time.fixedDeltaTime;
            if (!hopping)
            {
                timer -= dt;
                if (timer > 0) return;
                float next = toad.body.position.x + direction * hopDistance;
                if (Mathf.Abs(next - originX) > range) { direction = -direction; next = toad.body.position.x + direction * hopDistance; }
                from = toad.body.position; to = new Vector2(next, baseY);
                hopping = true; hopT = 0;
                if (toad.art) { toad.art.flipX = direction > 0; artScale = toad.art.transform.localScale; }
                return;
            }
            hopT = Mathf.Min(1, hopT + dt / hopSeconds);
            toad.body.MovePosition(Vector2.Lerp(from, to, hopT) + Vector2.up * Mathf.Sin(hopT * Mathf.PI) * hopHeight);
            if (toad.art && artScale != Vector3.zero)
            {
                float stretch = 1 + Mathf.Sin(hopT * Mathf.PI) * .12f;
                toad.art.transform.localScale = new Vector3(artScale.x / stretch, artScale.y * stretch, artScale.z);
            }
            if (hopT >= 1)
            {
                hopping = false;
                timer = restSeconds * Random.Range(.7f, 1.3f);
                if (toad.art && artScale != Vector3.zero) toad.art.transform.localScale = artScale;
            }
        }
    }
}
