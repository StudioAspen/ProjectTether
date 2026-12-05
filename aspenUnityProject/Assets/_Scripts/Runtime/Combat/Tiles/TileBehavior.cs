using System.Collections.Generic;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    public class TileBehavior : MonoBehaviour
    {
        public Tile Tile { get; private set; }
        
        [SerializeField] private List<Transform> _unitSpawnPoints = new();
        public IReadOnlyList<Transform> UnitSpawnPoints => _unitSpawnPoints;

        public void Init(Tile tile)
        {
            Tile = tile;
        }
    }
}