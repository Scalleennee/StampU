# StampU

Batch-check and edit SPDS title blocks in AutoCAD model space.

[Download StampU.dll](https://github.com/Scalleennee/StampU/releases/download/v1.0.2-beta.1/StampU.dll) · [Русский](README.md) · [Report an issue](https://github.com/Scalleennee/StampU/issues)

## Quick start

1. Use Windows x64, full AutoCAD 2023 and SPDS GraphiCS 2023 x64. Start with a copy of your DWG. Restart AutoCAD if an older version is loaded.
2. Place the DLL in a trusted folder and load it with `_NETLOAD`.
3. In Model space run `STAMPU` or `ШТАМП`. Select native SPDS formats from one drawing set and press Enter. Plain rectangles and exploded objects are unsupported.
4. Diagnostics run automatically. Review the sheet order, starting number, total count and suggested titles. Sheets are numbered left to right, top row first. Disable total recalculation for partial selections. First-sheet-only mode clears the count on other sheets.
5. Edit individual fields or copy a value across available title blocks. Review and confirm changes, then check the drawing before saving manually.

Use `STAMPUCHECK` for a read-only scan of the entire model. Remove project details from logs before sharing.

## Build

Adjust installation paths in `src/Build.ps1` and run it in Windows PowerShell. Autodesk and CSoft libraries are required locally and are not redistributed. Run `tests/RunTests.ps1` for standalone logic tests. Version 1.0.2 passed 916 checks. In-host verification is pending.

[MIT license](LICENSE)
