using UnityEngine;

namespace _Scripts.Runtime.Utilities
{
    public class ObjectAssetSO<T> : ScriptableObject
    {
        [field: SerializeReference] public T Object { get; private set; }
    }
}