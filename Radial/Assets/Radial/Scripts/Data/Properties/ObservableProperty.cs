using System;
using System.Collections.Generic;
using Radial.Radial.Scripts.Utils.Disposables;
using UnityEngine;

namespace Radial.Radial.Scripts.Data.Properties
{
    [Serializable]
    public class ObservableProperty<TValue>
    {
        [SerializeField] private TValue _value;

        public ObservableProperty(TValue defaultValue) => _value = defaultValue;

        public event Action<TValue> Changed;

        public TValue Value
        {
            get => _value;
            set
            {
                if (EqualityComparer<TValue>.Default.Equals(_value, value)) return;
                _value = value;
                Changed?.Invoke(value);
            }
        }

        public IDisposable Subscribe(Action<TValue> call)
        {
            Changed += call;
            return new ActionDisposable(() => Changed -= call);
        }

        public IDisposable SubscribeAndInvoke(Action<TValue> call)
        {
            var subscription = Subscribe(call);
            call(_value);
            return subscription;
        }
    }
}
