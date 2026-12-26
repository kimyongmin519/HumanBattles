using Agents;
using Agents.FSM;
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Units
{
    [NoAutoStaticsCleanup]
    public class Unit : Agent
    {
        public static event Action<Unit> OnEnabled;
        public static event Action<Unit> OnDisabled;

        [Header("타겟 감지 설정")]
        [SerializeField] private ContactFilter2D contactFilter;
        [SerializeField] private float targetDetectionInterval;

        [Header("FSM")]
        [SerializeField] private StateListSO stateList;
        public Transform Target { get; private set; }
        
        private readonly List<Collider2D> _colliders = new(25);
        private float _currentTime;

        private StateMachine _stateMachine;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetEvents()
        {
            OnEnabled = null;
            OnDisabled = null;
        }

        private void OnEnable() => OnEnabled?.Invoke(this);
        private void OnDisable() => OnDisabled?.Invoke(this);

        protected override void InitializeModules()
        {
            base.InitializeModules();
            _stateMachine = new StateMachine(this, stateList.states);
        }

        private void Start() => ChangeState(UnitStateEnum.IDLE);

        public void ChangeState(UnitStateEnum state, float transitionTime = 0.2f)
        {
            _stateMachine.ChangeState((int)state, transitionTime);
        }

        public void Update()
        {
            _currentTime += Time.deltaTime;
            if (_currentTime > targetDetectionInterval)
            {
                _currentTime = 0;
                Target = GetClosetTarget();
            }

            RotateToTarget();
            _stateMachine.UpdateMachine();
        }

        private void RotateToTarget()
        {
            if (Target == null) return;
            
            Vector2 dir = (Target.position - transform.position).normalized;
            Vector2 up = Vector2.up;    
            
            float crossProduct = (up.x  * dir.y) - (up.y * dir.x);
            
            if (crossProduct > 0)
            {
                transform.rotation = Quaternion.Euler(0,180,0);
            }
            else if (crossProduct < 0)
            {
                transform.rotation = Quaternion.Euler(0, 0, 0);
            }
            
        }

        private Transform GetClosetTarget()
        {
            Transform target = null;
            Vector2 position = transform.position;
            float nearestDistance = float.PositiveInfinity;
            int count = Physics2D.OverlapCircle(position, 999f, contactFilter, _colliders);
            for (int i = 0; i < count; i++)
            {
                Collider2D collider = _colliders[i];
                Agent agent = collider.GetComponentInParent<Agent>();
                if (!IsEnemy(agent)) continue;

                float distance = ((Vector2)agent.transform.position - position).sqrMagnitude;
                if (distance >= nearestDistance) continue;

                target = agent.transform;
                nearestDistance = distance;
            }

            return target;
        }
    }
}
