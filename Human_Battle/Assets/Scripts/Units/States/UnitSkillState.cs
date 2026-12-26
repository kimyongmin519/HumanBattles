using Agents;
using CombatSystem;

namespace Units.States
{
    public class UnitSkillState : AbstractUnitState
    {
        private readonly AgentSkillModule _skillModule;
        private bool _isSkillEnd;

        public UnitSkillState(Agent agent, int stateClipHash) : base(agent, stateClipHash)
        {
            _skillModule = agent.GetModule<AgentSkillModule>();
        }

        public override void Enter(float transitionDuration, int layerIndex = 0)
        {
            _isSkillEnd = false;
            _skillModule.OnCurrentSkillEnd += HandleSkillEnd;
        }

        public override void Update()
        {
            base.Update();
            if (_isSkillEnd)
                _unit.ChangeState(UnitStateEnum.IDLE, 0.1f);
        }

        public override void Exit()
        {
            _skillModule.OnCurrentSkillEnd -= HandleSkillEnd;
            base.Exit();
        }

        private void HandleSkillEnd() => _isSkillEnd = true;
    }
}
