using Radial.Radial.Scripts.Utils.Disposables;
using UnityEngine;

namespace Radial.Radial.Scripts.Helpers
{
    public class DisposableMonoBehaviour : MonoBehaviour
    {
        protected readonly CompositeDisposable Trash = new CompositeDisposable();

        protected virtual void OnDestroy() => Trash.Dispose();
    }
}
