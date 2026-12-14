using _Scripts.Runtime.Utilities;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class PassiveReference : ObjectReference<Passive, PassiveSO>
    {
        public PassiveReference() : base((Passive)null)
        {
        }

        public PassiveReference(Passive inlineVersion) : base(inlineVersion)
        {
        }

        public PassiveReference(PassiveSO assetVersion) : base(assetVersion)
        {
        }
    }
}
