---
uid: lanternfall-saving
---

# Saving

The <xref:Lanternfall.World.SaveSystem> writes one JSON file per slot. Slot 0 is the autosave, written each time
the player rests at a shrine; slots 1–3 are manual saves.

## Making a component saveable

Implement <xref:Lanternfall.ISaveable> and return a serializable struct from
<xref:Lanternfall.ISaveable.CaptureState*>:

```csharp
public object CaptureState() => new SavedDoor { IsOpen = m_IsOpen };
public void RestoreState(string state) => m_IsOpen = JsonUtility.FromJson<SavedDoor>(state).IsOpen;
```

> [!IMPORTANT]
> A <xref:Lanternfall.ISaveable.SaveId> must never change after release, or existing saves lose that object's state.

## File format

```json
{
  "version": 4,
  "state": {
    "player/lantern": { "Oil": 142.5 },
    "shrine/mill-01": {},
    "health/Player": { "Value": 86 }
  }
}
```

The `version` is <xref:Lanternfall.World.SaveSystem.FormatVersion>. Older files are upgraded when loaded.
