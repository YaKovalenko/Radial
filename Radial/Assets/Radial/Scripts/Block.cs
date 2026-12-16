using UnityEngine;

namespace Radial
{
    /// <summary>
    /// A reusable chunk of the level built from obstacles. Its pivot is the bottom edge; <see cref="length"/> is its height.
    /// </summary>
    public class Block : MonoBehaviour
    {
        [SerializeField] float length = 8f;

        public float Length => length;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 0.8f, 0.5f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * length * 0.5f, new Vector3(9f, length, 0.2f));
        }
    }
}
