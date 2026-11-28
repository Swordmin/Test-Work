using System;
using System.Collections.Generic;
using UnityEngine;

namespace BallBlastClone
{
    [Serializable]
    public class SaveData
    {
        public int coins;
        public int level = 1;
        public int bestWave = 1;
        public string selectedProjectile = "cannonball";
        public List<string> unlockedProjectiles = new List<string> { "cannonball" };
        public List<string> upgradeIds = new List<string>();
        public List<int> upgradeLevels = new List<int>();
    }

    public static class PlayerProfile
    {
        private const string Key = "ballblast_clone_save";
        private static SaveData _data;
        private static int _runCoins;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { _data = null; Changed = null; _runCoins = 0; }

        static SaveData Data
        {
            get { if (_data == null) Load(); return _data; }
        }

        static void Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            _data = string.IsNullOrEmpty(json) ? new SaveData() : JsonUtility.FromJson<SaveData>(json);
            if (_data == null) _data = new SaveData();
        }

        public static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            PlayerPrefs.DeleteKey(Key);
            _data = new SaveData();
            _runCoins = 0;
            Changed?.Invoke();
        }

        public static void StartNewRun(bool resetCoins)
        {
            Data.level = 1;
            if (resetCoins) Data.coins = 0;
            _runCoins = 0;
            Save();
            Changed?.Invoke();
        }

        public static int RunCoinsEarned => _runCoins;

        public static void ResetRunStats() { _runCoins = 0; }

        public static int BestWave => Mathf.Max(Data.bestWave, 1);

        public static void RegisterWave(int wave)
        {
            if (wave > Data.bestWave) Data.bestWave = wave;
        }

        public static int Coins => Data.coins;

        public static int Level
        {
            get => Data.level;
            set { Data.level = Mathf.Max(1, value); Changed?.Invoke(); }
        }

        public static void AddCoins(int amount)
        {
            Data.coins += amount;
            if (amount > 0) _runCoins += amount;
            Changed?.Invoke();
        }

        public static bool TrySpend(int amount)
        {
            if (Data.coins < amount) return false;
            Data.coins -= amount;
            Changed?.Invoke();
            return true;
        }

        public static int GetUpgradeLevel(UpgradeDefinition def)
        {
            int i = Data.upgradeIds.IndexOf(def.Id);
            return i < 0 ? 0 : Data.upgradeLevels[i];
        }

        public static float GetUpgradeValue(UpgradeDefinition def)
            => def.GetValue(GetUpgradeLevel(def));

        public static bool TryBuyUpgrade(UpgradeDefinition def)
        {
            int level = GetUpgradeLevel(def);
            if (level >= def.MaxLevel) return false;
            if (!TrySpend(def.GetCost(level))) return false;

            int i = Data.upgradeIds.IndexOf(def.Id);
            if (i < 0) { Data.upgradeIds.Add(def.Id); Data.upgradeLevels.Add(level + 1); }
            else Data.upgradeLevels[i] = level + 1;

            Save();
            Changed?.Invoke();
            return true;
        }

        public static string SelectedProjectileId => Data.selectedProjectile;

        public static bool IsUnlocked(ProjectileData p) => Data.unlockedProjectiles.Contains(p.Id);

        public static bool TryUnlock(ProjectileData p)
        {
            if (IsUnlocked(p)) return true;
            if (!TrySpend(p.UnlockCost)) return false;
            Data.unlockedProjectiles.Add(p.Id);
            Save();
            Changed?.Invoke();
            return true;
        }

        public static void Select(ProjectileData p)
        {
            if (!IsUnlocked(p)) return;
            Data.selectedProjectile = p.Id;
            Save();
            Changed?.Invoke();
        }
    }
}
