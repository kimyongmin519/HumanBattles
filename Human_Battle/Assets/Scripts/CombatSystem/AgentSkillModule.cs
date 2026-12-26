using System;
using System.Collections.Generic;
using System.Linq;
using KimLib.ModuleSystems;
using UnityEngine;

namespace CombatSystem
{
    public class AgentSkillModule : MonoBehaviour, IModule
    {
        public ModuleOwner Owner { get; private set; }
        public event Action OnCurrentSkillEnd;
        protected bool _canStartSkill = true;

        protected Dictionary<int, ISkill> _skillDict = new();
        private ISkill _currentSkill;
        protected ISkill CurrentSkill => _currentSkill;
        public bool IsUsingSkill => _currentSkill is { IsUsing: true };
        
        public virtual void Initialize(ModuleOwner owner)
        {
            Owner = owner;

            _skillDict = GetComponentsInChildren<ISkill>()
                .ToDictionary(skill => skill.SkillData.skillIndex);

            foreach (ISkill skill in _skillDict.Values)
                skill.InitializeSkill(this);
        }

        public bool CanUseSkill(int skillIndex, GameObject target = null)
        {
            return _skillDict.TryGetValue(skillIndex, out ISkill skill)
                   && _canStartSkill && !IsUsingSkill && skill.CanUseSkill(target);
        }
        
        public bool CanUseAnySkill(GameObject target = null)
        {
            foreach (int skillIndex in _skillDict.Keys)
            {
                if (CanUseSkill(skillIndex, target)) return true;
            }

            return false;
        }

        public bool TryUseSkill(int skillIndex, GameObject target = null)
        {
            if (!CanUseSkill(skillIndex, target)) return false;
            
            ISkill skill = _skillDict[skillIndex];
            
            ClearCurrentSkill();
            _currentSkill = skill;
            skill.OnSkillEnd += InvokeCurrentSkillEnd;
            skill.UseSkill(target);

            if (skill.IsUsing) return true;

            ClearCurrentSkill();
            return false;
        }

        public bool TryUseAnySkill(GameObject target = null)
        {
            foreach (int skillIndex in _skillDict.Keys)
            {
                if (TryUseSkill(skillIndex, target)) return true;
            }

            return false;
        }

        private void Update()
        {
            UpdateAutoSkills();
        }

        private void UpdateAutoSkills()
        {
            foreach (ISkill skill in _skillDict.Values)
            {
                if (skill is IAutoUsedSkill autoSkill)
                    autoSkill.UpdateSkill();
            }
        }

        public void StopSkillIfNotFinished()
        {
            if (IsUsingSkill)
            {
                _currentSkill.StopSkill();
                return;
            }

            ClearCurrentSkill();
        }
        
        private void InvokeCurrentSkillEnd()
        {
            ClearCurrentSkill();
            OnCurrentSkillEnd?.Invoke();
        }

        private void ClearCurrentSkill()
        {
            if (_currentSkill == null) return;

            _currentSkill.OnSkillEnd -= InvokeCurrentSkillEnd;
            _currentSkill = null;
        }
    }
}
