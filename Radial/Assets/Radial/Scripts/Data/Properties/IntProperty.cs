using System;

namespace Radial.Radial.Scripts.Data.Properties
{
    [Serializable]
    public sealed class IntProperty : ObservableProperty<int>
    {
        public IntProperty(int defaultValue) : base(defaultValue)
        {
        }
    }
}
