using UnityEngine;

namespace YuanQi3D.World
{
    public sealed class WorldEventTrigger : MonoBehaviour
    {
        private void OnTriggerEnter(Collider other)
        {
            WorldPrototypeController player = other.GetComponent<WorldPrototypeController>();
            if (player != null)
                player.TryStartBattle();
        }
    }
}
