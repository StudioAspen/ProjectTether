namespace _Scripts.Runtime.Combat.Combat_Actions
{
    /// <summary>
    /// Starts as an empty group that accepts hit, heal, and death reactions as the owning action completes.
    /// The sequence waits until the group stops accepting reactions and every joined reaction finishes.
    /// </summary>
    public sealed class ActionReactionGroup : JoinedCombatAction
    {
        /// <summary>
        /// Creates an empty group that stays open until its owning action finishes adding reactions.
        /// </summary>
        public ActionReactionGroup() : base(acceptsMoreActions: true) { }

        /// <summary>
        /// Adds a reaction to the group and starts it immediately if the group has already started.
        /// </summary>
        public void Join(CombatAction action) => AddJoinedAction(action);

        /// <summary>
        /// Closes the group to new reactions and completes it once all existing reactions have finished.
        /// </summary>
        public void StopAcceptingReactions() => StopAcceptingActions();
    }
}
