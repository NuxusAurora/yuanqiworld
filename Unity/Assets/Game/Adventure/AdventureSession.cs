using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.Adventure
{
    public sealed class GuardSnapshot
    {
        public Vector3 Position;
        public Quaternion Rotation;
        public int Health, Energy, MagazineShots;
        public float FireRemaining;
        public bool Alert;
        public float LostTime;
        public Vector3 InvestigationPoint;
        public YuanQi.StowawayBeach.PortGuardPatrol.Progress Patrol;
    }
    /// <summary>Active adventure state. File persistence is handled by AdventureSaveStore.</summary>
    public sealed class AdventureSession
    {
        public static AdventureSession Current { get; private set; } = new AdventureSession();
        public int Slot { get; private set; }
        public static void Activate(AdventureSession session) => Current = session ?? throw new System.ArgumentNullException(nameof(session));
        public void AssignSlot(int slot)
        {
            if (slot < 1 || slot > 3) throw new System.ArgumentOutOfRangeException(nameof(slot));
            Slot = slot;
        }
        public AdventureResources Resources { get; } = new AdventureResources();
        public Dictionary<string, GuardSnapshot> Guards { get; } = new Dictionary<string, GuardSnapshot>();
        public bool HasPosition { get; private set; }
        public Vector3 Position { get; private set; }
        public Quaternion Rotation { get; private set; }
        public Vector2 ViewAngles { get; private set; }
        public float ViewDistance { get; private set; }
        public void SavePlayer(Vector3 position, Quaternion rotation, Vector2 angles, float distance)
        { HasPosition = true; Position = position; Rotation = rotation; ViewAngles = angles; ViewDistance = distance; }
        public static void Restart() => Current = new AdventureSession();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Initialize() => Restart();
    }
}
