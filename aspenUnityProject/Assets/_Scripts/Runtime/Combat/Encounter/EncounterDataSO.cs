using System.Collections.Generic;
using _Scripts.Runtime.Combat.Terrains;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Encounter
{
    [CreateAssetMenu(fileName = "New Encounter", menuName = "Scriptable Objects/Combat/Encounter")]
    public partial class EncounterDataSO : ScriptableObject
    {
        private const int TileCount = CombatHexGrid.TileCount;
        public const int TileMaxUnits = 4;

        [System.Serializable]
        public class UnitListWrapper
        {
            public List<UnitDataSO> Units = new();

            [InlineEditor(InlineEditorObjectFieldModes.Foldout)] public TerrainSO Terrain;

            public bool HasTerrain => Terrain != null;

            public Faction CurrentFaction
            {
                get
                {
                    foreach (UnitDataSO unit in Units)
                    {
                        if (unit != null)
                            return unit.Faction;
                    }

                    return Faction.Neutral;
                }
            }

            public bool CanAcceptUnit(UnitDataSO unitData, int replacingUnitIndex = -1)
            {
                if (unitData == null)
                    return true;

                for (int i = 0; i < Units.Count; i++)
                {
                    if (i != replacingUnitIndex && Units[i] != null && Units[i].Faction != unitData.Faction)
                        return false;
                }

                return true;
            }
        }
        
        // Keep the data in Odin's property tree so the selected tile's terrain can be drawn separately.
        [SerializeField, HideIf("@true")] private List<UnitListWrapper> _tileUnitLists = new();
        public IReadOnlyList<UnitListWrapper> TileUnitLists => _tileUnitLists;

        /// <summary>
        /// Checks that every populated unit slot has a combat prefab before starting the encounter.
        /// Logs each missing prefab without modifying the encounter. Empty unit slots are allowed.
        /// </summary>
        public bool ValidateUnitPrefabs()
        {
            bool isValid = true;
            for (int tileIndex = 0; tileIndex < _tileUnitLists.Count; tileIndex++)
            {
                foreach (UnitDataSO unitData in _tileUnitLists[tileIndex].Units)
                {
                    if (unitData == null || unitData.Prefab != null)
                        continue;

                    Debug.LogError(
                        $"Cannot start encounter '{name}': unit '{unitData.name}' on tile {tileIndex} is missing a UnitBehavior prefab.",
                        this);
                    isValid = false;
                }
            }

            return isValid;
        }

        private void OnValidate()
        {
            Validate();
        }

        public void Validate()
        {
            if (_tileUnitLists == null)
                _tileUnitLists = new List<UnitListWrapper>();

            while (_tileUnitLists.Count < TileCount)
                _tileUnitLists.Add(new UnitListWrapper());
            
            if (_tileUnitLists.Count > TileCount)
                _tileUnitLists = _tileUnitLists.GetRange(0, TileCount);

            for (int i = 0; i < _tileUnitLists.Count; i++)
            {
                UnitListWrapper listWrapper = _tileUnitLists[i];
                if (listWrapper == null)
                    _tileUnitLists[i] = listWrapper = new UnitListWrapper();
                if (listWrapper.Units == null)
                    listWrapper.Units = new List<UnitDataSO>();

                // Truncate the list if more than TILE_MAX_UNITS
                if (listWrapper.Units.Count > TileMaxUnits)
                    listWrapper.Units = listWrapper.Units.GetRange(0, TileMaxUnits);

                Faction faction = listWrapper.CurrentFaction;
                for (int unitIndex = listWrapper.Units.Count - 1; unitIndex >= 0; unitIndex--)
                {
                    UnitDataSO unit = listWrapper.Units[unitIndex];
                    if (unit != null && unit.Faction != faction)
                        listWrapper.Units.RemoveAt(unitIndex);
                }
            }
        }
        
        [Button("Clear Empty Units", ButtonSizes.Large)]
        public void CleanNullUnits()
        {
            foreach (UnitListWrapper listWrapper in _tileUnitLists)
            {
                // Remove null units starting from the end
                for (int i = listWrapper.Units.Count - 1; i >= 0; i--)
                {
                    if(listWrapper.Units[i] ==null)
                        listWrapper.Units.RemoveAt(i);
                }
            }
        }

        /// <summary>
        /// Creates a runtime encounter with independent tile wrappers and unit lists.
        /// Unit data and terrain assets are shared with the original encounter.
        /// </summary>
        public EncounterDataSO CreateRuntimeCopy()
        {
            EncounterDataSO copy = ScriptableObject.CreateInstance<EncounterDataSO>();
            
            List<UnitListWrapper> newListWrapper = new();
            foreach (UnitListWrapper listWrapper in _tileUnitLists)
            {
                UnitListWrapper newWrapper = new();
                newWrapper.Units = new(listWrapper.Units);
                newWrapper.Terrain = listWrapper.Terrain;
                
                newListWrapper.Add(newWrapper);
            }
            
            copy._tileUnitLists = newListWrapper;
            return copy;
        }
        
        /// <summary>
        /// Creates a runtime encounter with all board tile slots initialized, without units or terrain.
        /// </summary>
        public static EncounterDataSO CreateEmptyRuntimeInstance()
        {
            EncounterDataSO instance = ScriptableObject.CreateInstance<EncounterDataSO>();
            instance.Validate();
            return instance;
        }
        
        public bool TryAddUnit(int tileIndex, UnitDataSO unitData)
        {
            if (tileIndex < 0 || tileIndex >= TileCount)
            {
                Debug.LogWarning($"Can't add unit in invalid tileIndex {tileIndex}");
                return false;
            }

            if (unitData == null)
            {
                Debug.LogWarning($"Can't add null unit at tileIndex {tileIndex}");
                return false;
            }

            if (_tileUnitLists[tileIndex].Units.Count >= TileMaxUnits)
            {
                Debug.LogWarning($"Can't add unit to full tile at tileIndex {tileIndex}");
                return false;
            }

            UnitListWrapper tile = _tileUnitLists[tileIndex];
            if (!tile.CanAcceptUnit(unitData))
            {
                Debug.LogWarning($"Can't add {unitData.Faction} unit to {tile.CurrentFaction} tile at tileIndex {tileIndex}");
                return false;
            }
            
            tile.Units.Add(unitData);
            return true;
        }

        public bool TryRemoveUnit(int tileIndex, UnitDataSO unitData)
        {
            if (tileIndex < 0 || tileIndex >= TileCount)
            {
                Debug.LogWarning($"Can't remove unit in invalid tileIndex {tileIndex}");
                return false;
            }

            if (unitData == null)
            {
                Debug.LogWarning($"Can't remove null unit at tileIndex {tileIndex}");
                return false;
            }

            if (!_tileUnitLists[tileIndex].Units.Contains(unitData))
            {
                Debug.LogWarning($"Can't remove nonexistent unit {unitData.name} at tileIndex {tileIndex}");
                return false;
            }
            
            _tileUnitLists[tileIndex].Units.Remove(unitData);
            return true;
        }
    }
}
