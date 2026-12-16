using UnityEngine;
using UnityEngine.UI;

namespace Radial
{
    /// <summary>Result panel with Retry, plus a thin progress bar.</summary>
    public class GameUI : MonoBehaviour
    {
        [SerializeField] GameObject resultPanel;
        [SerializeField] Text resultText;
        [SerializeField] Button retryButton;
        [SerializeField] RectTransform progressFill;
        [SerializeField] Transform balloon;
        [SerializeField] Level level;

        float _startY;

        public void Setup(GameObject panel, Text text, Button retry, RectTransform progress, Transform balloonT, Level lvl)
        {
            resultPanel = panel; resultText = text; retryButton = retry; progressFill = progress; balloon = balloonT; level = lvl;
        }

        void Start()
        {
            _startY = balloon ? balloon.position.y : 0f;
            retryButton.onClick.AddListener(() => GameManager.Instance.Retry());
            GameManager.Instance.StateChanged += OnState;
            OnState(GameManager.Instance.State);
        }

        void OnDestroy()
        {
            if (GameManager.Instance) GameManager.Instance.StateChanged -= OnState;
        }

        void Update()
        {
            if (!progressFill || !balloon || !level) return;
            float span = Mathf.Max(1f, level.FinishY - _startY);
            progressFill.anchorMax = new Vector2(Mathf.Clamp01((balloon.position.y - _startY) / span), 1f);
        }

        void OnState(GameState s)
        {
            resultPanel.SetActive(s != GameState.Playing);
            if (s == GameState.Won) resultText.text = "LEVEL COMPLETE";
            else if (s == GameState.Lost) resultText.text = "BALLOON POPPED";
        }
    }
}
