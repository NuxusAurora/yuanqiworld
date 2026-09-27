using UnityEngine;
namespace YuanQi3D.Bootstrap
{
    public sealed class MainRoomBindings : MonoBehaviour
    {
        [SerializeField] private Camera roomCamera;
        [SerializeField] private Transform avatar;
        [SerializeField] private RoomDoor door;
        [SerializeField] private RoomDoor adventureDoor;
        [SerializeField] private Renderer floor, ceiling, leftWall, rightWall, frontWall;
        public Camera Camera => roomCamera;
        public Transform Avatar => avatar;
        public RoomDoor Door => door;
        public RoomDoor AdventureDoor => adventureDoor;
        public void ConfigureAdventure(RoomDoor entrance) => adventureDoor = entrance;
        public void Configure(Camera camera, Transform character, RoomDoor entrance, Renderer ground,
            Renderer top, Renderer left, Renderer right, Renderer front)
        { roomCamera = camera; avatar = character; door = entrance; floor = ground; ceiling = top; leftWall = left; rightWall = right; frontWall = front; }
        public bool TryGetCameraBounds(float clearance, out Vector3 min, out Vector3 max)
        {
            min = max = Vector3.zero;
            if (floor == null || ceiling == null || leftWall == null || rightWall == null || frontWall == null) return false;
            min = new Vector3(leftWall.bounds.max.x + clearance, floor.bounds.max.y + clearance, floor.bounds.min.z + clearance);
            max = new Vector3(rightWall.bounds.min.x - clearance, ceiling.bounds.min.y - clearance, frontWall.bounds.min.z - clearance);
            return true;
        }
    }
}
