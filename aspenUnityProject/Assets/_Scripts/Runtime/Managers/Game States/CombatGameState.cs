using Eflatun.SceneReference;

namespace _Scripts.Runtime.Managers.Game_States
{
    public class CombatGameState : GameState
    {
       public override void Enter()
       {
           InputManager.Instance.Actions.Player.Disable();
           InputManager.Instance.Actions.UI.Enable();
           InputManager.Instance.Actions.TileSelect.Enable();

           InputManager.Instance.LockCursor(false);
           
           SceneReference battleScene = GameManager.Instance.BattleScene;
           if (battleScene != null && battleScene.State == SceneReferenceState.Regular)
               GameManager.ChangeScene(battleScene.Name);
       }
       
       public override void Update()
       {
           
       }

       protected override void OnExit()
       {
           InputManager.Instance.Actions.TileSelect.Disable();
       }
    }
}