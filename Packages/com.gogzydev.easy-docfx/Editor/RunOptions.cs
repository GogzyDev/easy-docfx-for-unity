namespace EasyDocFX
{
    /// <summary>
    /// How one run differs from its profile's settings: what batchmode and the Unity CLI can override for a single
    /// run without editing the saved profile.
    /// </summary>
    internal sealed class RunOptions
    {
        /// <summary>Where the site goes, relative to the project; empty keeps the profile's.</summary>
        public string OutputFolder = "";

        /// <summary>Fail on warnings even if the profile doesn't.</summary>
        public bool WarningsAsErrors;

        /// <summary>Only write the manifest, for a build that runs elsewhere; see <see cref="Collector.MakePortable"/>.</summary>
        public bool CollectOnly;

        public bool OpenWhenDone;

        /// <summary>Whether a dialog may ask before downloads. Without it, a run that needs one the user hasn't allowed fails.</summary>
        public bool CanAsk = true;
    }
}
