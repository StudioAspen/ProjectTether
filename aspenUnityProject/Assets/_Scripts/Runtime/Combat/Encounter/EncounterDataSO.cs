using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects.Terrains;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
#if UNITY_EDITOR
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
#endif
using UnityEngine;

namespace _Scripts.Runtime.Combat.Encounter
{
    [CreateAssetMenu(fileName = "New Encounter", menuName = "Scriptable Objects/Combat/Encounter Data")]
    public class EncounterDataSO : ScriptableObject
    {
        private const int TileCount = CubeTileCoordinates.TileCount;
        public const int TileMaxUnits = 4;

#if UNITY_EDITOR
        private const float EditorTileMinSize = 66f;
        private const float EditorTileMaxSize = 96f;
        private const float EditorTileSpacing = 4f;
        private const float EditorTileRowSpacing = 3f;
        private const float EditorGridHorizontalPadding = 110f;
        private const int EditorGridColumnCount = CubeTileCoordinates.Radius * 2 + 1;
#endif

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

        #region Editor Layout
#if UNITY_EDITOR
        [NonSerialized] private int _selectedTileIndex;
        [NonSerialized] private PropertyTree _terrainPropertyTree;
        private static GUIStyle _tileTitleStyle;
        private static GUIStyle _tileUnitStyle;

        /// <summary>
        /// Shows the encounter's 19 serialized tile slots in the canonical center-out spiral,
        /// arranged spatially as a three-ring hex grid.
        /// </summary>
        [OnInspectorGUI]
        private void DrawEncounterGrid()
        {
            EnsureTileData();

            SirenixEditorGUI.BeginBox("Encounter Layout");
            EditorGUILayout.LabelField("Select a tile to edit its units and terrain. * indicates terrain.", EditorStyles.miniLabel);

            IReadOnlyList<Vector3Int> coordinatesByTileIndex = CubeTileCoordinates.GetAll();
            float tileSize = Mathf.Clamp(
                (EditorGUIUtility.currentViewWidth - EditorGridHorizontalPadding) / EditorGridColumnCount - EditorTileSpacing,
                EditorTileMinSize, EditorTileMaxSize);
            // Draw negative z at the top so the inspector matches the combat board orientation.
            for (int z = -CubeTileCoordinates.Radius; z <= CubeTileCoordinates.Radius; z++)
            {
                List<int> rowTileIndices = new List<int>();
                for (int x = -CubeTileCoordinates.Radius; x <= CubeTileCoordinates.Radius; x++)
                {
                    int y = -x - z;
                    if (Mathf.Abs(y) > CubeTileCoordinates.Radius)
                        continue;

                    if (CubeTileCoordinates.TryGetTileIndex(new Vector3Int(x, y, z), out int tileIndex))
                        rowTileIndices.Add(tileIndex);
                }

                DrawGridRow(rowTileIndices, tileSize);
                EditorGUILayout.Space(EditorTileRowSpacing);
            }

            DrawSelectedTile(coordinatesByTileIndex);
            SirenixEditorGUI.EndBox();
        }

        private void DrawGridRow(List<int> tileIndices, float tileSize)
        {
            Rect rowRect = EditorGUILayout.GetControlRect(false, tileSize);
            float rowWidth = tileIndices.Count * tileSize + (tileIndices.Count - 1) * EditorTileSpacing;
            float startX = rowRect.x + (rowRect.width - rowWidth) * 0.5f;

            for (int i = 0; i < tileIndices.Count; i++)
            {
                int tileIndex = tileIndices[i];
                Rect tileRect = new Rect(startX + i * (tileSize + EditorTileSpacing), rowRect.y, tileSize, tileSize);
                bool selected = DrawTileButton(tileRect, tileIndex);
                if (selected)
                    _selectedTileIndex = tileIndex;
            }
        }

        private bool DrawTileButton(Rect rect, int tileIndex)
        {
            bool isSelected = _selectedTileIndex == tileIndex;
            bool isHovered = rect.Contains(Event.current.mousePosition);
            Color fillColor = EditorGUIUtility.isProSkin
                ? new Color(0.24f, 0.24f, 0.24f)
                : new Color(0.78f, 0.78f, 0.78f);
            if (isHovered)
                fillColor *= 1.15f;
            if (isSelected)
                fillColor = EditorGUIUtility.isProSkin
                    ? new Color(0.20f, 0.38f, 0.50f)
                    : new Color(0.48f, 0.68f, 0.84f);

            EditorGUI.DrawRect(rect, fillColor);
            Color borderColor = EditorGUIUtility.isProSkin
                ? new Color(0.10f, 0.10f, 0.10f)
                : new Color(0.40f, 0.40f, 0.40f);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, rect.width, 1f), borderColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.yMax - 1f, rect.width, 1f), borderColor);
            EditorGUI.DrawRect(new Rect(rect.x, rect.y, 1f, rect.height), borderColor);
            EditorGUI.DrawRect(new Rect(rect.xMax - 1f, rect.y, 1f, rect.height), borderColor);

            bool clicked = GUI.Button(rect, GUIContent.none, GUIStyle.none);

            float padding = Mathf.Max(2f, rect.width * 0.04f);
            float titleHeight = rect.height * 0.20f;
            UnitListWrapper tile = _tileUnitLists[tileIndex];
            GUI.Label(
                new Rect(rect.x + padding, rect.y + 2f, rect.width - padding * 2f, titleHeight),
                $"[{tile.CurrentFaction.ToString()[0]}] Tile {tileIndex} ({tile.Units.Count}/{TileMaxUnits}){(tile.HasTerrain ? "*" : "")}",
                GetTileTitleStyle());

            float contentTop = rect.y + titleHeight;
            float unitLineHeight = (rect.height - titleHeight - 2f) / TileMaxUnits;
            for (int unitIndex = 0; unitIndex < tile.Units.Count; unitIndex++)
            {
                UnitDataSO unitData = tile.Units[unitIndex];
                string unitName = unitData == null
                    ? "(Empty)"
                    : unitData.name;

                GUI.Label(
                    new Rect(
                        rect.x + padding,
                        contentTop + unitIndex * unitLineHeight,
                        rect.width - padding * 2f,
                        unitLineHeight),
                    unitName,
                    GetTileUnitStyle());
            }

            return clicked;
        }

        private static GUIStyle GetTileTitleStyle()
        {
            if (_tileTitleStyle == null)
            {
                _tileTitleStyle = new GUIStyle(EditorStyles.miniBoldLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Ellipsis
                };
            }

            return _tileTitleStyle;
        }

        private static GUIStyle GetTileUnitStyle()
        {
            if (_tileUnitStyle == null)
            {
                _tileUnitStyle = new GUIStyle(EditorStyles.miniLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = false,
                    clipping = TextClipping.Ellipsis
                };
            }

            return _tileUnitStyle;
        }

        private void DrawSelectedTile(IReadOnlyList<Vector3Int> coordinatesByTileIndex)
        {
            _selectedTileIndex = Mathf.Clamp(_selectedTileIndex, 0, TileCount - 1);
            UnitListWrapper tile = _tileUnitLists[_selectedTileIndex];
            Vector3Int coordinate = coordinatesByTileIndex[_selectedTileIndex];
            int ring = Mathf.Max(Mathf.Abs(coordinate.x), Mathf.Abs(coordinate.y), Mathf.Abs(coordinate.z));

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField($"Tile {_selectedTileIndex}  |  Ring {ring}{(tile.HasTerrain ? "*" : "")}", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("Faction", tile.CurrentFaction.ToString());
            EditorGUI.BeginChangeCheck();
            Undo.RecordObject(this, "Edit Encounter Layout");

            for (int unitIndex = 0; unitIndex < tile.Units.Count; unitIndex++)
            {
                GUILayout.BeginHorizontal();
                UnitDataSO selectedUnit = (UnitDataSO)EditorGUILayout.ObjectField(
                    $"Unit {unitIndex + 1}", tile.Units[unitIndex], typeof(UnitDataSO), false);
                if (selectedUnit != tile.Units[unitIndex])
                {
                    if (tile.CanAcceptUnit(selectedUnit, unitIndex))
                        tile.Units[unitIndex] = selectedUnit;
                    else
                        Debug.LogWarning($"Tile {_selectedTileIndex} only accepts {tile.CurrentFaction} units.", this);
                }

                if (GUILayout.Button("Remove", EditorStyles.miniButton, GUILayout.Width(58f)))
                {
                    tile.Units.RemoveAt(unitIndex);
                    unitIndex--;
                }
                GUILayout.EndHorizontal();
            }

            using (new EditorGUI.DisabledScope(tile.Units.Count >= TileMaxUnits))
            {
                if (GUILayout.Button("+ Add Unit", GUILayout.Height(30f)))
                    tile.Units.Add(null);
            }

            if (EditorGUI.EndChangeCheck())
                EditorUtility.SetDirty(this);

            EditorGUILayout.Space(6f);
            DrawSelectedTileTerrain();
        }

        private void DrawSelectedTileTerrain()
        {
            _terrainPropertyTree ??= PropertyTree.Create(this);
            _terrainPropertyTree.BeginDraw(true);
            try
            {
                _terrainPropertyTree.RootProperty.Children[nameof(_tileUnitLists)]
                    .Children[_selectedTileIndex].Children[nameof(UnitListWrapper.Terrain)].Draw();
            }
            finally
            {
                _terrainPropertyTree.EndDraw();
            }
        }

        private void OnDisable()
        {
            _terrainPropertyTree?.Dispose();
            _terrainPropertyTree = null;
        }

        private void EnsureTileData()
        {
            Validate();
        }

#endif
        #endregion
        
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
        /// Creates a runtime instance of this encounter with the same units, but can be modified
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
        /// Creates a runtime instance of an encounter with empty data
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
