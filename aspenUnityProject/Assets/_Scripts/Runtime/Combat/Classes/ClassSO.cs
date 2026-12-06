using UnityEngine;

namespace _Scripts.Runtime.Combat.Classes
{
    [CreateAssetMenu(fileName = "New Class", menuName = "Scriptable Objects/Combat/Class")]
    public class ClassSO : ScriptableObject
    {
        [field: Header("Display")]
        [field: SerializeField] public string DisplayName { get; private set; } = "Unnamed Class";
        
        [field: Header("Data")]
        [field: SerializeField] public ClassData Data { get; private set; }
    }
}