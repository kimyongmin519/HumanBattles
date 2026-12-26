using Agents;
using Agents.FSM;

namespace Units.States
{
    public abstract class AbstractUnitState : AgentState
    {
        protected Unit _unit;
        protected AgentMover _mover;
        
        protected AbstractUnitState(Agent agent, int stateClipHash) : base(agent, stateClipHash)
        {
            _unit = _agent as  Unit;
            _mover = _agent.GetComponent<AgentMover>();
        }
        
    }
}