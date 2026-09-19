using UnityEngine;

namespace YuanQi3D.World
{
    public sealed class WorldEventTrigger : MonoBehaviour
    {
        [SerializeField] private string eventId = WorldPrototypeController.EventId;
        [SerializeField] private string battleScene = "BattlePrototype";
        public string EventId => eventId;

        private void OnTriggerEnter(Collider other)
        {
            WorldPrototypeController player = other.GetComponent<WorldPrototypeController>();
            if (player != null && player.SuppressedReturnEvent != eventId)
                player.TryStartBattle(eventId, battleScene);
        }

        private void OnTriggerExit(Collider other)
        {
            other.GetComponent<WorldPrototypeController>()?.LeaveReturnEvent(eventId);
        }
    }
}
