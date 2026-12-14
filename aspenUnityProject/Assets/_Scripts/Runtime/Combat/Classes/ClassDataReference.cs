using _Scripts.Runtime.Utilities;

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class ClassDataReference : ObjectReference<ClassData, ClassDataAssetSO>
    {
        public ClassDataReference(ClassData inlineVersion) : base(inlineVersion)
        {
        }

        public ClassDataReference(ClassDataAssetSO assetVersion) : base(assetVersion)
        {
        }
    }
}