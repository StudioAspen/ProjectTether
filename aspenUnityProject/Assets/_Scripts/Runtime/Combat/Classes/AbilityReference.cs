using _Scripts.Runtime.Utilities;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class AbilityReference : ObjectReference<Ability, AbilityAssetSO>
    {
        public AbilityReference() : base((Ability)null)
        {
        }

        public AbilityReference(Ability inlineVersion) : base(inlineVersion)
        {
        }

        public AbilityReference(AbilityAssetSO assetVersion) : base(assetVersion)
        {
        }
    }
}
