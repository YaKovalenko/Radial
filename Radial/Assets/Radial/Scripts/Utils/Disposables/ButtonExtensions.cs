using System;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Radial.Radial.Scripts.Utils.Disposables
{
    public static class ButtonExtensions
    {
        public static IDisposable Subscribe(this Button.ButtonClickedEvent clicked, UnityAction action)
        {
            clicked.AddListener(action);
            return new ActionDisposable(() => clicked.RemoveListener(action));
        }
    }
}
