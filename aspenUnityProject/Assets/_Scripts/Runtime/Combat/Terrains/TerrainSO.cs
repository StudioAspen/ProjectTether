using System.Collections.Generic;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Terrains
{
    [CreateAssetMenu(fileName = "New Terrain", menuName = "Scriptable Objects/Combat/Terrain")]
    public class TerrainSO : ScriptableObject
    {
        [field: Header("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "New Terrain";
        
        [Header("Effects")]
        [SerializeField] private List<StatusEffectSO<Tile>> _tileEffects = new();
        public IReadOnlyList<StatusEffectSO<Tile>> TileEffects => _tileEffects;
    }
}