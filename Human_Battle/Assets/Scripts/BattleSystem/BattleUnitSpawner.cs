using System.Collections.Generic;
using System.Linq;
using Agents;
using Networking.Dtos;
using Units;
using UnityEngine;

namespace BattleSystem
{
    public class BattleUnitSpawner : MonoBehaviour
    {
        [SerializeField] private UnitDefinitionSO[] unitDefinitions;
        [SerializeField] private Transform unitsRoot;
        [SerializeField] private Transform[] teamASpawnPoints;
        [SerializeField] private Transform[] teamBSpawnPoints;

        private void Start()
        {
            BattleMatchData match = BattleSession.Consume();
            if (match == null)
            {
                Debug.LogWarning("매칭 정보가 없습니다. 로비의 결투 탭에서 매칭을 시작해주세요.", this);
                return;
            }
            if (!CanSpawn(match.PlayerUnits, teamASpawnPoints) || !CanSpawn(match.OpponentUnits, teamBSpawnPoints))
            {
                Debug.LogError("덱의 유닛 프리팹 또는 팀 스폰 포인트 설정을 확인해주세요.", this);
                return;
            }
            unitsRoot.gameObject.SetActive(false);
            SpawnTeam(match.PlayerUnits, teamASpawnPoints, Team.TeamA);
            SpawnTeam(match.OpponentUnits, teamBSpawnPoints, Team.TeamB);
            unitsRoot.gameObject.SetActive(true);
        }

        private bool CanSpawn(IReadOnlyList<BattleDeckUnitResponse> units, Transform[] points)
        {
            if (units.Count > points.Length) return false;
            foreach (BattleDeckUnitResponse unit in units)
            {
                UnitDefinitionSO definition = unitDefinitions.FirstOrDefault(definition => definition.Id == unit.UnitDefinitionId);
                if (definition == null || definition.Prefab == null || definition.Prefab.GetComponent<Unit>() == null) return false;
            }
            return true;
        }

        private void SpawnTeam(IReadOnlyList<BattleDeckUnitResponse> units, Transform[] points, Team team)
        {
            for (int i = 0; i < units.Count; i++)
            {
                UnitDefinitionSO definition = unitDefinitions.First(definition => definition.Id == units[i].UnitDefinitionId);
                GameObject unitObject = Instantiate(definition.Prefab, points[i].position, points[i].rotation, unitsRoot);
                unitObject.name = $"{team}_{definition.DisplayName}_{i + 1}";
                unitObject.GetComponent<Unit>().SetTeam(team);
            }
        }
    }
}
