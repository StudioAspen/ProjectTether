using System.Collections.Generic;
using System.Linq;
using _Scripts.Runtime.Combat.Tile_Targeting_Strategies;
using _Scripts.Runtime.Utilities;
using AYellowpaper.SerializedCollections;
using Sirenix.OdinInspector;
using UnityEngine;

#if UNITY_EDITOR
using _Scripts.Runtime.Combat.Global_Config;
using Sirenix.OdinInspector.Editor;
using UnityEditor;
#endif

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class ClassData
    {
        [field: FoldoutGroup("Display"), SerializeField] public string DisplayName { get; private set; } = "Unnamed Class";

        [field: FoldoutGroup("Basic Attack"), SerializeField]
        public AbilityReference BasicAttackAbility { get; private set; }
        
        [field: FoldoutGroup("Movement"), SerializeReference] public TileTargetingStrategy MoveTargetingStrategy { get; private set; } = new MovableRangeTargetingStrategy(TileTargetingStrategy.UnitTargetType.SameFactionAndNeutral, 1);
        [field: FoldoutGroup("Defend"), SerializeField]
        public AbilityReference DefendAbility { get; private set; }
        
        [FoldoutGroup("Stats"), SerializeField, SerializedDictionary("Stat", "Tier",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, Tier> _statProficiencies = new();
        public IReadOnlyDictionary<Stat, Tier> StatProficiencies => _statProficiencies;
        
        [FoldoutGroup("Stats"), SerializeField, SerializedDictionary("Stat", "Bonus",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Stat, int> _bonusStats = new();
        public IReadOnlyDictionary<Stat, int> BonusStats => _bonusStats;
        
        [field: FoldoutGroup("Stats"), SerializeField, Min(0)] public int BonusEnergy { get; private set; }
        
        [FoldoutGroup("Elemental Affinities"), SerializeField, SerializedDictionary("Element", "Affinity",
             AllowAdd = false,
             AllowRemove = false,
             AllowReorder = false,
             AutoPopulateEnum = true,
             ReadOnlyKeys = true)]
        private SerializedDictionary<Element, Affinity> _elementalAffinities = new();
        public IReadOnlyDictionary<Element, Affinity> ElementalAffinities => _elementalAffinities;

        [field: FoldoutGroup("Effects"), SerializeField] public PassiveReference InnatePassive { get; private set; } = new();
        [FoldoutGroup("Effects"), SerializeField] private List<PassiveReference> _passives = new();
        public IEnumerable<Passive> Passives => _passives.Select(reference => reference.Object);
        [FoldoutGroup("Effects"), SerializeField] private List<AbilityReference> _abilities = new();
        public IEnumerable<Ability> Abilities => _abilities.Select(reference => reference.Object);

#if UNITY_EDITOR
        [OnInspectorInit]
        internal void InitializeDefaultAbilities(InspectorProperty property)
        {
            if ((BasicAttackAbility == null || !BasicAttackAbility.HasValue) &&
                TryGetDefaultAbility(basicAttack: true, out AbilityAssetSO defaultBasicAttack))
            {
                property.RecordForUndo("Initialize Basic Attack Ability", true);
                BasicAttackAbility = new AbilityReference(defaultBasicAttack);
                MarkOwnersDirty(property);
            }

            if ((DefendAbility == null || !DefendAbility.HasValue) &&
                TryGetDefaultAbility(basicAttack: false, out AbilityAssetSO defaultDefend))
            {
                property.RecordForUndo("Initialize Defend Ability", true);
                DefendAbility = new AbilityReference(defaultDefend);
                MarkOwnersDirty(property);
            }
        }

        private static bool TryGetDefaultAbility(bool basicAttack, out AbilityAssetSO defaultAbility)
        {
            defaultAbility = null;
            string abilityName = basicAttack ? "basic attack" : "defend";
            string[] configGuids = AssetDatabase.FindAssets("t:GlobalConfigSO");
            if (configGuids.Length != 1)
            {
                Debug.LogWarning($"Cannot assign the default {abilityName} ability: exactly one GlobalConfigSO asset is required.");
                return false;
            }

            GlobalConfigSO config = AssetDatabase.LoadAssetAtPath<GlobalConfigSO>(AssetDatabase.GUIDToAssetPath(configGuids[0]));
            defaultAbility = basicAttack ? config.DefaultBasicAttackAbility : config.DefaultDefendAbility;
            if (defaultAbility == null)
            {
                string fieldName = basicAttack ? "Default Basic Attack Ability" : "Default Defend Ability";
                Debug.LogWarning($"Assign {fieldName} on the GlobalConfigSO asset before creating or resetting classes.", config);
                return false;
            }

            return true;
        }

        private static void MarkOwnersDirty(InspectorProperty property)
        {
            foreach (object target in property.Tree.WeakTargets)
            {
                if (target is UnityEngine.Object owner)
                {
                    EditorUtility.SetDirty(owner);
                    if (PrefabUtility.IsPartOfPrefabInstance(owner))
                        PrefabUtility.RecordPrefabInstancePropertyModifications(owner);
                }
            }
        }

        [FoldoutGroup("Basic Attack"), Button("Reset", ButtonSizes.Medium, DisplayParameters = false), PropertyOrder(100)]
        private void ResetBasicAttackAbility(InspectorProperty property)
        {
            if (!EditorUtility.DisplayDialog("Reset Basic Attack",
                    "Do you want to set the Basic Attack Ability back to the global default asset?", "Yes", "No"))
                return;

            if (!TryGetDefaultAbility(basicAttack: true, out AbilityAssetSO defaultAbility))
                return;

            property.RecordForUndo("Reset Basic Attack Ability", true);
            BasicAttackAbility = new AbilityReference(defaultAbility);

            MarkOwnersDirty(property);
        }

        [FoldoutGroup("Defend"), Button("Reset", ButtonSizes.Medium, DisplayParameters = false), PropertyOrder(100)]
        private void ResetDefendAbility(InspectorProperty property)
        {
            if (!EditorUtility.DisplayDialog("Reset Defend",
                    "Do you want to set the Defend Ability back to the global default asset?", "Yes", "No"))
                return;

            if (!TryGetDefaultAbility(basicAttack: false, out AbilityAssetSO defaultAbility))
                return;

            property.RecordForUndo("Reset Defend Ability", true);
            DefendAbility = new AbilityReference(defaultAbility);

            MarkOwnersDirty(property);
        }
#endif
    }
}
