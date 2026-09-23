using System;
using UnityEngine;

namespace YuanQi3D.Battle
{
    public static class DuelModeSession
    {
        public static bool Active { get; private set; }
        public static int Seed { get; private set; }

        public static void BeginNew()
        {
            Seed = Guid.NewGuid().GetHashCode();
            Active = true;
            Debug.Log($"YHRS_DUEL_SEED {Seed}");
        }

        public static void End() => Active = false;
    }
}
