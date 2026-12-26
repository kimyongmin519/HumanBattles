using Agents;
using CombatSystem;

namespace Units.States
{
    public class UnitIdleState : AbstractUnitState
    {
        private readonly AgentSkillModule _skillModule;

        public UnitIdleState(Agent agent, int stateClipHash) : base(agent, stateClipHash)
        {
            _skillModule = agent.GetModule<AgentSkillModule>();
        }

        public override void Update()
        {
            if (_skillModule == null) return;

            var target = _unit.Target != null ? _unit.Target.gameObject : null;
            if (!_skillModule.TryUseAnySkill(target)) return;

            _unit.ChangeState(UnitStateEnum.SKILL);
        }
    }
}
