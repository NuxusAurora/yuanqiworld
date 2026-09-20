using System.Collections.Generic;
using UnityEngine;

namespace YuanQi3D.World
{
    public enum BattleReturnResult { None, Victory, Defeat, Aborted }

    public readonly struct WorldReturnPoint
    {
        public WorldReturnPoint(string eventId, string sceneName, Vector3 position, BattleReturnResult result)
        {
            EventId = eventId;
            SceneName = sceneName;
            Position = position;
            Result = result;
        }

        public string EventId { get; }
        public string SceneName { get; }
        public Vector3 Position { get; }
        public BattleReturnResult Result { get; }
    }

    /// <summary>In-memory bridge for one world event and its battle return.</summary>
    public sealed class WorldBattleSession
    {
        private readonly HashSet<string> completedEvents = new HashSet<string>();
        private string activeEventId;
        private string worldSceneName;
        private Vector3 worldPosition;
        private BattleReturnResult result;

        public static WorldBattleSession Shared { get; private set; } = new WorldBattleSession();
        public static void StartNewGame() => Shared = new WorldBattleSession();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnApplicationStart() => StartNewGame();

        public string ActiveEventId => activeEventId;
        public string ReturnSceneName => worldSceneName;
        public bool HasView { get; private set; }
        public Vector2 ViewAngles { get; private set; }
        public float ViewDistance { get; private set; }
        public void RememberView(Vector2 angles, float distance)
        {
            HasView = true;
            ViewAngles = angles;
            ViewDistance = distance;
        }
        public bool IsCompleted(string eventId) => completedEvents.Contains(eventId);

        public bool Begin(string eventId, string sceneName, Vector3 position)
        {
            if (string.IsNullOrWhiteSpace(eventId) || string.IsNullOrWhiteSpace(sceneName) ||
                activeEventId != null || completedEvents.Contains(eventId))
                return false;

            activeEventId = eventId;
            worldSceneName = sceneName;
            worldPosition = position;
            result = BattleReturnResult.None;
            return true;
        }

        public bool Complete(string eventId, BattleReturnResult outcome)
        {
            if (activeEventId == null || activeEventId != eventId || result != BattleReturnResult.None ||
                (outcome != BattleReturnResult.Victory && outcome != BattleReturnResult.Defeat))
                return false;
            result = outcome;
            if (outcome == BattleReturnResult.Victory)
                completedEvents.Add(eventId);
            return true;
        }

        public bool Abort(string eventId)
        {
            if (activeEventId == null || activeEventId != eventId || result != BattleReturnResult.None)
                return false;
            result = BattleReturnResult.Aborted;
            return true;
        }

        public bool TryTakeReturn(out WorldReturnPoint point)
        {
            if (activeEventId == null || result == BattleReturnResult.None)
            {
                point = default;
                return false;
            }

            point = new WorldReturnPoint(activeEventId, worldSceneName, worldPosition, result);
            activeEventId = null;
            worldSceneName = null;
            result = BattleReturnResult.None;
            return true;
        }
    }
}
