using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace BattleSystem
{
    [NoAutoStaticsCleanup]
    public static class BattleSession
    {
        public static BattleMatchData Current { get; private set; }

        public static void Set(BattleMatchData match) => Current = match;
        public static void Clear() => Current = null;

        public static BattleMatchData Consume()
        {
            BattleMatchData match = Current;
            Current = null;
            return match;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();
    }
}
