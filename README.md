# PC Store Simulator Together - Mods

Source code for BepInEx 5 mods for PC Store Simulator Together.

## Mods

| Folder | Description |
| --- | --- |
| [VietHoa](VietHoa/README.md) | Adds Vietnamese (Tiếng Việt) to the game's language list |

## Layout

Clone this repo into the game folder as `mods_src`:

```
<game folder>\
  BepInEx\
  PC Store Simulator Together_Data\
  mods_src\          <- this repo
    VietHoa\
    <other mods>\
```

Each mod lives in its own folder with its own `.csproj`, `build.bat` and `README.md`. Projects reference
the game and BepInEx assemblies through the relative path `..\..\`, so the repo must sit at
`<game folder>\mods_src` to build.

## Requirements

- .NET SDK (tested with .NET 10)
- BepInEx 5 installed in the game folder

See each mod's README for build and install steps.

## Contributing

Pull requests are welcome. Target the `develop` branch, keep one logical change per commit, and write
commit messages in English prefixed with the mod name, for example `VietHoa: fix trailing newlines`.
