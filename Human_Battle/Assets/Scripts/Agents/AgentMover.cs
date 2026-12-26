using KimLib.ModuleSystems;
using UnityEngine;
using UnityEngine.Serialization;
using Random = UnityEngine.Random;

namespace Agents
{
    public class AgentMover : MonoBehaviour, IMover, IModule
    {
        [SerializeField, Min(0f), FormerlySerializedAs("moveForce")] private float moveSpeed = 2f;
        private Rigidbody2D _rigidbody;
        private Vector2 _moveDir;

        public Vector2 MoveDir => _moveDir;

        public void Initialize(ModuleOwner owner)
        {
            _rigidbody = owner.GetComponent<Rigidbody2D>();
        }

        private void Start()
        {
            _moveDir = Random.insideUnitCircle.normalized;
        }

        public void SetMoveDirection(Vector2 moveDir) => _moveDir = moveDir.normalized;

        public void ApplyImpulse(Vector2 direction, float impulse)
        {
            _rigidbody.AddForce(direction.normalized * impulse, ForceMode2D.Impulse);
        }

        public void FixedUpdate()
        {
            Vector2 velocity = _rigidbody.linearVelocity;
            float speed = velocity.magnitude;
            if (speed > 0f) _moveDir = velocity / speed;
            if (speed >= moveSpeed) return;

            _rigidbody.AddForce(_moveDir * ((moveSpeed - speed) * _rigidbody.mass), ForceMode2D.Impulse);
        }
    }
}
