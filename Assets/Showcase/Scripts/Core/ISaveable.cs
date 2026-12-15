namespace Lanternfall
{
    /// <summary>
    /// A component whose state is written to the save file and restored on load.
    /// </summary>
    /// <remarks>
    /// The save system finds every <see cref="ISaveable"/> in the loaded scenes and stores what
    /// <see cref="CaptureState"/> returns under its <see cref="SaveId"/>. See <a href="xref:lanternfall-saving">Saving</a>.
    /// </remarks>
    public interface ISaveable
    {
        /// <summary>A key that is unique in the scene and stable between builds.</summary>
        string SaveId { get; }

        /// <summary>Returns the state to save. It must be serializable with <see cref="UnityEngine.JsonUtility"/>.</summary>
        /// <returns>The state, or <c>null</c> to save nothing.</returns>
        object CaptureState();

        /// <summary>Restores state previously returned by <see cref="CaptureState"/>.</summary>
        /// <param name="state">The saved state as JSON.</param>
        void RestoreState(string state);
    }
}
