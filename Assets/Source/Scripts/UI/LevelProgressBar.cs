using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

namespace BallBlastClone
{
    public class LevelProgressBar : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("spawner")] private BoulderSpawner _spawner;
        [SerializeField, FormerlySerializedAs("fill")] private Image _fill;
        [SerializeField, FormerlySerializedAs("label")] private TMP_Text _label;
        [Tooltip("Скорость плавного изменения (доли полоски в секунду)")]
        [SerializeField, FormerlySerializedAs("smoothSpeed")] private float _smoothSpeed = 2f;
        [SerializeField, FormerlySerializedAs("fullColor")] private Color _fullColor = new Color(0.3f, 0.85f, 0.3f);
        [SerializeField, FormerlySerializedAs("lowColor")] private Color _lowColor = new Color(0.9f, 0.2f, 0.2f);

        private float _shown = 1f;

        void Awake()
        {
            if (!_spawner) _spawner = FindObjectOfType<BoulderSpawner>();
        }

        void Update()
        {
            if (!_spawner || !_fill) return;

            float target = _spawner.Remaining01;

            float speed = target > _shown ? _smoothSpeed * 4f : _smoothSpeed;
            _shown = Mathf.MoveTowards(_shown, target, speed * Time.unscaledDeltaTime);

            _fill.fillAmount = _shown;
            _fill.color = Color.Lerp(_lowColor, _fullColor, _shown);
            if (_label) _label.text = Boulder.Format(_spawner.RemainingHp);
        }
    }
}
