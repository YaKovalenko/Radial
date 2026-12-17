using Radial.Radial.Scripts.Core;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.UI
{
    public class ProgressBar : MonoBehaviour
    {
        [SerializeField] private RectTransform _fill;

        private AttemptState _attempt;

        public void Setup(RectTransform progressFill) => _fill = progressFill;

        [Inject]
        public void Construct(AttemptState attempt) => _attempt = attempt;

        private void Update() => _fill.anchorMax = new Vector2(_attempt.Progress, 1f);
    }
}
