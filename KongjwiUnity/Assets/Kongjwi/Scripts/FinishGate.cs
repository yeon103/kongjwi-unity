using UnityEngine;

namespace Kongjwi
{
    public sealed class FinishGate : MonoBehaviour
    {
        // Arriving means standing at the flag: a body that is already tumbling through it has not delivered the water.
        void OnTriggerStay2D(Collider2D other)
        {
            var player = other.GetComponent<BalanceCharacter>();
            if (!player || !player.session || !player.Active) return;
            if (player.SupportCount > 0 && Mathf.Abs(Mathf.DeltaAngle(0, player.body.rotation)) < player.settings.finishMaxTilt) player.session.Complete();
        }
    }
}
