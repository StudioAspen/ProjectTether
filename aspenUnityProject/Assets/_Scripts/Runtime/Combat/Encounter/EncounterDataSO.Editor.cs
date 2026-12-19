#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using Sirenix.OdinInspector;
using Sirenix.OdinInspector.Editor;
using Sirenix.Utilities.Editor;
using UnityEditor;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Encounter
{
    public partial class EncounterDataSO
    {
        private const float EditorTileMinSize = 66f;
        private const float EditorTileMaxSize = 96f;
        private const float EditorTileSpacing = 4f;
        private const float EditorTileRowSpacing = 3f;
        private const float EditorGridHorizontalPadding = 110f;
        private const int EditorGridColumnCount = CombatHexGrid.Radius * 2 + 1;

        [NonSerialized] private int _selectedTileIndex;
        [NonSerialized] private PropertyTree _terrainPropertyTree;
        private static GUIStyle _tileTitleStyle;
        private static GUIStyle _tileUnitStyle;

        /// <summary>
        /// Shows the encounter's 19 serialized tile slots in the canonical center-out spiral,
        /// arranged spatially as a center tile with two surrounding rings.
        /// </summary>
        [OnInspectorGUI]
        private void DrawEncounterGrid()
        {
            EnsureTileData();

            SirenixEditorGUI.BeginBox("Encounter Layout");
            EditorGUILayout.LabelField("Select a tile to edit its units and terrain. * indicates terrain.", EditorStyles.miniLabel);

            IReadOnlyList<Vector3Int> coordinatesByTileIndex = CombatHexGrid.GetAll();
            float tileSize = Mathf.Clamp(
                (EditorGUIUtility.currentViewWidth - EditorGridHorizontalPadding) / EditorGridColumnCount - EditorTileSpacing,
                EditorTileMinSize, EditorTileMaxSize);
            // Draw negative z at the top so the inspector matches the combat board orientation.
            for (int z = -CombatHexGrid.Radius; z <= CombatHexGrid.Radius; z++)
            {
                List<int> rowTileIndices = new List<int>();
                for (int x = -CombatHexGrid.Radius; x <= CombatHexGrid.Radius; x++)
                {
                    int y = -x - z;
                    if (Mathf.Abs(y) > CombatHexGrid.Radius)
                        continue;

                    if (CombatHexGrid.TryGetTileIndex(new Vector3Int(x, y, z), out int tileIndex))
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
            _terrainPropertyTree.RootProperty.Children[nameof(_tileUnitLists)]
                .Children[_selectedTileIndex].Children[nameof(UnitListWrapper.Terrain)].Draw();
            _terrainPropertyTree.EndDraw();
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
    }
}
#endif
