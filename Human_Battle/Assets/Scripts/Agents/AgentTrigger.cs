using System;
using KimLib.ModuleSystems;
using UnityEngine;

namespace Agents
{
    public class AgentTrigger : MonoBehaviour, IModule
    {
        public ModuleOwner Owner { get; private set; }
        public event Action OnAnimationTrigger;
        public event Action OnAnimationEnd;

        public void Initialize(ModuleOwner owner) => Owner = owner;

        public void AnimationTrigger() => OnAnimationTrigger?.Invoke();
        public void AnimationEnd() => OnAnimationEnd?.Invoke();
    }
}
