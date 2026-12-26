using UnityEngine;

using UnityEngine.Serialization;

namespace CombatSystem
{
    public enum SkillDamageType
    {
        Physical,
        Magical,
    }
    
    [CreateAssetMenu(fileName = "Skill data", menuName = "Combat/Skills/skill data", order = 0)]
    public class SkillDataSO : ScriptableObject
    {
        public int skillIndex;
        public string skillName;
        public float cooldown;
        public float skillRange = 1f;
        public SkillDamageType damageType;
        public float baseDamage;
        public float damageMultiplier = 1f;
        public bool useAttackDirection;
        public Vector2 attackDirection = Vector2.right;
        [Min(0f), FormerlySerializedAs("knockbackSpeed")] public float knockbackImpulse = 5f;
    }
}
