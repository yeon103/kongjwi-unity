using UnityEngine;

namespace Kongjwi
{
    // Rects are in the GameHud reference resolution, measured from the top left.
    public sealed class HudLayout : MonoBehaviour
    {
        public Rect bounds;
        [TextArea] public string caption;
        public Color color = Color.white;
    }
}
