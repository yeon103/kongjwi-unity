using UnityEngine;

namespace Kongjwi
{
    public sealed class FinishGate : MonoBehaviour
    {
        void OnTriggerEnter2D(Collider2D other)
        {
            var player = other.GetComponent<BalanceCharacter>();
            if (player && player.session) player.session.Complete();
        }
    }
}
