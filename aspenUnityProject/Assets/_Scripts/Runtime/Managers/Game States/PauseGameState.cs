using _Scripts.Runtime.Pause;
using _Scripts.Runtime.UI;
using UnityEngine;

namespace _Scripts.Runtime.Managers.Game_States
{
    public class PauseGameState : GameState
    {
        public override void Enter()
        {
            Time.timeScale = 0;
            InputManager.Instance.Actions.Player.Disable();
            InputManager.Instance.Actions.UI.Enable();

            InputManager.Instance.LockCursor(false);
            
            PauseMenuManager.Instance.OpenPauseMenu();
        }

        public override void Update()
        {
            
        }

        protected override void OnExit()
        {
            //unpause
            Time.timeScale = 1;
        }

   }
}