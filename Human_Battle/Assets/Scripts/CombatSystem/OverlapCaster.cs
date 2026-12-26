using System;
using System.Collections.Generic;
using Agents;
using UnityEngine;
using UnityEngine.Serialization;

namespace CombatSystem
{
    public enum CastType
    {
        Box, 
        Circle,
    }
    
    public class OverlapCaster : MonoBehaviour
    {
        [Header("감지 범위 설정")]
        [SerializeField] private bool drawGizmos = true;
        [SerializeField] private CastType castType;
        [SerializeField] private Vector2 boxSize = Vector2.one;
        [SerializeField] private float circleRadius = 1f;

        [Header("감지 대상 저장 설정")]
        [SerializeField, FormerlySerializedAs("maxCastNumber")] private int initialCapacity = 8;
        [SerializeField] private ContactFilter2D contactFilter;
        private List<Collider2D> _targetCols;
        private readonly List<Agent> _targets = new();

        public event Action OnCastSuccess;

        public bool IsCast => _targets.Count > 0;
        public IReadOnlyList<Agent> Targets => _targets;

        private void Awake()
        {
            _targetCols = new List<Collider2D>(initialCapacity);
        }

        public virtual void Cast(Agent owner)
        {
            _targets.Clear();
            int cnt = castType switch
            {
                CastType.Box => Physics2D.OverlapBox(transform.position, boxSize, 0, contactFilter, _targetCols),
                CastType.Circle => Physics2D.OverlapCircle(transform.position, circleRadius, contactFilter,
                    _targetCols),
                _ => 0
            };
            
            for (int i = 0; i < cnt; i++)
            {
                Agent target = _targetCols[i].GetComponentInParent<Agent>();
                if (!owner.IsEnemy(target) || _targets.Contains(target)) continue;
                _targets.Add(target);
            }

            if (IsCast) OnCastSuccess?.Invoke();
        }
        
        private void OnDrawGizmos()
        {
            if (drawGizmos)
            {
                switch (castType)
                {
                    case CastType.Box:
                        Gizmos.color = Color.green;
                        Gizmos.DrawWireCube(transform.position, boxSize);
                        break;
                    case  CastType.Circle:
                        Gizmos.color = Color.green;
                        Gizmos.DrawWireSphere(transform.position, circleRadius);
                        break;
                }
            }
        }
    }
}
