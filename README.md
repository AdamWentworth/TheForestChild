<h1 align="center">
  <img src="docs/assets/branding/nemu.png" width="18%" align="middle" alt="Nemu"><img src="docs/assets/branding/the-forest-child.png" width="58%" align="middle" alt="The Forest Child">
</h1>

<p align="center">
  A 3D puzzle platformer about a tiny seedling on a quest to save the tree that gave it life.
</p>

<p align="center">
  <a href="ProjectSettings/ProjectVersion.txt"><img src="https://img.shields.io/badge/Unity-6000.0.56f1-456F41?logo=unity&amp;logoColor=white&amp;labelColor=21382D" alt="Unity 6000.0.56f1"></a>
  <a href="Assets/Scripts"><img src="https://img.shields.io/badge/C%23-Gameplay-67518A?labelColor=21382D" alt="C# gameplay"></a>
  <a href="Packages/manifest.json"><img src="https://img.shields.io/badge/Rendering-URP-397673?labelColor=21382D" alt="Universal Render Pipeline"></a>
  <a href="docs/DEVELOPMENT.md#windows-build"><img src="https://img.shields.io/badge/Windows-Prototype-997019?labelColor=21382D" alt="Windows prototype"></a>
</p>

<p align="center">
  <a href="#gameplay">Gameplay</a> ·
  <a href="#team">Team</a> ·
  <a href="#illustrated-prologue">Prologue</a> ·
  <a href="#source-tour">Source tour</a> ·
  <a href="#project-setup">Setup</a>
</p>

<p align="center">
  <a href="docs/assets/gameplay/mushroom-glide.gif"><img src="docs/assets/gameplay/mushroom-glide.gif" width="640" alt="Nemu jumps from a red mushroom, glides onto the next cap and opens the leaf again to reach a seedling on the third."></a>
</p>

## Gameplay

The Blight has reached the roots of the Great Mother Tree. From her last bloom comes **Nemu**, a seedling small enough to ride a leaf. With **Leaf Glide**, you can jump from a mushroom cap, open your leaf in midair and steer toward the next one. Reach the seedling waiting above to learn how to throw seeds.

<p align="center">
  <a href="docs/assets/gameplay/waterway.gif"><img src="docs/assets/gameplay/waterway.gif" width="48%" alt="Nemu throws a seed at the last dirt block. Water fills the channel in both directions."></a>
  <a href="docs/assets/gameplay/spider-boss.gif"><img src="docs/assets/gameplay/spider-boss.gif" width="48%" alt="Nemu charges a glowing seed, throws it at the giant spider and jumps aside."></a>
</p>

Inside the tree, a well-aimed seed clears the last dirt block and sends water down both branches of the channel. In the spider’s lair, the same throw only works if you lure the spider into a shaft of light first.

[Controls](docs/DEVELOPMENT.md#controls) · [Scene guide](docs/DEVELOPMENT.md#scene-route) · [How the clips were captured](docs/DEVELOPMENT.md#gameplay-captures)

## Team

We built *The Forest Child* together from September to December 2025.

| Team member | Role and contributions |
| --- | --- |
| [Adam Wentworth](https://github.com/AdamWentworth) | **Creative director and game designer.** Created the original concept and designed the world. Led the team’s creative work, produced the sound effects and mixed the score. |
| [Adam Van Woerden](https://github.com/Adamdvw) | **Gameplay programmer.** Built Nemu’s controls, movement and abilities. Programmed how players jump, glide on leaves, swing from vines, climb beanstalks and charge up a seed throw. |
| [Elijah Fabon](https://github.com/Elijah-Fabon) | **Puzzle and level designer.** Designed and programmed every puzzle in the game. Built much of the Great Mother Tree’s interior around moving blocks and redirecting water. |
| [Cyrus Villaruz](https://github.com/CyrusVillaruz) | **Composer and enemy programmer.** Wrote the game’s four original tracks. Built the enemies and programmed their AI, including the spider boss’s jumps, charges and attack cues. |
| [Beck Harper](https://github.com/BeckHarper13) | **World designer and environment artist.** Sculpted the terrain and placed the foliage throughout the forest. Worked with Elijah to connect the levels into one continuous world. |

[Contributor graph](https://github.com/AdamWentworth/TheForestChild/graphs/contributors) · [253 original changesets](https://github.com/AdamWentworth/TheForestChild/commits/uvcs-253/) · [Project history](docs/DEVELOPMENT.md#project-history)

## Illustrated prologue

<p align="center">
  <a href="docs/assets/readme/mother-tree.jpg"><img src="docs/assets/readme/mother-tree.jpg" width="24%" alt="Nemu looks up at the Great Mother Tree in a sunlit clearing."></a>
  <a href="docs/assets/readme/blight.jpg"><img src="docs/assets/readme/blight.jpg" width="24%" alt="The Blight turns the eyes of forest animals violet."></a>
  <a href="docs/assets/readme/sage-seed.jpg"><img src="docs/assets/readme/sage-seed.jpg" width="24%" alt="Sage Seed, a bearded seedling with two green leaves."></a>
  <a href="docs/assets/readme/seed-toss.jpg"><img src="docs/assets/readme/seed-toss.jpg" width="24%" alt="Nemu tosses a glowing seed at a creature affected by the Blight."></a>
</p>

The Great Mother Tree and Sage Seed tell the opening story across ten illustrations. Press **Space** once to finish a line of narration and again to move on. Even if you skip ahead halfway through a camera pan, the next illustration follows your place in the story.

[AutoTypewriter](Assets/Scripts/AutoTypewriter.cs) sends the current line number to [SlideshowController](Assets/Scripts/SlideshowController.cs). The controller fades between two image layers, each with its own camera framing. The [prologue scene](Assets/Scenes/Prologue.unity) ties the narration, illustrations and transition into the forest together.

## Source tour

| Game moment | Where to look |
| --- | --- |
| Sage Seed speaks and the camera turns toward the tree | [Dialogue](Assets/Scripts/GameplayDialog.cs) · [Camera focus](Assets/Scripts/CameraFollow.cs) · [Tree introduction](Assets/Scripts/MotherTreeIntroController.cs) |
| The Great Mother Tree changes form | [Crossfade](Assets/Scripts/MotherTreeFormCrossfade.cs) · [Forest hub](Assets/Scenes/TreeHub%201.unity) |
| Nemu leaps from a flower and catches a vine | [Launch flower](Assets/Scripts/LaunchFlower.cs) · [Vine latch](Assets/Scripts/VineLatchController.cs) |
| A seed clears a blockage and water spreads | [Seed impact](Assets/Scripts/SeedDestroyDirtBlock.cs) · [Dirt blocks](Assets/Scripts/DirtBlock.cs) · [Waterways](Assets/Scripts/Waterway.cs) |
| Nemu hits the spider in a beam of light | [Seed throw](Assets/Scripts/ThrowSeed.cs) · [Boss controller](Assets/Scripts/Enemy/SpiderBossController.cs) · [Light detection](Assets/Scripts/Enemy/BossHurtBox.cs) · [Arena](Assets/Scenes/BossBattle.unity) |

## Project setup

This public repository includes the C# scripts, Unity scenes and level layouts. **Running the game requires the [private project files](docs/ASSETS.md).** The Windows prototype has no public download yet.

To inspect the source and check the asset list, use Git and Python 3.10 or newer. This check works without Unity or access to the private files.

```sh
git clone https://github.com/AdamWentworth/TheForestChild.git
cd TheForestChild
python tools/game_assets.py check
```

For a working editor project, [restore and verify the private files](docs/ASSETS.md) **before** opening Unity **6000.0.56f1**. Start in [Prologue](Assets/Scenes/Prologue.unity).

[Development guide](docs/DEVELOPMENT.md) · [Windows build notes](docs/DEVELOPMENT.md#windows-build) · [Credits and usage](docs/ASSETS.md#credits-and-usage)
