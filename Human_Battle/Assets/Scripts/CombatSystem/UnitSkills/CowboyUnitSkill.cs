using Agents;
using KimLib.AnimateSystem;
using UnityEngine;

namespace CombatSystem.UnitSkills
{
    public class CowboyUnitSkill : AbstractUnitSkill, IAutoUsedSkill
    {
        [SerializeField] private AnimParamSO skillParam;

        [Header("감지 및 발사 설정")]
        [SerializeField] private OverlapCaster boundaryCaster;
        [SerializeField] private Transform firePoint;
        [SerializeField] private BulletProjectile bulletPrefab;

        private Agent _owner;
        private AgentRenderer _renderer;
        private AgentTrigger _trigger;

        public override void InitializeSkill(AgentSkillModule skillModule)
        {
            base.InitializeSkill(skillModule);
            _owner = (Agent)skillModule.Owner;
            _renderer = _owner.GetModule<AgentRenderer>();
            _trigger = _owner.GetModule<AgentTrigger>();
            Debug.Assert(_renderer != null, "CowboyUnitSkill의 오너는 렌더러를 가지고 있어야합니다!");
            Debug.Assert(_trigger != null, "CowboyUnitSkill의 오너는 AgentTrigger를 가지고 있어야합니다!");
            Debug.Assert(boundaryCaster != null && firePoint != null && bulletPrefab != null,
                "CowboyUnitSkill의 직렬화 필드가 비어있습니다!");
        }

        public override bool CanUseSkill(GameObject target = null)
        {
            return NormalizedCooldown >= 1f && !IsUsing && boundaryCaster.IsCast;
        }

        public override void UseSkill(GameObject target = null)
        {
            if (IsUsing) return;

            base.UseSkill(target);
            if (!IsUsing) return;

            _trigger.OnAnimationTrigger += FireBullet;
            _trigger.OnAnimationEnd += StopSkill;
            _renderer.PlayClip(skillParam.ParamHash);
        }

        public override void StopSkill()
        {
            if (!IsUsing) return;

            _trigger.OnAnimationTrigger -= FireBullet;
            _trigger.OnAnimationEnd -= StopSkill;

            base.StopSkill();
        }

        private void FireBullet()
        {
            BulletProjectile bullet = Instantiate(bulletPrefab, firePoint.position, _owner.transform.rotation);
            bullet.Initialize(_owner, SkillData, _owner.transform.right);
        }

        public void UpdateSkill() => boundaryCaster.Cast(_owner);

        private void OnDisable() => StopSkill();
    }
}
