using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace Radial.Tests
{
    /// <summary>Independent reference for "which cells should the hole have taken along this path".</summary>
    public static class CaptureGeometry
    {
        /// <summary>Distance (in the gameplay plane) from a polyline path of the hole's centre to a cell's box.</summary>
        public static float DistanceToPath(Bounds cell, IList<Vector3> path)
        {
            float best = float.MaxValue;
            for (int i = 0; i < path.Count; i++)
            {
                Vector3 a = path[i], b = path[Mathf.Min(i + 1, path.Count - 1)];
                const int samples = 400;
                for (int k = 0; k <= samples; k++)
                {
                    Vector3 p = Vector3.Lerp(a, b, k / (float)samples);
                    float dx = Mathf.Max(0f, Mathf.Abs(p.x - cell.center.x) - cell.extents.x);
                    float dy = Mathf.Max(0f, Mathf.Abs(p.y - cell.center.y) - cell.extents.y);
                    best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
                }
            }
            return best;
        }

        /// <summary>
        /// Every cell within the radius of the path is taken (no gaps), none farther (crisp edge).
        /// Cells within <paramref name="band"/> of the rim may go either way. Bounds must be recorded before the capture.
        /// </summary>
        public static (int taken, int expected) AssertChannel(List<Fragment> cells, List<Bounds> before, IList<Vector3> path, float r, float band = 0.03f)
        {
            int taken = 0, expected = 0;
            for (int i = 0; i < cells.Count; i++)
            {
                float d = DistanceToPath(before[i], path);
                if (cells[i].IsCaptured) taken++;
                if (d <= r) expected++;
                if (d < r - band) Assert.IsTrue(cells[i].IsCaptured, $"{cells[i].PieceName}/{cells[i].name} is {d:F2} from the path: inside the rim, must be taken");
                else if (d > r + band) Assert.IsFalse(cells[i].IsCaptured, $"{cells[i].PieceName}/{cells[i].name} is {d:F2} from the path: outside the rim, must stay");
            }
            return (taken, expected);
        }

        public static List<Bounds> BoundsOf(List<Fragment> cells)
        {
            var list = new List<Bounds>(cells.Count);
            foreach (var c in cells) list.Add(c.Collider.bounds);
            return list;
        }
    }
}
