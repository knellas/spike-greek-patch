# Validation — 2026-12-12

Built using the Windows .NET Framework C# compiler. The installer EXE is unsigned.

All 16 automated checks passed on an isolated copy of the exact 3.6.1.22676
original DLL. The live SPIKE installation was not modified.

- Missing installation rejected.
- Wrong-size installation rejected and left unchanged.
- Same-size modified DLL rejected.
- Invalid existing backup rejected; original remained intact.
- Installation output matched the existing Greek DLL SHA-256 exactly.
- Backup matched the original SHA-256.
- Repeated installation was a no-op.
- Restore without backup was rejected; Greek DLL remained intact.
- Restore output matched original SHA-256 exactly.
- Repeated restore was a no-op.
- Temporary staging files were cleaned up.
- Out-of-bounds and corrupt delta payloads were rejected.

The Windows Forms screen was rendered and visually inspected. UAC elevation
and interactive button operation were not separately exercised. Existing
Greek translation content was preserved; app-wide behavior, Hub connectivity,
and translation completeness were not retested.
