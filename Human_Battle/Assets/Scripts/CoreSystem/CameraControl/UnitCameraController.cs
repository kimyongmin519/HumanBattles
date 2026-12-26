using Units;
using Unity.Cinemachine;
using UnityEngine;

namespace CoreSystem.CameraControl
{
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(CinemachineTargetGroup))]
    public class UnitCameraController : MonoBehaviour
    {
        private CinemachineTargetGroup _targetGroup;

        private void Awake() => _targetGroup = GetComponent<CinemachineTargetGroup>();

        private void OnEnable()
        {
            Unit.OnEnabled += AddUnit;
            Unit.OnDisabled += RemoveUnit;
            foreach (Unit unit in FindObjectsByType<Unit>())
            {
                if (unit.enabled) AddUnit(unit);
            }
        }

        private void OnDisable()
        {
            Unit.OnEnabled -= AddUnit;
            Unit.OnDisabled -= RemoveUnit;
            _targetGroup.Targets.Clear();
        }

        private void AddUnit(Unit unit)
        {
            if (_targetGroup.FindMember(unit.transform) >= 0) return;
            _targetGroup.AddMember(unit.transform, 1f, 0f);
        }

        private void RemoveUnit(Unit unit) => _targetGroup.RemoveMember(unit.transform);

        private void LateUpdate()
        {
            _targetGroup.DoUpdate();
            // GroupCenter는 경계 구의 중심을 사용하므로 사각형의 중심으로 보정한다.
            _targetGroup.transform.position = _targetGroup.BoundingBox.center;
        }
    }
}
