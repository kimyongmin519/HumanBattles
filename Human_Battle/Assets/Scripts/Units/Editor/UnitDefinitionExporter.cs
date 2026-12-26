using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Units.Editor
{
    public static class UnitDefinitionExporter
    {
        [Serializable]
        private class ExportFile
        {
            public List<ExportUnit> units = new List<ExportUnit>();
        }

        [Serializable]
        private class ExportUnit
        {
            public int id;
            public string name;
        }

        [MenuItem("Tools/Game Data/Export Unit Definitions")]
        public static void Export()
        {
            var definitions = AssetDatabase
                .FindAssets("t:UnitDefinitionSO", new[] { "Assets" })
                .Select(guid =>
                    AssetDatabase.LoadAssetAtPath<UnitDefinitionSO>(
                        AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(unit => unit.Id)
                .ToList();

            if (definitions.Count == 0)
            {
                Debug.LogError("내보낼 유닛 정의가 없습니다.");
                return;
            }

            var data = new ExportFile();
            var ids = new HashSet<int>();

            foreach (var definition in definitions)
            {
                string unitName = definition.DisplayName?.Trim();

                if (definition.Id <= 0
                    || string.IsNullOrWhiteSpace(unitName)
                    || unitName.Length > 50)
                {
                    Debug.LogError(
                        $"유닛 ID 또는 이름을 확인하세요: {definition.name}",
                        definition);
                    return;
                }

                if (!ids.Add(definition.Id))
                {
                    Debug.LogError(
                        $"중복된 유닛 ID입니다: {definition.Id}",
                        definition);
                    return;
                }

                data.units.Add(new ExportUnit
                {
                    id = definition.Id,
                    name = unitName
                });
            }

            string path = EditorUtility.SaveFilePanel(
                "서버용 유닛 정의 저장",
                "",
                "UnitDefinitions",
                "json");

            if (string.IsNullOrEmpty(path))
                return;

            File.WriteAllText(path, JsonUtility.ToJson(data, true));

            Debug.Log($"유닛 정의 {data.units.Count}개 내보내기 완료: {path}");
        }
    }
}