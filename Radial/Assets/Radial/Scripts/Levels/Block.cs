using Radial.Radial.Scripts.Destruction;
using Radial.Radial.Scripts.Obstacles;
using UnityEngine;

namespace Radial.Radial.Scripts.Levels
{
    public class Block : MonoBehaviour
    {
        [SerializeField] private float _length = 8f;
        [SerializeField] private Piece[] _pieces;
        [SerializeField] private Obstacle[] _obstacles;

        public float Length => _length;
        public Piece[] Pieces => _pieces;
        public Obstacle[] Obstacles => _obstacles;

        public void Setup(Piece[] blockPieces, Obstacle[] blockObstacles)
        {
            _pieces = blockPieces;
            _obstacles = blockObstacles;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 0.9f, 0.8f, 0.5f);
            Gizmos.DrawWireCube(transform.position + Vector3.up * _length * 0.5f, new Vector3(9f, _length, 0.2f));
        }
    }
}
