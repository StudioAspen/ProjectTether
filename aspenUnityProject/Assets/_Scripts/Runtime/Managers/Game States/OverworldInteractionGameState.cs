namespace _Scripts.Runtime.Managers.Game_States
{
    public class OverworldInteractionGameState : GameState
    {
        public override void Enter()
        {
            InputManager.Instance.Actions.Player.Disable();
            InputManager.Instance.Actions.UI.Enable();

            InputManager.Instance.LockCursor(false);
        }

        public override void Update()
        {

        }

        protected override void OnExit()
        {

        }
    }
}