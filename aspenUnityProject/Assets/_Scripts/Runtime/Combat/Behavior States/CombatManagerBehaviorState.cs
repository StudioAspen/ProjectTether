using _Scripts.Runtime.Managers;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public abstract class CombatManagerBehaviorState : State<CombatManagerBehavior>
    {
        private bool _isActive;

        private protected virtual bool UIInputEnabled => true;
        private protected virtual bool TileSelectInputEnabled => false;

        public CombatManagerBehaviorState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public override void Enter()
        {
            _isActive = true;

            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged += GameManager_OnGameStateChanged;

            UpdateActiveInputs();
        }

        public override void Exit()
        {
            _isActive = false;

            if (GameManager.Instance != null)
                GameManager.Instance.OnGameStateChanged -= GameManager_OnGameStateChanged;

            // Leave combat UI available while releasing this state's tile input.
            if (IsInCombat())
                SetActiveInputs(true, false);
        }

        public override void Update()
        {
        }

        protected void UpdateActiveInputs()
        {
            // State changes and UI callbacks can also occur while paused or exiting combat.
            if (!_isActive || !IsInCombat())
                return;

            SetActiveInputs(UIInputEnabled, TileSelectInputEnabled);
        }

        private static bool IsInCombat()
        {
            return GameManager.Instance != null && GameManager.Instance.CurrentGameState == GameManager.State.Combat;
        }

        private static void SetActiveInputs(bool uiEnabled, bool tileSelectEnabled)
        {
            if (InputManager.Instance == null)
                return;

            var actions = InputManager.Instance.Actions;
            if (uiEnabled)
                actions.UI.Enable();
            else
                actions.UI.Disable();

            if (tileSelectEnabled)
                actions.TileSelect.Enable();
            else
                actions.TileSelect.Disable();
        }

        private void GameManager_OnGameStateChanged(GameManager.State newState)
        {
            if (newState == GameManager.State.Combat)
                UpdateActiveInputs();
            else if (InputManager.Instance != null)
                InputManager.Instance.Actions.TileSelect.Disable();
        }
    }
}
