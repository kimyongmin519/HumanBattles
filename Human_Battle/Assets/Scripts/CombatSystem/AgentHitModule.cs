using System;
using Agents;
using KimLib.CoreLibrary;
using KimLib.ModuleSystems;
using UnityEngine;

namespace CombatSystem
{
    public class AgentHitModule : MonoBehaviour, IModule
    {
        [SerializeField] private FeedbackPlayer hitFeedback;

        public event Action<Agent> OnHit;
        private Agent _owner;
        private HealthModule _health;
        private AgentMover _mover;

        public void Initialize(ModuleOwner owner)
        {
            _owner = (Agent)owner;
            _health = owner.GetModule<HealthModule>();
            _mover = owner.GetModule<AgentMover>();
        }

        public void ReceiveHit(Agent attacker, SkillDataSO skillData)
        {
            if (!_owner.IsEnemy(attacker)) return;
            if (!_health.TakeDamage(skillData.baseDamage * skillData.damageMultiplier)) return;

            Vector2 direction = skillData.useAttackDirection
                ? attacker.transform.TransformDirection(skillData.attackDirection)
                : _owner.transform.position - attacker.transform.position;
            _mover.ApplyImpulse(direction, skillData.knockbackImpulse);
            hitFeedback?.PlayAllFeedbacks();
            OnHit?.Invoke(attacker);
        }
    }
}
