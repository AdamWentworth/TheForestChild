# Developing The Forest Child

[Back to the game](../README.md) · [Scene route](#scene-route) · [Controls](#controls) · [Windows build](#windows-build) · [History](#project-history)

## Open the project

1. Follow the [asset guide](ASSETS.md) to restore the private files. Opening Unity first can create replacement settings and metadata.
2. Add the repository root to Unity Hub. Use [Unity 6000.0.56f1](../ProjectSettings/ProjectVersion.txt), revision `9c7b5e468860`. Keep the [package manifest](../Packages/manifest.json) and [lockfile](../Packages/packages-lock.json) together.
3. Once the packages have imported, open [Prologue](../Assets/Scenes/Prologue.unity) and press **Play**. Advance with Space. The camera should settle behind Nemu in the hub.

## Scene route

Follow scene names when tracing the game. The [build list](../ProjectSettings/EditorBuildSettings.asset) puts the boss arena before the tree interior, but the scene triggers lead through the interior first.

| In play order | What to look for | Related code |
| --- | --- | --- |
| [Prologue](../Assets/Scenes/Prologue.unity) | The Great Mother Tree and Sage Seed narrate ten illustrations. | [Typewriter](../Assets/Scripts/AutoTypewriter.cs) and [slideshow](../Assets/Scripts/SlideshowController.cs) |
| [TreeHub 1](../Assets/Scenes/TreeHub%201.unity) | Talk to the seedlings, learn abilities and reach the tree entrance. | [Mother Tree introduction](../Assets/Scripts/MotherTreeIntroController.cs) and [skills](../Assets/Scripts/SkillManager.cs) |
| [InsideMotherTree](../Assets/Scenes/InsideMotherTree.unity) | Move blocks, redirect water and carry seed fragments to the altars. | [Launch flowers](../Assets/Scripts/LaunchFlower.cs), [pipes](../Assets/Scripts/PipeTransport.cs) and [altars](../Assets/Scripts/AltarCompletionManager.cs) |
| [BossBattle](../Assets/Scenes/BossBattle.unity) | Read the spider’s jump and charge warnings and draw it into the light. | [Spider controller](../Assets/Scripts/Enemy/SpiderBossController.cs) and [boss lighting](../Assets/Scripts/BossVolumeLightManager.cs) |

Use **TreeHub 1** for the playable hub. The older `TreeHub.unity` entry is disabled.

## Controls

The [player action map](../Assets/Scripts/InputActions.inputactions) defines the bindings below. Gamepad labels follow the Xbox layout. Abilities become available as Nemu learns them.

| Action | Keyboard and mouse | Gamepad |
| --- | --- | --- |
| Move and look | WASD and mouse | Left and right sticks |
| Reveal text, then advance | Space or Enter | A |
| Jump or toggle Leaf Glide in midair | Space | A |
| Talk, interact or move a block | E | X |
| Lock on | Middle click | Left trigger |
| Cycle targets | Right click for next | Left or right bumper |
| Throw a seed | Hold left click to charge, release to throw | Right trigger |
| Switch seed type | Q | D-pad right |
| Latch onto a vine | F | Y |
| Grow a nearby beanstalk | R | B |

Dialogue also uses [Submit](../ProjectSettings/InputManager.asset). When changing bindings, check both [narration](../Assets/Scripts/AutoTypewriter.cs) and [in-game dialogue](../Assets/Scripts/GameplayDialog.cs).

## Windows build

With Windows Build Support installed, use **File → Build Profiles** and select Windows x86-64. Keep the four enabled scenes in the existing build configuration. Build to a separate folder such as `Builds/Windows`. Keep the executable, player libraries and data folder together.

> [!IMPORTANT]
> The original editor predates Unity’s [security fix for CVE-2025-59489](https://unity.com/security/sept-2025-01). For each new Windows build made with this editor, follow [Unity’s patching instructions](https://unity.com/security/sept-2025-01/remediation) and retest the patched player before sharing. Patching one player leaves subsequent builds unchanged.

### What has been checked

A private Windows x64 build of the original project at changeset 253 used Unity Application Patcher 1.3.3. The extracted build reached **TreeHub 1** from the prologue in a Direct3D 11 batch run. Interactive controls, puzzle completion and the boss encounter still need playtesting.

The hub log identified three things to check on the next run.

- **Navigation.** Seven agents failed to initialize on a valid NavMesh. The privately restored hub navigation asset matched the original export. Check enemy spawn positions and agent types.
- **Collisions.** Unity warned about mesh colliders on terrain and a mesh with over two million triangles. Check for missed collisions around the terrain.
- **Enemy groups.** `Spider1` had no group assigned. Confirm whether it should alert nearby enemies.

## Gameplay captures

The README shows the [mushroom crossing](assets/gameplay/mushroom-glide.gif) in **TreeHub 1**, the [waterway puzzle](assets/gameplay/waterway.gif) in **InsideMotherTree** and the [spider encounter](assets/gameplay/spider-boss.gif) in **BossBattle**.

The mushroom clip starts on the first of three caps with Leaf Glide unlocked. Scripted gamepad inputs guide Nemu across both gaps in one continuous take. Two more clips show the [forest glide](assets/gameplay/leaf-glide.gif) and [launch flower](assets/gameplay/launch-flower.gif) in the hub.

For the waterway clip, the capture script seeded the four outer dirt blocks before recording. Nemu’s throw hits the last block at the junction. The game’s [block script](../Assets/Scripts/SeedDestroyDirtBlock.cs) removes it and the [waterway simulation](../Assets/Scripts/Waterway.cs) fills both branches.

A separate copy of the Windows prototype ran scripted inputs through Unity’s Input System. The capture script set Nemu’s starting position, unlocked abilities and framed the action without the HUD. The clips were resized, color adjusted and encoded at 15 frames per second. The tree interior and arena were brightened to make the water and spider easier to see. These short sequences skip normal progression and do not establish that the game can be completed.

## Project history

[uvcs-253](https://github.com/AdamWentworth/TheForestChild/tree/uvcs-253) marks the public source at the last Unity Version Control changeset on December 9, 2025. All 253 changesets retain their original order, messages, author and committer fields, and timestamps. Filtering changes the Git object IDs. Of those changesets, 232 contain public file changes. The other 21 preserve the messages for changes confined to private files.

The public history includes 56 current C# scripts, ten scenes and 45 prefabs. Unity objects can reference resources by GUID even when the resource files are private. The [restore tool](../tools/game_assets.py) pairs this version of the public project with the files listed in the [manifest](../config/assets/manifest.json). Historical checkouts are useful for tracing development. The depot targets the final project.

The GitHub contributor graph can omit empty commits. To inspect all five authors and all 253 changesets locally, run `git shortlog -sn uvcs-253`.
