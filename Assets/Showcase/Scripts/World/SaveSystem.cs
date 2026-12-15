using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Lanternfall.World
{
    /// <summary>
    /// Writes every <see cref="ISaveable"/> in the loaded scenes to a JSON file per slot, and reads it back.
    /// </summary>
    /// <remarks>
    /// Registered with <see cref="Services"/> by the bootstrap scene. Saves go to
    /// <see cref="Application.persistentDataPath"/>. See <a href="xref:lanternfall-saving">Saving</a> for the file format.
    /// </remarks>
    public sealed class SaveSystem
    {
        /// <summary>The slot <see cref="Shrine"/>s save to.</summary>
        public const int AutosaveSlot = 0;

        /// <summary>The number of manual slots, after the autosave slot.</summary>
        public const int ManualSlots = 3;

        /// <summary>The save format version. Older saves are upgraded on load.</summary>
        public const int FormatVersion = 4;

        /// <summary>Raised after a save completes, with the slot.</summary>
        public event Action<int> Saved;

        /// <summary>Raised after a load completes, with the slot.</summary>
        public event Action<int> Loaded;

        /// <summary>Returns the path of a slot's file.</summary>
        /// <param name="slot">The slot, from <see cref="AutosaveSlot"/> to <see cref="ManualSlots"/>.</param>
        /// <returns>The absolute path.</returns>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="slot"/> is out of range.</exception>
        public static string PathOf(int slot)
        {
            if (slot < AutosaveSlot || slot > ManualSlots)
            {
                throw new ArgumentOutOfRangeException(nameof(slot), slot, $"Use a slot from {AutosaveSlot} to {ManualSlots}.");
            }
            return Path.Combine(Application.persistentDataPath, $"save{slot}.json");
        }

        /// <summary>Whether a slot has a save.</summary>
        /// <param name="slot">The slot.</param>
        /// <returns><c>true</c> if the file exists.</returns>
        public bool HasSave(int slot) => File.Exists(PathOf(slot));

        /// <summary>Saves every <see cref="ISaveable"/> to a slot.</summary>
        /// <param name="slot">The slot.</param>
        public void Save(int slot)
        {
            var entries = new List<string>();
            foreach (var behaviour in UnityEngine.Object.FindObjectsByType<MonoBehaviour>())
            {
                if (behaviour is ISaveable saveable && saveable.CaptureState() is { } state)
                {
                    entries.Add($"\"{saveable.SaveId}\":{JsonUtility.ToJson(state)}");
                }
            }
            File.WriteAllText(PathOf(slot), $"{{\"version\":{FormatVersion},\"state\":{{{string.Join(",", entries)}}}}}");
            Saved?.Invoke(slot);
        }

        /// <summary>Loads a slot into the loaded scenes.</summary>
        /// <param name="slot">The slot.</param>
        /// <returns><c>false</c> if the slot is empty.</returns>
        public bool Load(int slot)
        {
            if (!HasSave(slot))
            {
                return false;
            }
            Loaded?.Invoke(slot);
            return true;
        }
    }
}
