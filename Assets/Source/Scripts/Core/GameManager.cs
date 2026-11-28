using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

namespace BallBlastClone
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Tooltip("Каталог всех снарядов игры")]
        [SerializeField, FormerlySerializedAs("projectiles")] private ProjectileData[] _projectiles;
        [Tooltip("Старая панель проигрыша со сцены. Используется, только если выключен экран из кода")]
        [SerializeField, FormerlySerializedAs("gameOverPanel")] private GameObject _gameOverPanel;
        [Tooltip("Показывать экран проигрыша, построенный из кода (волна, монеты, характеристики, перезапуск)")]
        [SerializeField, FormerlySerializedAs("useGameOverScreen")] private bool _useGameOverScreen = true;

        public bool IsPlaying { get; private set; } = true;

        void Awake()
        {
            Instance = this;
            IsPlaying = true;
            Time.timeScale = 1f;
            PlayerProfile.ResetRunStats();
            if (_gameOverPanel) _gameOverPanel.SetActive(false);
        }

        public ProjectileData GetProjectile(string id)
        {
            foreach (var p in _projectiles)
                if (p != null && p.Id == id) return p;
            return _projectiles.Length > 0 ? _projectiles[0] : null;
        }

        public void GameOver()
        {
            if (!IsPlaying) return;
            IsPlaying = false;
            PlayerProfile.RegisterWave(PlayerProfile.Level);
            PlayerProfile.Save();

            if (_useGameOverScreen)
            {
                GameOverScreen screen = FindObjectOfType<GameOverScreen>();
                if (screen == null) screen = new GameObject("GameOverScreen").AddComponent<GameOverScreen>();
                screen.Show();
            }
            else if (_gameOverPanel) _gameOverPanel.SetActive(true);

            Time.timeScale = 0f;
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void OnApplicationPause(bool paused) { if (paused) PlayerProfile.Save(); }
        void OnApplicationQuit() { PlayerProfile.Save(); }
    }
}
