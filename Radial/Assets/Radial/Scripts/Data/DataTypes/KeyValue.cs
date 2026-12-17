using System;

namespace Radial.Radial.Scripts.Data.DataTypes
{
    [Serializable]
    public class KeyValue<TKey, TValue>
    {
        public TKey Key;
        public TValue Value;
    }
}
