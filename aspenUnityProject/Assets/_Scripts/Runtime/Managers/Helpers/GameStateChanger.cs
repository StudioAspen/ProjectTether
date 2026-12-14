using Sirenix.OdinInspector;
using UnityEngine;

namespace _Scripts.Runtime.Managers.Helpers
{
    public class GameStateChanger : MonoBehaviour
    {
#pragma warning disable CS0414
        [SerializeField] private bool _specifyState = true;
#pragma warning restore CS0414
        [SerializeField, ShowIf("_specifyState")] private GameManager.State _targetState;

        public void ChangeState()
        {
            GameManager.Instance.ChangeGameState(_targetState);
        }

        public void ReturnToPreviousState()
        {
            GameManager.Instance.ReturnGameState();
        }
    }
}