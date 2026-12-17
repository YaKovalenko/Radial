using UnityEngine;

namespace Radial.Radial.Scripts.Destruction
{
    public class IntactView : MonoBehaviour
    {
        [SerializeField] private Renderer _wholeRenderer;

        public Renderer WholeRenderer => _wholeRenderer;
        public bool IsIntact => _wholeRenderer.enabled;

        public void Setup(Renderer whole) => _wholeRenderer = whole;

        public void Show(bool whole, Fragment[] cells)
        {
            _wholeRenderer.enabled = whole;
            foreach (var cell in cells)
                if (!cell.IsCaptured) cell.SetViewVisible(!whole);
        }
    }
}
