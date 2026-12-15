namespace Lanternfall.AI
{
    /// <summary>
    /// One state of an <see cref="EnemyBrain"/>, such as <see cref="PatrolState"/> or <see cref="ChaseState"/>.
    /// </summary>
    /// <remarks>
    /// States are plain objects shared by every enemy of a kind, so they keep per-enemy data on the brain,
    /// never in fields. See <a href="xref:lanternfall-enemy-ai">Enemy AI</a>.
    /// </remarks>
    public interface IEnemyState
    {
        /// <summary>Called when the brain switches to this state.</summary>
        /// <param name="brain">The enemy.</param>
        void Enter(EnemyBrain brain);

        /// <summary>Called every frame while active.</summary>
        /// <param name="brain">The enemy.</param>
        /// <returns>The state to switch to, or <c>this</c> to stay.</returns>
        IEnemyState Tick(EnemyBrain brain);

        /// <summary>Called when the brain leaves this state.</summary>
        /// <param name="brain">The enemy.</param>
        void Exit(EnemyBrain brain);
    }
}
