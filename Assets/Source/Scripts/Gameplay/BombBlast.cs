using UnityEngine;

namespace BallBlastClone
{
    public class BombBlast : MonoBehaviour
    {
        private const float Duration = 0.35f;

        private SpriteRenderer _sr;
        private Color _color;
        private float _diameter, _t;

        public static void Spawn(Vector2 position, float radius, Color color)
        {
            var go = new GameObject("BombBlast");
            go.transform.position = position;
            var blast = go.AddComponent<BombBlast>();

            blast._sr = go.AddComponent<SpriteRenderer>();
            blast._sr.sprite = UiKit.CircleSprite();
            blast._sr.sortingOrder = 100;
            blast._color = color;
            blast._diameter = radius * 2f;
            blast.Apply(0f);
        }

        void Update()
        {
            _t += Time.deltaTime / Duration;
            if (_t >= 1f) { Destroy(gameObject); return; }
            Apply(_t);
        }

        void Apply(float k)
        {
            float ease = 1f - (1f - k) * (1f - k);
            float worldSize = _sr.sprite.bounds.size.x;
            transform.localScale = Vector3.one * (_diameter / worldSize) * Mathf.Lerp(0.3f, 1f, ease);
            _sr.color = new Color(_color.r, _color.g, _color.b, 0.55f * (1f - k));
        }
    }
}
