using System;
using UnityEngine;

namespace KimLib.AnimateSystem
{
    [CreateAssetMenu(fileName = "Anim param", menuName = "Lib/Animate/Anim param")]
    public class AnimParamSO : ScriptableObject
    {
        [field:SerializeField] public string ParamName { get; private set; }
        [field: SerializeField] public int ParamHash { get; private set; }

        private void OnValidate()
        {
            if (string.IsNullOrEmpty(ParamName))
                return;
            
            ParamHash = Animator.StringToHash(ParamName);
        }
    }
}
