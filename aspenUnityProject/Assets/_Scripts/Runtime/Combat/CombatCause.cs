using _Scripts.Runtime.Combat.Classes;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat
{
    public abstract class CombatCause
    {
        public abstract IStatusEffectSource Source { get; }
    }

    public class AbilityCause : CombatCause
    {
        public readonly Unit Caster;
        public readonly Tile TargetTile;
        public readonly Ability SourceAbility;
        public readonly bool IsOriginal;

        public override IStatusEffectSource Source => Caster;

        public AbilityCause(Unit caster, Tile targetTile, Ability sourceAbility, bool isOriginal)
        {
            Caster = caster;
            TargetTile = targetTile;
            SourceAbility = sourceAbility;
            IsOriginal = isOriginal;
        }
    }
    
    public class PassiveCause : CombatCause
    {
        public readonly Unit Unit;
        public readonly Passive Passive;

        public override IStatusEffectSource Source => Unit;

        public PassiveCause(Unit caster, Passive passive)
        {
            Unit = caster;
            Passive = passive;
        }
    }
    
    public class TerrainCause : CombatCause
    {
        public readonly Tile Tile;
        
        public override IStatusEffectSource Source => Tile;

        public TerrainCause(Tile tile)
        {
            Tile = tile;
        }
    }
}
