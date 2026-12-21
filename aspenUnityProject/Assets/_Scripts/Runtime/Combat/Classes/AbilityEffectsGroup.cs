using System;
using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Status_Effects;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.Combat.Units;
using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [Serializable]
    public class AbilityEffectsGroup
    {
        [SerializeField] private List<StatusEffectReference<Tile>> _centerTileEffects = new();
        public IEnumerable<StatusEffect<Tile>> CenterTileEffects => _centerTileEffects.Select(reference =>
            reference?.HasValue == true ? reference.Object : null);

        [SerializeField] private List<StatusEffectReference<Tile>> _areaTileEffects = new();
        public IEnumerable<StatusEffect<Tile>> AreaTileEffects => _areaTileEffects.Select(reference =>
            reference?.HasValue == true ? reference.Object : null);

        [SerializeField] private List<StatusEffectReference<Unit>> _selfUnitEffects = new();
        public IEnumerable<StatusEffect<Unit>> SelfUnitEffects => _selfUnitEffects.Select(reference =>
            reference?.HasValue == true ? reference.Object : null);

        public IEnumerable<StatusEffect<Tile>> AllTileEffects => CenterTileEffects.Concat(AreaTileEffects);

        public AbilityEffectsGroup() { }

        public AbilityEffectsGroup(IEnumerable<StatusEffectReference<Tile>> centerTileEffectReferences,
            IEnumerable<StatusEffectReference<Tile>> areaTileEffectReferences,
            IEnumerable<StatusEffectReference<Unit>> selfUnitEffectReferences)
        {
            _centerTileEffects.AddRange(centerTileEffectReferences);
            _areaTileEffects.AddRange(areaTileEffectReferences);
            _selfUnitEffects.AddRange(selfUnitEffectReferences);
        }

        public AbilityEffectsGroup CreateRuntimeCopy()
        {
            return new AbilityEffectsGroup(
                CenterTileEffects.Select(effect => new StatusEffectReference<Tile>(
                    effect?.GetRuntimeInstance<StatusEffect<Tile>>())),
                AreaTileEffects.Select(effect => new StatusEffectReference<Tile>(
                    effect?.GetRuntimeInstance<StatusEffect<Tile>>())),
                SelfUnitEffects.Select(effect => new StatusEffectReference<Unit>(
                    effect?.GetRuntimeInstance<StatusEffect<Unit>>())));
        }

        public void AddAreaTileEffect(StatusEffect<Tile> effect)
        {
            _areaTileEffects.Add(new StatusEffectReference<Tile>(effect));
        }

        /// <summary>
        /// Redirects the center effects to the area, replacing the existing area effects.
        /// </summary>
        public void MoveCenterTileEffectsToArea()
        {
            _areaTileEffects.Clear();
            _areaTileEffects.AddRange(_centerTileEffects);
            _centerTileEffects.Clear();
        }

        /// <summary>
        /// Applies center effects, effects on the resolved area tiles (excluding the center), and caster effects.
        /// </summary>
        public void ApplyEffectsGroup(Unit caster, Tile centerTile, IReadOnlyList<Tile> areaTiles, CombatCause cause)
        {
            foreach (StatusEffect<Tile> effect in CenterTileEffects)
            {
                if (effect != null)
                    centerTile.StatusEffects.ApplyStatusEffect(effect, cause);
            }

            foreach (StatusEffect<Tile> effect in AreaTileEffects)
            {
                if (effect == null)
                    continue;

                foreach (Tile areaTile in areaTiles)
                    areaTile.StatusEffects.ApplyStatusEffect(effect, cause);
            }

            foreach (StatusEffect<Unit> effect in SelfUnitEffects)
            {
                if (effect != null)
                    caster.StatusEffects.ApplyStatusEffect(effect, cause);
            }
        }
    }
}
