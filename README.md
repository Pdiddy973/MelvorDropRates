# Drop Rate

![Drop Rate in Both mode: a monster's drop table with chances such as 6.84% (1/15), and Mining and Woodcutting reward icons with 0.30% (1/333) centred over them](docs/nexus-main.png)

> [!WARNING]
> **Deprecated: this mod is no longer needed.** Melvor Idle 2 shows drop rates itself since v0.11.9-alpha, so this mod gets no more updates.

It showed drop chances as a percent like the game ("0.13%"), as a rate ("1/750"), or both ("0.13% (1/750)").

## Features

- Worked on drop tables (monsters, dungeons, chests and Thieving), drop icons, skill Output tables and skill reward icons.
- The style was picked in the Drop Rate window (Mods button in the top bar, or F1).

## Notes

- If you still have this mod, you can remove it.
- The source stays on GitHub for reference.

## Install

There is no need to install this mod anymore.

To uninstall, delete `mods\DropRate` from the game folder (Steam > right-click Melvor Idle 2 > Manage > Browse local files).

## Links

- [Nexus Mods](https://www.nexusmods.com/melvoridle2/mods/102)
- [Releases](https://github.com/Pdiddy973/MelvorDropRates/releases)

## Changelog

See [CHANGELOG.md](CHANGELOG.md).

## More

<details>
<summary>How it works</summary>

The rate is 1 divided by the chance, rounded to a whole number from 10 on ("1/1,000") and to one decimal below that ("1/1.3"). The percent is the game's own, with the same decimals.

The choice is kept in `mods\DropRate\settings.json` and applies at once to every chance on screen. Chances under 0.01% on a drop icon, which the game shows as "< 0.01%", read "< 1/10,000".

</details>

<details>
<summary>Translations</summary>

The mod's own texts can be shown in other languages; item and skill names always come from the game. A language is a file in `lang/` next to the mod, named by its code (`de.json`, `pt-BR.json`). The mod uses the game's language when it has a file for it, and English otherwise. To pick another language, put its code in a file `language.txt` next to the mod, for example `mods\DropRate\language.txt` holding `de`.

To add or fix a language, copy [`lang/en.json`](lang/en.json) and translate the text on the right of each line, keeping `{0}`, `{1}` and the like. A line you leave out shows in English. Then [open a translation issue](https://github.com/Pdiddy973/MelvorDropRates/issues/new?template=translation.yml) with the file, or a pull request that adds it to `lang/`.

For developers: every text shown in the game goes through `Lang.T("...")`. After adding or changing one, run `python3 .github/check-lang.py --update` to rewrite `lang/en.json`. The Build workflow runs the same check without `--update` and fails when a file is out of date or a translation is broken.

</details>

<details>
<summary>Build from source</summary>

Needs the game, Melvor Mod Loader and the .NET 10 SDK.

```powershell
dotnet build -c Release
```

The DLL goes straight to `<game>\mods\DropRate\`. If the game is in another Steam library, add `-p:GameDir="D:\SteamLibrary\steamapps\common\Melvor Idle 2"`. Close the game first, because it locks the DLL.

To make a release zip in `dist\`:

```powershell
powershell -File package.ps1
```

Without the game installed (Linux, macOS or GitHub Actions), build against the stand-in assemblies in `refs/`. They hold only the names the mod uses, with no game code, and give the same DLL:

```bash
bash refs/build-refs.sh
dotnet build -c Release -p:GameDir="$PWD/refs/game" -p:OutputPath="$PWD/build/"
```

</details>

<details>
<summary>After a game update</summary>

The mod reads the game's private drop chance labels. If a game update renames them, the chances stay as the game shows them (and the mod writes one line to `MelvorModLoader.log` if something fails), so the game keeps working. Open an issue if that happens.

</details>

## Credits

Thanks to everyone who used it! Made with the help of Claude, Anthropic's AI assistant. Built on Melvor Mod Loader by falorfrozen.

## License

MIT. Not affiliated with Games by Malcs or Jagex; includes none of the game's files.
