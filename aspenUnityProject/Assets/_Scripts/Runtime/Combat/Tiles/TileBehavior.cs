using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.VFX;

namespace _Scripts.Runtime.Combat.Tiles
{
    public class TileBehavior : MonoBehaviour
    {
        public Tile Tile { get; private set; }
        public CombatManagerBehavior CombatManagerBehavior { get; private set; }
        
        [SerializeField] private List<Transform> _unitSpawnPoints = new();
        private Dictionary<Transform, UnitBehavior> _occupiedSpawnPoints = new();

        public enum VisualState
        {
            None,
            Cursor,
            Valid,
            Invalid,
            SelectedArea
        }
        [field: SerializeField, ReadOnly] public VisualState CurrentVisualState { get; private set; } = VisualState.None;
        [SerializeField, Required] private VisualEffect _overlayVfx;
        [SerializeField, ColorUsage(true, true)] private Color _cursorOverlayColor = new Color(0.175f, 0.175f, 1.0f, 1.0f);
        [SerializeField, ColorUsage(true, true)] private Color _validOverlayColor = new Color(0.137f, 1.0f, 0.149f, 1.0f);
        [SerializeField, ColorUsage(true, true)] private Color _invalidOverlayColor = Color.softRed;
        [SerializeField, ColorUsage(true, true)] private Color _selectedAreaOverlayColor = Color.cornflowerBlue;
        private float _defaultOverlayPulseSpeed;

        public void Init(Tile tile, CombatManagerBehavior combatManagerBehavior)
        {
            Tile = tile;
            CombatManagerBehavior = combatManagerBehavior;
            
            foreach (Transform spawnPoint in _unitSpawnPoints)
                _occupiedSpawnPoints.Add(spawnPoint, null);
        }

        private void Awake()
        {
            _defaultOverlayPulseSpeed = _overlayVfx.GetFloat("PulseSpeed");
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

        public void ChangeVisualState(VisualState newState)
        {
            if (CurrentVisualState == newState)
                return;
            
            CurrentVisualState = newState;

            if (newState == VisualState.None)
            {
                _overlayVfx.gameObject.SetActive(false);
                return;
            }
            
            _overlayVfx.gameObject.SetActive(true);

            Color color = _cursorOverlayColor;
            if (newState == VisualState.Valid)
                color = _validOverlayColor;
            else if (newState == VisualState.Invalid)
                color = _invalidOverlayColor;
            else if (newState == VisualState.SelectedArea)
                color = _selectedAreaOverlayColor;
            
            float pulseSpeed = 0f;
            if (newState == VisualState.Cursor)
                pulseSpeed = _defaultOverlayPulseSpeed;

            _overlayVfx.SetFloat("PulseSpeed", pulseSpeed);
            _overlayVfx.SetVector4("OuterColor", color);
        }
    }
}
