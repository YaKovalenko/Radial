using System.Collections.Generic;
using UnityEngine;

namespace Radial.Radial.Scripts.Destruction
{
    public class CellRegistry
    {
        private readonly Dictionary<Collider, Fragment> _cells = new Dictionary<Collider, Fragment>(2048);

        public void Register(Fragment cell) => _cells[cell.Collider] = cell;

        public bool TryGet(Collider collider, out Fragment cell) => _cells.TryGetValue(collider, out cell);
    }
}
