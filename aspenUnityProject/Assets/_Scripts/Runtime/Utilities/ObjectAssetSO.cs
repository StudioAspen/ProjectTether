using UnityEngine;

namespace _Scripts.Runtime.Utilities
{
    public class ObjectAssetSO<T> : ScriptableObject
    {
        [field: SerializeReference] public T Object { get; private set; }

#if UNITY_EDITOR
        internal void SetObject(T value) => Object = value;
#endif
    }
}
