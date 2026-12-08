using UnityEngine;

namespace Kongjwi
{
    [ExecuteAlways]
    public sealed class CharacterVisual : MonoBehaviour
    {
        public BalanceCharacter character;
        public LineRenderer leftLeg, rightLeg;
        public float segmentLength = .72f;
        [Min(.2f)] public float artworkLegSegmentLength = .84f;
        public SpriteRenderer artworkTorso;
        public Transform cryOrigin;
        public MeshFilter artworkLeftLeg, artworkRightLeg;
        public Color leftColor = new Color(.77f, .40f, .35f);
        public Color rightColor = new Color(.94f, .71f, .5f);
        [Tooltip("엉덩이 중심에서 좌우 다리 선이 시작하는 간격.")]
        public float hipSpread = .10f;
        void LateUpdate()
        {
            if (!character || !character.settings || !character.leftFoot || !character.rightFoot) return;
            Draw(leftLeg, character.Hip + (Vector2)transform.right * -hipSpread, character.leftFoot.transform.position, -1, leftColor);
            Draw(rightLeg, character.Hip + (Vector2)transform.right * hipSpread, character.rightFoot.transform.position, 1, rightColor);
        }
        void Draw(LineRenderer line, Vector2 hip, Vector2 foot, float side, Color color)
        {
            if (!line) return;
            Vector2 delta = foot - hip; float length = Mathf.Max(.001f, delta.magnitude);
            float bend = Mathf.Sqrt(Mathf.Max(0, segmentLength * segmentLength - Mathf.Pow(Mathf.Min(segmentLength * 2, length) / 2, 2)));
            Vector2 knee = (hip + foot) * .5f + new Vector2(-delta.y, delta.x) / length * bend * side;
            line.positionCount = 3; line.useWorldSpace = true;
            line.SetPosition(0, new Vector3(hip.x, hip.y, -.2f)); line.SetPosition(1, new Vector3(knee.x, knee.y, -.2f)); line.SetPosition(2, new Vector3(foot.x, foot.y, -.2f));
            line.startColor = line.endColor = color;
        }
    }
}
