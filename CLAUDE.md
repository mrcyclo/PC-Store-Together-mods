# PC Store Simulator Together - Mods

Source code for BepInEx 5 mods for PC Store Simulator Together (Unity 6, Mono).
Each mod is its own subfolder (currently `VietHoa/`) with its own `.csproj`, `build.bat` and `README.md`.
Everything in the repo is written in English, except translation data such as `VietHoa/vi.tsv`.

## Environment
- The repo must sit at `<game folder>\mods_src`: projects reference assemblies through
  `..\..\BepInEx\core\` and `..\..\PC Store Simulator Together_Data\Managed\`.
- Target `netstandard2.1`, build with the .NET SDK. Each mod's `build.bat` builds Release and copies the
  DLL and data files into `BepInEx\plugins\<ModName>\`.
- Runtime log: `..\BepInEx\LogOutput.log`.
- Inspect game code with `ilspycmd` on `Assembly-CSharp.dll`, output to a temp folder (never into the repo).
  Assets are packed in `data.unity3d` and can be read with UnityPy.
- Never modify game files; all changes go through Harmony patches or the mod's own data.

## VietHoa mod
- `vi.tsv`: `key<TAB>value`, UTF-8 without BOM, LF, Unicode NFC, escapes `\n`, `\t`, `\\`.
- The key set must match the game's `Locale_en` table exactly. Every value keeps, relative to English:
  placeholders `{0}`, tags `<...>`, the number of `\n`, leading and trailing whitespace (many `copy.*`
  strings are concatenated), runs of 2+ spaces used as separators, and key hints with `{n}` such as `[{0}]`.
- Follow the glossary in `VietHoa/README.md`.
- Bump `Version` in both `Plugin.cs` and the `.csproj` for notable behavior or data changes.

## Workflow
Use the matching superpowers skill, with these overrides (they take precedence over the skill):
- **Spec:** write the design file but do not wait for approval. Ask only when it departs from what was
  agreed or has a trade-off you cannot decide, and ask about those points only.
- **Plan:** write the plan file; in chat show only a summary (goal, main steps, files to change, risks)
  and wait for approval. After approval, pick the execution approach yourself without asking again.
- **Small tasks** (a few lines, config, a bug with an obvious cause): just do them, no spec or plan.
- **Tests:** only for pure logic (for example parsing or validating `vi.tsv`). Do not force tests for code
  that only runs inside the game.
- **Bugs:** always find the root cause before fixing.

## Git
- Default branch is `develop`. Work on the current branch; do not create branches unless asked.
- **Never push without permission.** No force push, no rewriting existing history.
- Commit without asking. One logical change per commit, ideally under ~150 changed lines (data files such
  as `vi.tsv` excepted). Keep refactors/formatting, logic, tests and config in separate commits. When done,
  list the commits created.
- Commit messages in English, under 100 characters, prefixed with the mod name when it applies, for
  example `VietHoa: fix trailing newlines`.

## Writing
- Never use the em dash (U+2014) anywhere: code, data, comments, commits, chat.
- If a value or piece of information is missing, leave it out; do not write "-", "N/A" or placeholders.

## C# code style
- Guard clauses at the top of a method so the main flow stays flat.
- Always use `{ }` for `if`/`else`/`while`/`for`/`foreach` bodies. Exception: a body that is only
  `return`, `break`, `continue` or `throw` may stay on one line:
  `if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));`
- Complex conditions: extract guard clauses, named booleans or methods; mandatory from about five
  conditions or deeply nested `&&`/`||`.
- Three or more `&&`/`||`, or a long line: one operand per line, operator at the start of the line,
  closing `)` on its own line; wrap each group in `( )` when mixing `&&` and `||`.

```csharp
if (
    locale != null
    && locale.entries != null
    && (locale.code == "en" || locale == catalog.Fallback)
)
{
    Inject(locale);
}
```

- Multi-line arguments: closing `)` on its own line, aligned with the opening line; chained calls go after it.
- Always write explicit access modifiers (`public`, `private`, `internal`...) on methods, fields,
  properties and constants.
- Comments: as few as possible, in English. Only explain what the code cannot say (game behavior, data
  formats, workarounds). No change history, no region dividers, no commented-out code, TODOs only when
  asked. Update comments together with the code.
- Use one blank line between logical sections (validate, prepare, process, return) and around multi-line
  blocks; no blank line right after `{` or before `}`, never two blank lines in a row.
