using System.Collections.Generic;
using System.Linq;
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
        [SerializeField] private List<StatusEffectReference<Tile>> _tileEffects = new();
        public IEnumerable<StatusEffect<Tile>> TileEffects => _tileEffects.Select(reference => reference.Object);
    }
}