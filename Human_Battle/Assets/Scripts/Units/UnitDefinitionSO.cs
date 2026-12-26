using UnityEngine;

namespace Units
{
    [CreateAssetMenu(fileName = "UnitDefinition", menuName = "Units/Unit Definition")]
    public class UnitDefinitionSO : ScriptableObject
    {
        [SerializeField] private int id;
        [SerializeField] private string displayName;
        [SerializeField] private GameObject prefab;
        [SerializeField] private Sprite icon;

        public int Id => id;
        public string DisplayName => displayName;
        public GameObject Prefab => prefab;
        public Sprite Icon => icon;
    }
}