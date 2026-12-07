using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Tiles
{
    public class TileBehavior : MonoBehaviour
    {
        public Tile Tile { get; private set; }
        public CombatManagerBehavior CombatManagerBehavior { get; private set; }
        
        [SerializeField] private List<Transform> _unitSpawnPoints = new();
        private Dictionary<Transform, UnitBehavior> _occupiedSpawnPoints = new();
        
        [SerializeField, Required] private Renderer _renderer;
        [SerializeField, Required] private Material _highlightMaterial;
        private Material _originalMaterial;

        public void Init(Tile tile, CombatManagerBehavior combatManagerBehavior)
        {
            Tile = tile;
            CombatManagerBehavior = combatManagerBehavior;
            
            foreach (Transform spawnPoint in _unitSpawnPoints)
                _occupiedSpawnPoints.Add(spawnPoint, null);
        }

        private void Awake()
        {
            _originalMaterial = _renderer.material;
        }

        public Transform GetAvailableUnitSpawnPoint()
        {
            foreach (Transform spawnPoint in _unitSpawnPoints)
            {
                if(_occupiedSpawnPoints[spawnPoint] == null)
                    return spawnPoint;
            }

            return null;
        }

        public void FillUnitSpawnPoint(Transform spawnPoint, UnitBehavior unitBehavior)
        {
            _occupiedSpawnPoints[spawnPoint] = unitBehavior;
        }

        public void FreeUnitFromSpawnPoint(UnitBehavior unitBehavior)
        {
            foreach (Transform spawnPoint in _occupiedSpawnPoints.Keys)
            {
                if (_occupiedSpawnPoints[spawnPoint] == unitBehavior)
                {
                    _occupiedSpawnPoints[spawnPoint] = null;
                    return;
                }
            }
        }

        public void Highlight(bool isHighlighted, Color? color = null)
        {
            _renderer.material = isHighlighted ? _highlightMaterial : _originalMaterial;
            
            if(isHighlighted && color.HasValue)
                _renderer.material.color = color.Value;
        }
    }
}
