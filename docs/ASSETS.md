# Project assets

[The Forest Child](../README.md) · [Development guide](DEVELOPMENT.md) · [Manifest](../config/assets/manifest.json)

The public tree contains game logic, level layouts, input maps and selected prefabs. Private storage supplies the art, sound, animation, terrain, fonts, imported packages, four scripts with overlaps to package examples, the original player settings and matching Unity metadata. **Restore the files with Unity closed.** A public clone alone cannot compile or run the complete game.

## Check a public clone

Run the commands from the repository root with Python 3.10+ and Git. The tool uses the Python standard library. It does not download files.

```sh
python tools/game_assets.py check
```

This validates the [file list](../config/assets/private-files.sha256) against its manifest, checks the Git index and verifies that Git ignores every private path. The list contains a SHA-256 digest, byte count and relative path for each file. It contains no download links.

## Restore a working project

With access to the private depot, run the following on Windows.

```powershell
python tools/game_assets.py restore
python tools/game_assets.py verify
```

The default Windows depot is `D:\ProjectData\Games\TheForestChild`. On any platform, use `--depot PATH` or set `TFC_DEPOT` to choose a different directory outside the checkout. The tool checks the entire source and destination before copying missing files. It will stop on a mismatch. Save local edits separately before resolving a conflict. The verify command compares the local private files to the recorded snapshot without requiring depot access.

After verification, [open the project in Unity](DEVELOPMENT.md#open-the-project). Keep each asset and its original `.meta` together so scene references resolve correctly.

### Prepare a depot on another machine

Maintainers who already have a complete, authorized copy of changeset 253 can prepare a depot from it. Use actual file contents, including hydrated Git LFS objects. Point `--source` at the folder containing `Assets`, `Packages` and `ProjectSettings`.

```powershell
python tools/game_assets.py prepare --source "D:\Private\CompleteProject" --depot "D:\ProjectData\Games\TheForestChild"
```

The tool checks the source against the recorded digests and copies only the listed files. It leaves the source untouched. The public repository has no dependency on Git LFS.

## Keeping changes separate

The [ignore rules](../.gitignore) exclude new files under the Unity project directories by default. Git continues tracking edits to existing public files. Review new original code and its metadata before adding the specific paths. Avoid staging entire Unity folders. Check `git diff --cached --stat` and rerun `python tools/game_assets.py check` before pushing.

The manifest covers the private files at changeset 253. If a later edit changes a private file, verification reports the difference. Keep subsequent private revisions separate from the published baseline.

## Credits and usage

See the [team credits](../README.md#team) for design, programming, world building and music. Cyrus Villaruz composed the four pieces of music. Adam Wentworth mixed the score, designed the eight sound effects and created the wooden dialogue frame.

The README includes four reduced illustrations from the prologue and three [gameplay clips](DEVELOPMENT.md#gameplay-captures) from the Windows prototype. The original slides, models, textures and audio files stay in private storage.

The [Nemu icon](assets/branding/nemu.png) and [title lettering](assets/branding/wordmark.png) are separate transparent images. The icon is based on [Nemu in the prologue](assets/readme/mother-tree.jpg) and also comes in [Windows ICO format](assets/branding/nemu.ico) at seven sizes from 16 to 256 pixels. The [original title design](assets/branding/the-forest-child.png) remains available as an alternate. All three portfolio graphics were created with OpenAI’s image generation tool.

The release includes references to models sourced from Meshy and packages from the Unity Asset Store. The referenced packages retain their respective terms. See the [Unity Asset Store terms](https://unity.com/legal/as-terms) and [distribution FAQ](https://assetstore.unity.com/browse/eula-faq). No blanket reuse license is granted for the team’s code, artwork or third-party content.
