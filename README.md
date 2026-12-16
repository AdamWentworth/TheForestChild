<p align="center">
  <a href="docs/assets/readme/mother-tree.jpg"><img src="docs/assets/readme/mother-tree.jpg" width="610" alt="Nemu, a tiny golden seedling, looks up at the Great Mother Tree in a sunlit clearing."></a>
</p>

<h1 align="center">The Forest Child</h1>

<p align="center">
  A 3D puzzle platformer by <strong>The Geckos</strong>.<br>
  Glide on a leaf, swing from vines and find a way inside the Great Mother Tree.
</p>

<p align="center">
  <a href="ProjectSettings/ProjectVersion.txt"><img src="https://img.shields.io/badge/Unity-6000.0.56f1-456F41?logo=unity&amp;logoColor=white&amp;labelColor=21382D" alt="Unity 6000.0.56f1"></a>
  <a href="Assets/Scripts"><img src="https://img.shields.io/badge/C%23-Gameplay-67518A?labelColor=21382D" alt="C# gameplay"></a>
  <a href="Packages/manifest.json"><img src="https://img.shields.io/badge/Rendering-URP-397673?labelColor=21382D" alt="Universal Render Pipeline"></a>
  <a href="docs/DEVELOPMENT.md#windows-build"><img src="https://img.shields.io/badge/Windows-Prototype-997019?labelColor=21382D" alt="Windows prototype"></a>
</p>

<p align="center">
  <a href="#into-the-forest">Gameplay</a> ·
  <a href="#how-the-prologue-works">Prologue</a> ·
  <a href="#source-tour">Source tour</a> ·
  <a href="#the-geckos">The Geckos</a> ·
  <a href="#project-setup">Setup</a>
</p>

> **Source portfolio** · Explore the C# scripts and Unity scenes here. Running the game requires the [private project files](docs/ASSETS.md). The Windows prototype has no public download yet.

## Into the forest

The Blight has reached the roots of the Great Mother Tree. Her final bloom gives life to **Nemu**, a seedling small enough to ride a leaf across a ravine. Talk to Sage Seed, grow a beanstalk to reach higher ground and catch a vine to swing across the gap.

<p align="center">
  <a href="docs/assets/readme/blight.jpg"><img src="docs/assets/readme/blight.jpg" width="32%" alt="The Blight turns the eyes of forest animals violet."></a>
  <a href="docs/assets/readme/sage-seed.jpg"><img src="docs/assets/readme/sage-seed.jpg" width="32%" alt="Sage Seed, a bearded seedling with a pair of green leaves."></a>
  <a href="docs/assets/readme/seed-toss.jpg"><img src="docs/assets/readme/seed-toss.jpg" width="32%" alt="Nemu tosses a glowing seed at a creature affected by the Blight."></a>
</p>

<p align="center"><em>The Blight, Sage Seed and Nemu’s seed toss, from the illustrated prologue.</em></p>

In the hub, a well-placed throw clears a blocked waterway. Inside the tree, connect three seeded dirt blocks to clear them together. In the spider’s arena, a seed only works when the spider steps into a shaft of pure light.

## How the prologue works

One button has two jobs. Press it while a line is appearing to finish the sentence. Press it again to move on. The illustration needs to follow the reader, even when they skip a line halfway through a camera pan.

[Adam Wentworth](https://github.com/AdamWentworth) built the sequence around a line index. [AutoTypewriter](Assets/Scripts/AutoTypewriter.cs) starts the line and signals [SlideshowController](Assets/Scripts/SlideshowController.cs). Two image layers let the next illustration fade in over the last one. Each slide can set its own start and end framing. The [prologue scene](Assets/Scenes/Prologue.unity) connects the narration, ten illustrations and the transition into the hub.

Adam also created the wooden dialogue frame and designed eight sound effects, from the two-bar footstep loop to the charge, throw and impact of a seed. The team composed four pieces of original music.

## Source tour

| Game moment | Where to look |
| --- | --- |
| Sage Seed speaks and the camera turns toward the tree | [Dialogue](Assets/Scripts/GameplayDialog.cs) · [Camera focus](Assets/Scripts/CameraFollow.cs) · [Tree introduction](Assets/Scripts/MotherTreeIntroController.cs) |
| The Great Mother Tree changes form | [Crossfade](Assets/Scripts/MotherTreeFormCrossfade.cs) · [Forest hub](Assets/Scenes/TreeHub%201.unity) |
| Nemu jumps from a flower and catches a vine | [Launch flower](Assets/Scripts/LaunchFlower.cs) · [Vine latch](Assets/Scripts/VineLatchController.cs) |
| Blocks snap into place and water spreads | [Block snapping](Assets/Scripts/BlockSnap.cs) · [Dirt blocks](Assets/Scripts/DirtBlock.cs) · [Waterways](Assets/Scripts/Waterway.cs) |
| The spider steps into a beam of light | [Boss controller](Assets/Scripts/Enemy/SpiderBossController.cs) · [Light detection](Assets/Scripts/Enemy/BossHurtBox.cs) · [Arena](Assets/Scenes/BossBattle.unity) |

## The Geckos

We built *The Forest Child* together from September to December 2025. Each of us worked across several parts of the game.

| Team member | Role | Selected work |
| --- | --- | --- |
| [Adam Wentworth](https://github.com/AdamWentworth) | Creative director | [Added the ten-slide prologue, music and transition into the hub](https://github.com/AdamWentworth/TheForestChild/commit/d57be031a5187f4cf9f1236d6077dd35a5ef9820) |
| [Adam Van Woerden](https://github.com/Adamdvw) | Gameplay programmer | [Replaced the double jump with Leaf Glide and added beanstalk climbing](https://github.com/AdamWentworth/TheForestChild/commit/779e3547011822d0d5349983dcfed7a781e11b99) |
| [Elijah Fabon](https://github.com/Elijah-Fabon) | Level and puzzle programmer | [Made launch flowers propel dirt blocks as well as Nemu](https://github.com/AdamWentworth/TheForestChild/commit/5aeec2c60a2f01e3598e7cd542a451d7192637c4) |
| [Cyrus Villaruz](https://github.com/CyrusVillaruz) | AI and enemy programmer | [Gave the spider boss distinct warning shapes for jumps and charges](https://github.com/AdamWentworth/TheForestChild/commit/ca6c5b6345d54d31529d9bad74739e8d4edb8bc5) |
| [Beck Harper](https://github.com/BeckHarper13) | UI and HUD programmer | [Built the seed fragment altars and the puzzle that opens the cage](https://github.com/AdamWentworth/TheForestChild/commit/66a6e59b743b83a621c2cb4131e6e744fa641e12) |

[Contributor graph](https://github.com/AdamWentworth/TheForestChild/graphs/contributors) · [253 class changesets](https://github.com/AdamWentworth/TheForestChild/commits/uvcs-253/) · [How the history was preserved](docs/DEVELOPMENT.md#project-history)

## Project setup

To inspect the source and check which files stay private, use Git and Python 3.10 or newer. This check works without Unity or access to the asset depot.

```sh
git clone https://github.com/AdamWentworth/TheForestChild.git
cd TheForestChild
python tools/game_assets.py check
```

For a working editor project, [restore and verify the private files](docs/ASSETS.md) **before** opening Unity **6000.0.56f1**. Start in [Prologue](Assets/Scenes/Prologue.unity). Use **Space** to advance, **WASD** to move, the **mouse** to look and **E** to talk.

[Controls](docs/DEVELOPMENT.md#controls) · [Scene route](docs/DEVELOPMENT.md#scene-route) · [Windows build notes](docs/DEVELOPMENT.md#windows-build) · [Credits and usage](docs/ASSETS.md#credits-and-usage)
