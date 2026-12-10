# VietHoa: Vietnamese translation for PC Store Simulator Together

A BepInEx mod that adds **Tiếng Việt** to the game's language list and translates all 4,937 strings of
the game's built-in English locale table.

## Requirements

- PC Store Simulator Together (Steam)
- BepInEx 5 installed in the game folder (`BepInEx\core` and `winhttp.dll` present)

## Install

1. Copy the built `PCStoreVietHoa.dll` and `vi.tsv` into:

   ```
   <game folder>\BepInEx\plugins\PCStoreVietHoa\
   ```

2. Start the game, open **Settings > Language** and pick **Tiếng Việt**.

If Windows is set to Vietnamese, the game picks Tiếng Việt automatically on first launch. The choice is
stored in `PlayerPrefs` under the key `PcStore.Locale`.

## Uninstall

- Delete `BepInEx\plugins\PCStoreVietHoa`.
- Without the mod the game falls back to the Windows language (or English). To clear the saved choice,
  delete the `PcStore.Locale` value under
  `HKCU\Software\Sykes Games, Nightmare Studios\PC Store Simulator Together`.

## Editing the translation

- `vi.tsv` is a `key<TAB>value` table, UTF-8 without BOM, LF line endings, Unicode NFC.
- In values, `\n` is a newline, `\t` a tab and `\\` a backslash.
- The mod reads the `vi.tsv` next to `PCStoreVietHoa.dll` first and falls back to the copy embedded in
  the DLL. After editing, just restart the game; no rebuild is needed.
- Keep every value consistent with the English source:
  - the same placeholders (`{0}`, `{1:N0}`...). A line whose placeholders do not exist in the English
    string, or whose braces are unbalanced, is skipped: the game shows English for it and a warning is
    written to `BepInEx\LogOutput.log`;
  - the same rich-text tags `<...>` and the same number of `\n`;
  - the same leading and trailing whitespace, because the game concatenates many `copy.*` strings;
  - runs of two or more spaces used as separators, and key hints containing `{n}` such as `[{0}]`.
- Keep fictional brand and product names (Sans, IronLine, Vyper, FrostCore, PulseX, Kryon...) and the
  app names Tradeyard and Virus Remover untranslated.

### Glossary

| English | Tiếng Việt |
| --- | --- |
| bench / workbench | bàn làm việc |
| checkout / till | quầy thu ngân |
| trade-in | thu cũ |
| Free build | Chế độ tự do |
| Tech Support desk | quầy Hỗ trợ Kỹ thuật |
| Workshop USB | USB xưởng |
| Load test | Kiểm tra tải |
| Tune | Tinh chỉnh |
| milestone | cột mốc |
| reputation | danh tiếng |
| build sheet | bảng cấu hình |

## Build from source

```bat
build.bat
```

The script builds the Release configuration and copies `PCStoreVietHoa.dll` and `vi.tsv` into
`BepInEx\plugins\PCStoreVietHoa\` of the game folder (by default two levels above this folder; pass
another game folder as the first argument).

## Notes

- The translation started as machine translation of the game's English text. Version 1.1.0 proofread
  about 2,000 lines: wrong word senses (bench, drive, side panel, Free build...), consistent terminology,
  and preserved whitespace in concatenated strings. Some long dialogue lines may still read stiffly.
- The DreamOS screen (the sample app inside the toy computer, if present) has its own localization system
  and is not covered by this table.
- The mod only replaces displayed text; it does not modify any game files.
