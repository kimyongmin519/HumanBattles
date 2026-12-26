using System;
using UnityEngine;

namespace CombatSystem.UnitSkills
{
    public abstract class AbstractUnitSkill : MonoBehaviour, ISkill
    {
        [SerializeField] private SkillDataSO skillData;

        public event Action OnSkillEnd;
        public SkillDataSO SkillData => skillData;
        public bool IsUsing { get; private set; }
        public float NormalizedCooldown => skillData.cooldown <= 0f
            ? 1f
            : Mathf.Clamp01((Time.time - _lastUseTime) / skillData.cooldown);

        protected AgentSkillModule SkillModule { get; private set; }
        private float _lastUseTime = float.NegativeInfinity;

        public virtual void InitializeSkill(AgentSkillModule skillModule)
        {
            SkillModule = skillModule;
        }

        public virtual bool CanUseSkill(GameObject target = null)
        {
            if (IsUsing || NormalizedCooldown < 1f || target == null) return false;

            return Vector2.Distance(SkillModule.Owner.transform.position, target.transform.position) <= skillData.skillRange;
        }

        public virtual void UseSkill(GameObject target = null)
        {
            if (!CanUseSkill(target)) return;

            IsUsing = true;
            _lastUseTime = Time.time;
        }

        public virtual void StopSkill()
        {
            if (!IsUsing) return;

            IsUsing = false;
            OnSkillEnd?.Invoke();
        }
    }
}
