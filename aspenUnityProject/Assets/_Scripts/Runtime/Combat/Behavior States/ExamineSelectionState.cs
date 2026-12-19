using System;
using System.Collections.Generic;
using _Scripts.Runtime.Combat.Tiles;
using _Scripts.Runtime.State_Machine;

namespace _Scripts.Runtime.Combat.Behavior_States
{
    public class ExamineSelectionState : TileSelectionState
    {
        public bool IsExamining { get; private set; }

        private protected override bool UIInputEnabled => IsExamining;
        private protected override bool TileSelectInputEnabled => !IsExamining;

        /// <summary>
        /// Invoked when examination starts or is reset, including on state entry and exit,
        /// with the examination state and selected tile.
        /// </summary>
        public event Action<(bool isExamining, Tile selectedTile)> OnExamineStateChanged = delegate { };
        
        public ExamineSelectionState(StateMachine<CombatManagerBehavior> stateMachine, CombatManagerBehavior context) : base(stateMachine, context)
        {
        }

        public override void Enter()
        {
            base.Enter();
            
            SetExamineState(false);
        }

        public override void Exit()
        {
            base.Exit();
            
            SetExamineState(false);
        }

        private void SetExamineState(bool isExamining)
        {
            IsExamining = isExamining;
            OnExamineStateChanged?.Invoke((isExamining, SelectedTile));
            
            UpdateActiveInputs();
        }

        public void CancelExamine()
        {
            if (!IsExamining)
                return;
            
            SetExamineState(false);
        }

        private protected override void Confirm()
        {
            if (IsExamining)
                return;
            
            SetExamineState(true);
        }

        private protected override IEnumerable<Tile> GetCandidateTiles()
        {
            return _context.CombatManager.Tiles.Values;
        }
        
        private protected override bool IsTileSelectable(Tile neighborTile)
        {
            return true;
        }
    }
}
