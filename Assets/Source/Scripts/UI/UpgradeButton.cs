using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class UpgradeButton : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("upgrade")] private UpgradeDefinition _upgrade;
        [SerializeField, FormerlySerializedAs("button")] private Button _button;
        [SerializeField, FormerlySerializedAs("label")] private TMP_Text _label;

        void OnEnable()
        {
            _button.onClick.AddListener(OnClick);
            PlayerProfile.Changed += Refresh;
            Refresh();
        }

        void OnDisable()
        {
            _button.onClick.RemoveListener(OnClick);
            PlayerProfile.Changed -= Refresh;
        }

        void OnClick() { PlayerProfile.TryBuyUpgrade(_upgrade); }

        void Refresh()
        {
            int level = PlayerProfile.GetUpgradeLevel(_upgrade);
            bool maxed = level >= _upgrade.MaxLevel;
            int cost = _upgrade.GetCost(level);
            float value = _upgrade.GetValue(level);

            _label.text = maxed
                ? $"{_upgrade.DisplayName}\nMAX ({value:0.##})"
                : $"{_upgrade.DisplayName}  Ур.{level}\n{value:0.##} → {_upgrade.GetValue(level + 1):0.##}\n{cost} $";
            _button.interactable = !maxed && PlayerProfile.Coins >= cost;
        }
    }
}
