namespace _Scripts.Runtime.Managers.Game_States
{
    public class LoadingGameState : GameState
    {
        public override void Enter()
        {
            InputManager.Instance.Actions.Player.Disable();
            InputManager.Instance.Actions.UI.Disable();
            InputManager.Instance.Actions.TileSelect.Disable();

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