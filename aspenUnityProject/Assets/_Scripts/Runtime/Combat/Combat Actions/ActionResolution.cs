using System;

namespace _Scripts.Runtime.Combat.Combat_Actions
{
    /// <summary>
    /// Tracks asynchronous work belonging to one combat action. Register work during
    /// resolution, then close registration after all initial effects have been applied.
    /// </summary>
    public sealed class ActionResolution
    {
        private int _pending;
        private bool _registrationClosed;

        public bool IsComplete { get; private set; }

        public event Action OnCompleted;

        /// <summary>Returns an idempotent callback that releases this piece of work.</summary>
        public Action Register()
        {
            if (_registrationClosed)
                throw new InvalidOperationException("Register work before registration is closed.");

            _pending++;
            bool completed = false;

            return () =>
            {
                if (completed)
                    return;

                completed = true;
                _pending--;
                TryComplete();
            };
        }

        public void CloseRegistration()
        {
            _registrationClosed = true;
            TryComplete();
        }

        private void TryComplete()
        {
            if (!_registrationClosed || _pending > 0 || IsComplete)
                return;

            IsComplete = true;
            Action callback = OnCompleted;
            OnCompleted = null;
            callback?.Invoke();
        }
    }
}
