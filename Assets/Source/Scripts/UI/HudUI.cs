using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    public class HudUI : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("coinsText")] private TMP_Text _coinsText;
        [SerializeField, FormerlySerializedAs("levelText")] private TMP_Text _levelText;

        public TMP_Text CoinsText => _coinsText;
        public TMP_Text LevelText => _levelText;

        void OnEnable() { PlayerProfile.Changed += Refresh; Refresh(); }
        void OnDisable() { PlayerProfile.Changed -= Refresh; }

        void Refresh()
        {
            if (_coinsText) _coinsText.text = PlayerProfile.Coins.ToString();
            if (_levelText) _levelText.text = "Уровень " + PlayerProfile.Level;
        }
    }
}
