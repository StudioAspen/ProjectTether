using UnityEngine;

namespace _Scripts.Runtime.Managers.Game_States
{
    public class OverworldGameState : GameState
    {
        public override void Enter()
        {
            InputManager.Instance.Actions.Player.Enable();
            InputManager.Instance.Actions.UI.Disable();

            InputManager.Instance.LockCursor(true);
        }

        public override void Update()
        {

        }

        protected override void OnExit()
        {

        }
    }
}