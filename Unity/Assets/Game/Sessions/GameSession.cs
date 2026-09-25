using System;
using UnityEngine;
using YuanQi3D.Common;
using YuanQi3D.World;
namespace YuanQi3D.Sessions
{
    public sealed class BattleRequest
    {
        public bool IsDuelMode { get; }
        public int Seed { get; }
        public string EventId { get; }
        public string ReturnScene { get; }
        public Vector2 CameraAngles { get; }
        public float CameraDistance { get; }
        public BattleRequest(bool duelMode, int seed, string returnScene, string eventId,
            Vector2 cameraAngles, float cameraDistance)
        {
            IsDuelMode = duelMode; Seed = seed; ReturnScene = returnScene;
            EventId = eventId; CameraAngles = cameraAngles; CameraDistance = cameraDistance;
        }
    }
    public sealed class GameSession
    {
        public static GameSession Shared { get; private set; } = new GameSession();
        public WorldBattleSession World { get; } = new WorldBattleSession();
        public BattleRequest Request { get; internal set; }
        public static void Reset() => Shared = new GameSession();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnStart() => Reset();

        public BattleRequest BeginDuel()
        {
            int seed = Guid.NewGuid().GetHashCode();
            Request = CreateRequest(true, seed, "MainRoom", null);
            return Request;
        }
        internal BattleRequest CreateRequest(bool duel, int seed, string returnScene, string eventId)
        {
            var settings = new OrbitCameraSettings();
            return new BattleRequest(duel, seed, returnScene, eventId,
                World.HasView ? World.ViewAngles : settings.initialAngles,
                World.HasView ? World.ViewDistance : settings.initialDistance);
        }
        public BattleRequest AcquireBattle()
        {
            if (Request != null) return Request;
            // Explicit compatibility entry for the standalone prototype scene and existing world-event saves.
            if (World.ActiveEventId == null) World.Begin("prototype-direct", "WorldPrototype", Vector3.zero);
            return Request = CreateRequest(false, 1911, World.ReturnSceneName, World.ActiveEventId);
        }
        public void EndDuel() { if (Request?.IsDuelMode == true) Request = null; }
    }
}
