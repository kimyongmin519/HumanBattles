using KimLib.AnimateSystem;
using KimLib.ModuleSystems;
using UnityEngine;

namespace Agents
{
    public class AgentRenderer : MonoBehaviour, IModule, IRenderer
    {
        public Animator Animator { get; private set; }
        protected ModuleOwner _owner;
        
        
        public virtual void Initialize(ModuleOwner owner)
        {
            _owner = owner;
            Animator = GetComponent<Animator>();
        }

        public virtual void PlayClip(int clipHash)
        {
            Animator.Play(clipHash);
        }
    }
}
