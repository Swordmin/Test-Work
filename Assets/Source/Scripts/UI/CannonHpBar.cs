using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class CannonHpBar : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("health")] private CannonHealth _health;
        [SerializeField, FormerlySerializedAs("fill")] private Image _fill;
        [SerializeField, FormerlySerializedAs("label")] private TMP_Text _label;
        [SerializeField, FormerlySerializedAs("smoothSpeed")] private float _smoothSpeed = 3f;
        [SerializeField, FormerlySerializedAs("fullColor")] private Color _fullColor = new Color(0.3f, 0.85f, 0.3f);
        [SerializeField, FormerlySerializedAs("lowColor")] private Color _lowColor = new Color(0.9f, 0.2f, 0.2f);

        private float _shown = 1f;

        void Awake()
        {
            if (!_health) _health = FindObjectOfType<CannonHealth>();
        }

        void Update()
        {
            if (!_health || !_fill) return;

            float target = _health.MaxHp > 0f ? _health.CurrentHp / _health.MaxHp : 1f;
            _shown = Mathf.MoveTowards(_shown, target, _smoothSpeed * Time.unscaledDeltaTime);

            _fill.fillAmount = _shown;
            _fill.color = Color.Lerp(_lowColor, _fullColor, _shown);
            if (_label)
                _label.text = Mathf.CeilToInt(_health.CurrentHp) + " / " + Mathf.CeilToInt(_health.MaxHp);
        }
    }
}
