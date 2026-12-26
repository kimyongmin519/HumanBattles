using System.Collections.Generic;
using Agents;
using UnityEngine;

namespace CombatSystem
{
    public class BulletProjectile : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float speed = 20f;
        [SerializeField, Min(0.01f)] private float lifetime = 2f;
        [SerializeField, Min(0.01f)] private float hitRadius = 0.05f;
        [SerializeField] private ContactFilter2D contactFilter;

        private readonly List<RaycastHit2D> _hits = new(8);
        private Agent _owner;
        private SkillDataSO _skillData;
        private Vector2 _direction;

        public void Initialize(Agent owner, SkillDataSO skillData, Vector2 direction)
        {
            _owner = owner;
            _skillData = skillData;
            _direction = direction.normalized;
            Destroy(gameObject, lifetime);
        }

        private void FixedUpdate()
        {
            if (_owner == null)
            {
                Destroy(gameObject);
                return;
            }

            Vector2 position = transform.position;
            float distance = speed * Time.fixedDeltaTime;
            int count = Physics2D.CircleCast(position, hitRadius, _direction, contactFilter, _hits, distance);
            Agent nearestTarget = null;
            float nearestDistance = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                Agent target = _hits[i].collider.GetComponentInParent<Agent>();
                if (!_owner.IsEnemy(target) || _hits[i].distance >= nearestDistance) continue;

                nearestTarget = target;
                nearestDistance = _hits[i].distance;
            }

            if (nearestTarget != null)
            {
                transform.position += (Vector3)(_direction * nearestDistance);
                nearestTarget.GetModule<AgentHitModule>()?.ReceiveHit(_owner, _skillData);
                Destroy(gameObject);
                return;
            }

            transform.position += (Vector3)(_direction * distance);
        }
    }
}
