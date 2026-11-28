using UnityEngine;
using UnityEngine.Serialization;

namespace BallBlastClone
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class Coin : MonoBehaviour
    {
        [SerializeField, FormerlySerializedAs("magnetSpeed")] private float _magnetSpeed = 12f;
        [SerializeField, FormerlySerializedAs("lifetime")] private float _lifetime = 10f;

        public static int Alive { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Alive = 0; _cachedCannon = null; _attractAll = false; }

        private static bool _attractAll;

        public static void SetAttractAll(bool on)
        {
            _attractAll = on;
        }

        private Rigidbody2D _body;
        private int _value = 1;
        private bool _collected;

        void Awake() { _body = GetComponent<Rigidbody2D>(); Alive++; }
        void OnDestroy() { Alive--; }
        void Start() { Destroy(gameObject, _lifetime); }

        public void Init(int coinValue, Vector2 impulse)
        {
            _value = coinValue;
            _body.AddForce(impulse, ForceMode2D.Impulse);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            var cannon = FindCannon();
            if (cannon == null) return;

            if (_flying || _attractAll)
            {
                FlyToCannon(cannon);
                return;
            }

            float radius = cannon.MagnetRadius;
            if (radius <= 0f) return;

            Vector3 target = cannon.transform.position;
            if ((target - transform.position).sqrMagnitude <= radius * radius)
            {
                _body.gravityScale = 0f;
                transform.position = Vector3.MoveTowards(transform.position, target, _magnetSpeed * Time.deltaTime);
            }
        }

        private bool _flying;
        private float _flyStartTime;

        void FlyToCannon(CannonController cannon)
        {
            if (!_flying)
            {
                _flying = true;
                _flyStartTime = Time.time;
                _body.simulated = false;
            }

            float speed = _magnetSpeed * (1f + 2f * (Time.time - _flyStartTime));
            Vector3 target = cannon.transform.position;
            transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);

            if ((target - transform.position).sqrMagnitude < 0.04f) Collect();
        }

        private static CannonController _cachedCannon;
        static CannonController FindCannon()
        {
            if (_cachedCannon == null) _cachedCannon = Object.FindObjectOfType<CannonController>();
            return _cachedCannon;
        }

        public void Collect()
        {
            if (_collected) return;
            _collected = true;
            PlayerProfile.AddCoins(_value);
            Destroy(gameObject);
        }
    }
}
