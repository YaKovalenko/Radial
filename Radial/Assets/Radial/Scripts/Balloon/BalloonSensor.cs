using System.Collections.Generic;
using Radial.Radial.Scripts.Destruction;
using UnityEngine;
using Zenject;

namespace Radial.Radial.Scripts.Balloon
{
    public class BalloonSensor : MonoBehaviour
    {
        [SerializeField] private Balloon _balloon;

        private readonly HashSet<Fragment> _contacts = new HashSet<Fragment>();
        private CellRegistry _cells;
        private FinishLine _finish;

        public bool TouchedFinish { get; private set; }
        public int ContactCount => _contacts.Count;

        [Inject]
        public void Construct(CellRegistry cells, FinishLine finish)
        {
            _cells = cells;
            _finish = finish;
        }

        public int DangerousContactCount()
        {
            int count = 0;
            foreach (var cell in _contacts)
                if (cell.IsDangerous) count++;
            return count;
        }

        public void Clear()
        {
            _contacts.Clear();
            TouchedFinish = false;
        }

        private void OnTriggerEnter(Collider other) => Record(other);

        private void OnTriggerStay(Collider other) => Record(other);

        private void Record(Collider other)
        {
            if (!_balloon.Rising) return;
            if (other == _finish.Trigger) TouchedFinish = true;
            else if (_cells.TryGet(other, out var cell)) _contacts.Add(cell);
        }
    }
}
