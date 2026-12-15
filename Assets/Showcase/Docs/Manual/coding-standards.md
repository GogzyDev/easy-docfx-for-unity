# Coding standards

- Fields are `m_Name`, static fields `s_Name`, constants `PascalCase`.
- Every public type and member has an XML comment. This site is built from them, so write them for the next
  programmer, not for the compiler.
- Serialized fields are private with `[SerializeField]` and a `[Tooltip]`; expose them through read-only properties.
- No `FindObjectOfType` in `Update`. Cache references in `Awake`.
- Gameplay code never reads input directly; see <xref:Lanternfall.Player.PlayerInputReader>.
