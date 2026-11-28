using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class ProjectileSelectButton : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("projectile")] private ProjectileData _projectile;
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

        void OnClick()
        {
            if (!PlayerProfile.IsUnlocked(_projectile) && !PlayerProfile.TryUnlock(_projectile)) return;
            PlayerProfile.Select(_projectile);
        }

        void Refresh()
        {
            bool unlocked = PlayerProfile.IsUnlocked(_projectile);
            bool selected = PlayerProfile.SelectedProjectileId == _projectile.Id;

            _label.text = selected ? $"{_projectile.DisplayName}\n[выбрано]"
                       : unlocked ? _projectile.DisplayName
                       : $"{_projectile.DisplayName}\n{_projectile.UnlockCost} $";
            _button.interactable = unlocked ? !selected : PlayerProfile.Coins >= _projectile.UnlockCost;
        }
    }
}
