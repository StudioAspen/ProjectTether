namespace _Scripts.Runtime.State_Machine
{
    public abstract class State<TContext>
    {
        private protected readonly StateMachine<TContext> _stateMachine;
        private protected readonly TContext _context;
        
        public State(StateMachine<TContext> stateMachine, TContext context)
        {
            _stateMachine = stateMachine;
            _context = context;
        }

        public abstract void Enter();
        public abstract void Exit();
        public abstract void Update();
        
        public void Dispose()
        {
            OnDispose();
            Exit();
        }
        private protected virtual void OnDispose() { }
    }
}