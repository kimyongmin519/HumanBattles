using Unity.Scripting.LifecycleManagement;
﻿using Networking.Dtos;
using UnityEngine;

namespace Networking
{
    [NoAutoStaticsCleanup]
    public static class Session
    {
        public static UserResponse CurrentUser { get; set; }
        
        public static void Clear()
        {
            if (ApiClient.Instance != null) ApiClient.Instance.ClearToken();
            CurrentUser = null;
        }
        
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CurrentUser = null;
        }
    }
}
