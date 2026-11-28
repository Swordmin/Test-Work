using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    [CreateAssetMenu(menuName = "BallBlast/Upgrade", fileName = "Upgrade_New")]
    public class UpgradeDefinition : ScriptableObject
    {
        [SerializeField, FormerlySerializedAs("id")] private string _id = "damage";
        [SerializeField, FormerlySerializedAs("displayName")] private string _displayName = "Урон";
        [SerializeField, FormerlySerializedAs("baseValue")] private float _baseValue = 1f;
        [SerializeField, FormerlySerializedAs("valuePerLevel")] private float _valuePerLevel = 0.5f;
        [SerializeField, FormerlySerializedAs("maxLevel")] private int _maxLevel = 50;
        [SerializeField, FormerlySerializedAs("baseCost")] private int _baseCost = 10;
        [SerializeField, FormerlySerializedAs("costGrowth")] private float _costGrowth = 1.25f;

        public string Id => _id;
        public string DisplayName => _displayName;
        public float BaseValue => _baseValue;
        public float ValuePerLevel => _valuePerLevel;
        public int MaxLevel => _maxLevel;
        public int BaseCost => _baseCost;
        public float CostGrowth => _costGrowth;

        public float GetValue(int level) => _baseValue + _valuePerLevel * level;
        public int GetCost(int level) => Mathf.RoundToInt(_baseCost * Mathf.Pow(_costGrowth, level));
    }
}
