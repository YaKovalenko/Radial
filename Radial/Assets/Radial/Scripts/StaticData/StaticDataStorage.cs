using System.Collections.Generic;
using UnityEngine;

namespace Radial.Radial.Scripts.StaticData
{
    [CreateAssetMenu(fileName = "StaticData", menuName = "Radial/Static Data Storage")]
    public class StaticDataStorage : ScriptableObject
    {
        [SerializeField] private List<StaticDataObject> _datas = new List<StaticDataObject>();

        public void Setup(List<StaticDataObject> datas) => _datas = datas;

        public T GetData<T>() where T : StaticDataObject
        {
            foreach (var data in _datas)
                if (data is T typed) return typed;
            return null;
        }
    }
}
