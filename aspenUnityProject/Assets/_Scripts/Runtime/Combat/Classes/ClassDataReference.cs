using _Scripts.Runtime.Utilities;

#if UNITY_EDITOR
using Sirenix.OdinInspector.Editor;
#endif

namespace _Scripts.Runtime.Combat.Classes
{
    [System.Serializable]
    public class ClassDataReference : ObjectReference<ClassData, ClassDataAssetSO>
    {
#if UNITY_EDITOR
        protected override void OnInlineVersionChanged(ClassData inlineVersion, InspectorProperty property)
        {
            inlineVersion?.InitializeDefaultAbilities(property);
        }
#endif

        public ClassDataReference(ClassData inlineVersion) : base(inlineVersion)
        {
        }

        public ClassDataReference(ClassDataAssetSO assetVersion) : base(assetVersion)
        {
        }
    }
}
