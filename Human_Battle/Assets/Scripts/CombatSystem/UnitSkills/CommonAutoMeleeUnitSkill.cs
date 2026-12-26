using System.Collections;
using Agents;
using KimLib.AnimateSystem;
using UnityEngine;

namespace CombatSystem.UnitSkills
{
    public class CommonAutoMeleeUnitSkill : AbstractUnitSkill, IAutoUsedSkill
    {
        [SerializeField] private AnimParamSO skillParam;
        [SerializeField, Min(0f)] private float skillDuration = 1f;
        [SerializeField, Min(0f)] private float hitDelay;
        
        [Header("캐스터 관련")]
        [SerializeField] private OverlapCaster boundaryCaster;
        [SerializeField] private float castInterval;
        private float _currentTime;
        
        private AgentRenderer _renderer;
        private Coroutine _skillRoutine;

        public override void InitializeSkill(AgentSkillModule skillModule)
        {
            base.InitializeSkill(skillModule);
            _renderer = skillModule.Owner.GetModule<AgentRenderer>();
            Debug.Assert(_renderer != null, "CommonMeleeUnitSkill의 오너는 렌더러를 가지고 있어야합니다!");
            Debug.Assert(boundaryCaster != null, "CommonMeleeUnitSkill의 직렬화 필드가 비어있습니다!");
        }

        public override bool CanUseSkill(GameObject target = null)
        {
            return NormalizedCooldown >= 1f && !IsUsing
                        && boundaryCaster.IsCast;
        }

        public override void UseSkill(GameObject target = null)
        {
            if (IsUsing) return;

            base.UseSkill(target);
            if (!IsUsing) return;

            _renderer.PlayClip(skillParam.ParamHash);
            _skillRoutine = StartCoroutine(UseSkillRoutine());
        }

        public override void StopSkill()
        {
            if (_skillRoutine != null)
            {
                StopCoroutine(_skillRoutine);
                _skillRoutine = null;
            }

            base.StopSkill();
        }

        private IEnumerator UseSkillRoutine()
        {
            float delay = Mathf.Min(hitDelay, skillDuration);
            if (delay > 0f) yield return new WaitForSeconds(delay);

            HitTargets();
            yield return new WaitForSeconds(skillDuration - delay);
            _skillRoutine = null;
            StopSkill();
        }

        private void HitTargets()
        {
            Agent owner = (Agent)SkillModule.Owner;
            boundaryCaster.Cast(owner);
            foreach (Agent target in boundaryCaster.Targets)
                target.GetModule<AgentHitModule>()?.ReceiveHit(owner, SkillData);
        }

        public void UpdateSkill()
        {
            boundaryCaster.Cast((Agent)SkillModule.Owner);
        }
    }
}
