using System;
using System.Collections;
using Radial.Radial.Scripts.Helpers;
using UnityEngine;

namespace Radial.Radial.Scripts.UI
{
    public class ScreenBase : DisposableMonoBehaviour
    {
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private float _animationDuration = 0.25f;

        private Coroutine _fade;

        public event Action ShowStarted;
        public event Action HideStarted;
        public event Action ShowFinished;
        public event Action HideFinished;

        public bool IsShown { get; private set; }

        public void SetCanvasGroup(CanvasGroup canvasGroup) => _canvasGroup = canvasGroup;

        public void Show()
        {
            IsShown = true;
            ShowStarted?.Invoke();
            Fade(1f, OnShowComplete);
        }

        public void Hide()
        {
            if (!IsShown) return;
            IsShown = false;
            HideStarted?.Invoke();
            SetInteractable(false);
            Fade(0f, OnHideComplete);
        }

        protected void HideInstantly()
        {
            _canvasGroup.alpha = 0f;
            SetInteractable(false);
            IsShown = false;
        }

        protected virtual void OnShown()
        {
        }

        protected virtual void OnHidden()
        {
        }

        private void Fade(float target, Action onComplete)
        {
            if (_fade != null) StopCoroutine(_fade);
            _fade = StartCoroutine(FadeRoutine(target, onComplete));
        }

        private IEnumerator FadeRoutine(float target, Action onComplete)
        {
            float start = _canvasGroup.alpha;
            for (float t = 0f; t < _animationDuration; t += Time.unscaledDeltaTime)
            {
                _canvasGroup.alpha = Mathf.Lerp(start, target, t / _animationDuration);
                yield return null;
            }
            _canvasGroup.alpha = target;
            onComplete();
        }

        private void OnShowComplete()
        {
            SetInteractable(true);
            OnShown();
            ShowFinished?.Invoke();
        }

        private void OnHideComplete()
        {
            OnHidden();
            HideFinished?.Invoke();
        }

        private void SetInteractable(bool interactable)
        {
            _canvasGroup.interactable = interactable;
            _canvasGroup.blocksRaycasts = interactable;
        }
    }
}
