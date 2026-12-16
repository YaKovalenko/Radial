using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Radial
{
    /// <summary>Shows level number, progress, the start hint and the result screen; forwards button presses. No game rules here.</summary>
    public class GameHud : MonoBehaviour
    {
        [SerializeField] GameObject resultPanel;
        [SerializeField] Text resultText;
        [SerializeField] Button retryButton;
        [SerializeField] Button nextButton;
        [SerializeField] Text levelLabel;
        [SerializeField] RectTransform progressFill;
        [SerializeField] GameObject startHint;

        GameLoop _loop;
        LevelNavigator _navigator;

        public void Setup(GameObject panel, Text text, Button retry, Button next, Text level, RectTransform progress, GameObject hint)
        {
            resultPanel = panel; resultText = text; retryButton = retry; nextButton = next; levelLabel = level;
            progressFill = progress; startHint = hint;
        }

        [Inject]
        public void Construct(GameLoop loop, LevelNavigator navigator, LevelProgress progress)
        {
            _loop = loop;
            _navigator = navigator;
            if (levelLabel) levelLabel.text = $"LEVEL {progress.Number}";
            _loop.StateChanged += Show;
            retryButton.onClick.AddListener(OnRetry);
            nextButton.onClick.AddListener(OnNext);
            Show(_loop.State);
        }

        void OnDestroy()
        {
            if (_loop != null) _loop.StateChanged -= Show;
            if (retryButton) retryButton.onClick.RemoveListener(OnRetry);
            if (nextButton) nextButton.onClick.RemoveListener(OnNext);
        }

        void OnRetry() => _loop.Retry();
        void OnNext() => _navigator.GoToNextLevel();

        void Update()
        {
            if (_loop != null && progressFill)
                progressFill.anchorMax = new Vector2(_loop.Attempt.Progress, 1f);
        }

        void Show(GameState s)
        {
            resultPanel.SetActive(s == GameState.Won || s == GameState.Lost);
            nextButton.gameObject.SetActive(s == GameState.Won);
            if (startHint) startHint.SetActive(s == GameState.Ready);
            if (s == GameState.Won) resultText.text = "LEVEL COMPLETE";
            else if (s == GameState.Lost) resultText.text = "BALLOON POPPED";
        }
    }
}
