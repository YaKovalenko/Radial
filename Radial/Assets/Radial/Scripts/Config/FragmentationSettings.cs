using UnityEngine;

namespace Radial
{
    /// <summary>
    /// How the editor cuts obstacle pieces into prepared cells (Radial/Build Prototype reads it; rebuild after changing).
    /// Smaller cells = finer bites and a smoother stepped edge, but more colliders in the scene.
    /// </summary>
    [CreateAssetMenu(menuName = "Radial/Fragmentation Settings", fileName = "FragmentationSettings")]
    public class FragmentationSettings : ScriptableObject
    {
        [Tooltip("Cells per side of a large square tile (6 = 6x6 cells).")]
        [Range(2, 12)] public int tileGrid = 6;
        [Tooltip("Approximate cell size of other box pieces (beams, plugs, wedges, blade segments), world units.")]
        [Range(0.1f, 1f)] public float boxCellSize = 0.3f;
        [Tooltip("Cells across the diameter of a big sphere; edge cells are clipped to the disc outline.")]
        [Range(2, 12)] public int sphereGrid = 6;
        [Tooltip("Cells across the diameter of a small ball; edge cells are clipped to the disc outline.")]
        [Range(2, 12)] public int ballGrid = 5;
        [Tooltip("An edge cell of a round piece covering less than this share of its square is dropped (no slivers).")]
        [Range(0f, 0.5f)] public float minEdgeCellArea = 0.15f;
    }
}
