using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    public class WheelRotator : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("wheels")] private Transform[] _wheels;
        [Tooltip("Радиус колеса в мировых единицах. Используется, если не найден спрайт колеса или выключен автоматический радиус")]
        [SerializeField, FormerlySerializedAs("wheelRadius")] private float _wheelRadius = 0.3f;
        [Tooltip("Определять радиус каждого колеса по размеру его спрайта, чтобы колесо не проскальзывало")]
        [SerializeField] private bool _autoRadius = true;
        [Tooltip("Сдвиг пушки за кадр больше этого значения считается телепортом и колёса не крутит")]
        [SerializeField] private float _maxStep = 1f;

        private float[] _radii;
        private float _lastX;

        private void Start()
        {
            _lastX = transform.position.x;
            _radii = new float[_wheels != null ? _wheels.Length : 0];
            for (int i = 0; i < _radii.Length; i++)
                _radii[i] = ResolveRadius(_wheels[i]);
        }

        private float ResolveRadius(Transform wheel)
        {
            if (_autoRadius && wheel != null)
            {
                var sr = wheel.GetComponentInChildren<SpriteRenderer>();
                if (sr != null && sr.sprite != null)
                {
                    float radius = Mathf.Max(sr.bounds.extents.x, sr.bounds.extents.y);
                    if (radius > 0.01f) return radius;
                }
            }
            return _wheelRadius;
        }

        private void LateUpdate()
        {
            float x = transform.position.x;
            float dx = x - _lastX;
            _lastX = x;

            if (Time.timeScale <= 0f || Mathf.Abs(dx) < 0.00001f || Mathf.Abs(dx) > _maxStep) return;
            if (_wheels == null) return;

            for (int i = 0; i < _wheels.Length; i++)
            {
                Transform wheel = _wheels[i];
                if (wheel == null) continue;

                float radius = Mathf.Max(0.01f, _radii[i]);
                float mirror = Mathf.Sign(wheel.lossyScale.x * wheel.lossyScale.y);
                float angle = -dx / radius * Mathf.Rad2Deg * mirror;
                wheel.Rotate(0f, 0f, angle, Space.Self);
            }
        }
    }
}
