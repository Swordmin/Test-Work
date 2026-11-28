using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    public enum RunUpgradeType
    {
        FireRate,
        Damage,
        InvulnerabilityTime,
        MoveSpeed,
        ProjectileSize
    }

    [Serializable]
    public class RunUpgradeEntry
    {
        [SerializeField, FormerlySerializedAs("type")] private RunUpgradeType _type;
        [SerializeField, FormerlySerializedAs("displayName")] private string _displayName = "Улучшение";
        [Tooltip("Короткое пояснение под значением, например «к урону снарядов»")]
        [SerializeField, FormerlySerializedAs("description")] private string _description = "";
        [Tooltip("Прирост за один уровень. Для процентных улучшений — доля (0.1 = +10%), для урона — число (0.5 = +0.5 урона), для неуязвимости — секунды")]
        [SerializeField, FormerlySerializedAs("valuePerLevel")] private float _valuePerLevel = 0.1f;
        [SerializeField, FormerlySerializedAs("maxLevel")] private int _maxLevel = 10;
        [Tooltip("Цена первого уровня")]
        [SerializeField, FormerlySerializedAs("baseCost")] private int _baseCost = 20;
        [Tooltip("Во сколько раз растёт цена с каждым уровнем")]
        [SerializeField, FormerlySerializedAs("costGrowth")] private float _costGrowth = 1.3f;
        [Tooltip("Цвет полоски на карточке")]
        [SerializeField, FormerlySerializedAs("color")] private Color _color = Color.white;

        public RunUpgradeType Type => _type;
        public string DisplayName => _displayName;
        public string Description => _description;
        public float ValuePerLevel => _valuePerLevel;
        public int MaxLevel => _maxLevel;
        public int BaseCost => _baseCost;
        public float CostGrowth => _costGrowth;
        public Color Color => _color;

        public bool IsFlat => _type == RunUpgradeType.Damage;
        public bool IsPercent => _type != RunUpgradeType.InvulnerabilityTime && !IsFlat;

        public int GetCost(int level) => Mathf.RoundToInt(_baseCost * Mathf.Pow(_costGrowth, level));

        public float GetBonus(int level) => _valuePerLevel * level;

        public string FormatBonus(int level)
        {
            float b = GetBonus(level);
            if (IsFlat) return "+" + b.ToString("0.##");
            return IsPercent ? "+" + Mathf.RoundToInt(b * 100f) + "%" : "+" + b.ToString("0.##") + " с";
        }

        public static List<RunUpgradeEntry> CreateDefaults()
        {
            return new List<RunUpgradeEntry>
            {
                new RunUpgradeEntry
                {
                    _type = RunUpgradeType.FireRate, _displayName = "Скорострельность", _description = "к скорости стрельбы",
                    _valuePerLevel = 0.10f, _maxLevel = 10, _baseCost = 20, _costGrowth = 1.3f, _color = new Color(1f, 0.6f, 0.2f)
                },
                new RunUpgradeEntry
                {
                    _type = RunUpgradeType.Damage, _displayName = "Урон", _description = "к урону снарядов",
                    _valuePerLevel = 0.5f, _maxLevel = 10, _baseCost = 40, _costGrowth = 1.5f, _color = new Color(0.95f, 0.3f, 0.3f)
                },
                new RunUpgradeEntry
                {
                    _type = RunUpgradeType.InvulnerabilityTime, _displayName = "Неуязвимость", _description = "к времени неуязвимости после удара",
                    _valuePerLevel = 0.25f, _maxLevel = 8, _baseCost = 25, _costGrowth = 1.35f, _color = new Color(0.35f, 0.75f, 1f)
                },
                new RunUpgradeEntry
                {
                    _type = RunUpgradeType.MoveSpeed, _displayName = "Скорость", _description = "к скорости движения пушки",
                    _valuePerLevel = 0.08f, _maxLevel = 8, _baseCost = 15, _costGrowth = 1.3f, _color = new Color(0.4f, 0.9f, 0.5f)
                },
                new RunUpgradeEntry
                {
                    _type = RunUpgradeType.ProjectileSize, _displayName = "Размер снарядов", _description = "к размеру снарядов",
                    _valuePerLevel = 0.10f, _maxLevel = 8, _baseCost = 20, _costGrowth = 1.3f, _color = new Color(0.75f, 0.5f, 1f)
                },
            };
        }
    }
}
