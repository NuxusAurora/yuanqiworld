using UnityEngine;
namespace YuanQi3D.UI
{
    public readonly struct BattleHudSnapshot
    {
        public string Stats { get; }
        public string Roster { get; }
        public string Message { get; }
        public string Target { get; }
        public string Hint { get; }
        public Vector2 Reticle { get; }
        public BattleHudSnapshot(string stats, string roster, string message, string target, string hint, Vector2 reticle)
        { Stats = stats; Roster = roster; Message = message; Target = target; Hint = hint; Reticle = reticle; }
    }
}
