using UnityEngine;
using YuanQi3D.Sessions;
namespace YuanQi3D.Battle
{
    // Compatibility API for direct scene entry and acceptance captures; state is owned by GameSession.
    public static class DuelModeSession
    {
        public static bool Active => GameSession.Shared.Request?.IsDuelMode == true;
        public static int Seed => GameSession.Shared.Request?.Seed ?? 0;
        public static void BeginNew()
        {
            var request = GameSession.Shared.BeginDuel();
            Debug.Log($"YHRS_DUEL_SEED {request.Seed}");
        }
        public static void End() => GameSession.Shared.EndDuel();
    }
}
