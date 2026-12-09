using _Scripts.Runtime.Combat.Behavior_States;
using _Scripts.Runtime.Combat.Combat_Actions;
using _Scripts.Runtime.State_Machine;
using _Scripts.Runtime.UI;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.UI;

namespace _Scripts.Runtime.Combat.UI
{
    public class ActionWheelUI : MonoBehaviour
    {
        private CombatManagerBehavior _combatManagerBehavior;
        private CombatManager _combatManager;

        private bool _isSubscribedToCombatEvents;

        private bool CanAct => _combatManager?.CurrentTurnUnit != null && !_combatManager.CurrentTurnUnit.IsStunned;

        [SerializeField, Required] private Menu _menu;
        [SerializeField, Required] private Button _moveButton;
        [SerializeField, Required] private Button _attackButton;
        [SerializeField, Required] private Button _defendButton;
        [SerializeField, Required] private Button _examineButton;
        [SerializeField, Required] private Button _passButton;
        
        private void Awake()
        {
            _combatManagerBehavior = FindAnyObjectByType<CombatManagerBehavior>();
        }

        private void Start()
        {
            _combatManager = _combatManagerBehavior.CombatManager;
            
            SubscribeToCombatEvents();
        }

        private void OnEnable()
        {
            SubscribeToCombatEvents();
        }

        private void Update()
        {
            if (_combatManager != null && _combatManagerBehavior.StateMachine?.CurrentState is ActionSelectionState)
                UpdateButtonStates();
        }
        
        private void OnDisable()
        {
            if (_combatManagerBehavior != null)
            {
                _combatManagerBehavior.StateMachine.OnStateChanged -= CombatManagerBehavior_OnStateChanged;
            }

            _isSubscribedToCombatEvents = false;
        }

        private void SubscribeToCombatEvents()
        {
            if (_isSubscribedToCombatEvents)
                return;

            if (_combatManager == null)
                return;
            
            if (_combatManagerBehavior.StateMachine == null)
                return;
            
            _combatManagerBehavior.StateMachine.OnStateChanged += CombatManagerBehavior_OnStateChanged;
            CombatManagerBehavior_OnStateChanged(_combatManagerBehavior.StateMachine.CurrentState);
            
            _isSubscribedToCombatEvents = true;
        }

        private void CombatManagerBehavior_OnStateChanged(State<CombatManagerBehavior> newState)
        {
            if (newState is ActionSelectionState)
            {
                UpdateButtonStates();
                Menu.Focus(_menu);
            }
            else
            {
                _menu.BackOrClose();
            }
        }

        private void UpdateButtonStates()
        {
            bool hasUnit = _combatManager.CurrentTurnUnit != null;
            bool canAct = CanAct;
            
            bool canMove = canAct && _combatManager.CurrentTurnUnit.CanMove;
            _moveButton.interactable = canMove;

            _attackButton.interactable = canAct;

            _defendButton.interactable = canAct;
                                         
            _examineButton.interactable = canAct;
            
            _passButton.interactable = hasUnit;
        }

        public void OnMovePressed()
        {
            if (!CanAct || !_combatManager.CurrentTurnUnit.CanMove)
                return;

            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.MoveSelectionState);
        }

        public void OnAttackPressed()
        {
            if (!CanAct)
                return;

            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.AttackSelectionState);
        }

        public void OnDefendPressed()
        {
            if (!CanAct)
                return;

            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.ObserveState);
            _combatManager.CombatActionRunner.StartAction(new DefendAction(_combatManager, _combatManager.CurrentTurnUnit));
        }

        public void OnExaminePressed()
        {
            _combatManagerBehavior.StateMachine.ChangeState(_combatManagerBehavior.ExamineSelectionState);
        }
        
        public void OnPassPressed()
        {
            _combatManager.StartNextTurn();
        }
    }
}
