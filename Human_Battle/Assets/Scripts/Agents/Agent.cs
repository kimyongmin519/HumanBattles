using KimLib.ModuleSystems;
using CombatSystem;
using UnityEngine;

namespace Agents
{
    public abstract class Agent : ModuleOwner
    {
        [SerializeField] private Team team;
        public Team Team => team;
        public void SetTeam(Team team) => this.team = team;

        protected AgentMover _mover;
        private HealthModule _health;

        public bool IsEnemy(Agent target) => target != null && target != this && team != target.team;

        protected override void InitializeModules()
        {
            base.InitializeModules();
            
            _mover = GetModule<AgentMover>();
            _health = GetModule<HealthModule>();
            if (_health != null) _health.OnDeath += HandleDeath;
        }

        private void HandleDeath() => Destroy(gameObject);

        protected virtual void OnDestroy()
        {
            if (_health != null) _health.OnDeath -= HandleDeath;
        }
    }
}
