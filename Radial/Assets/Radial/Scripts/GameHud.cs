using UnityEngine;
using UnityEngine.UI;
using Zenject;

namespace Radial
{
    /// <summary>Shows progress, the start hint and the result screen; forwards the Retry button. No game rules here.</summary>
    public class GameHud : MonoBehaviour
    {
        [SerializeField] GameObject resultPanel;
        [SerializeField] Text resultText;
        [SerializeField] Button retryButton;
        [SerializeField] RectTransform progressFill;
        [SerializeField] GameObject startHint;

        GameLoop _loop;

        public void Setup(GameObject panel, Text text, Button retry, RectTransform progress, GameObject hint)
        {
            resultPanel = panel; resultText = text; retryButton = retry; progressFill = progress; startHint = hint;
        }

        [Inject]
        public void Construct(GameLoop loop)
        {
            _loop = loop;
            _loop.StateChanged += Show;
            retryButton.onClick.AddListener(OnRetry);
            Show(_loop.State);
        }

        void OnDestroy()
        {
            if (_loop != null) _loop.StateChanged -= Show;
            if (retryButton) retryButton.onClick.RemoveListener(OnRetry);
        }

        void OnRetry() => _loop.Retry();

        void Update()
        {
            if (_loop != null && progressFill)
                progressFill.anchorMax = new Vector2(_loop.Attempt.Progress, 1f);
        }

        void Show(GameState s)
        {
            resultPanel.SetActive(s == GameState.Won || s == GameState.Lost);
            if (startHint) startHint.SetActive(s == GameState.Ready);
            if (s == GameState.Won) resultText.text = "LEVEL COMPLETE";
            else if (s == GameState.Lost) resultText.text = "BALLOON POPPED";
        }
    }
}
