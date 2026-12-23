# Ultimate Pixel Fighter 2.1D — Unity 2022 recovery port

An unofficial preservation port of the lost Unity pixel fighter **Ultimate
Pixel Fighter 2.1D** to Unity 2022.3.62f3. Original game credit: **"just
another game by fenglee"**.

The recovered project has been repaired to run in the built-in render
 pipeline with clear terrain, light dust, correct skill sprite sheets,
working UGUI menus and direct access to the ranged sword wave for human
players.

## Controls

| Action | Player 1 | Player 2 (Local PVP) |
|---|---|---|
| Move | WASD | Arrow keys |
| Slash | J | M |
| Kick | I | , |
| Jump | K | / |
| Defense | Space | . |
| Direct ranged sword wave | **U** | **O** |
| Restart / Quit (P1) | R / Esc | — |

The original **hold J, then release sword wave in the follow-up** route is
still available. The direct U/O keys call the same `Character.attack(5)`
(`C1combo5` / `WaveAttack`) used by the AI's `longRangeAttack`, from the
ground and when not already attacking or hit-stunned.

## Project layout

- `Assets/Scripts/Assembly-CSharp/` — gameplay code (including recovered
  decompiled scripts and the port's changes)
- `Assets/Shader/` — restored/ported render shaders
- `Assets/Scene/` — Main menu and Single Level1
- `Assets/Resources/`, `Assets/Sprite/`, `Assets/Texture2D/` — recovered game
  assets
- `ProjectSettings/InputManager.asset` — P1/P2 input mapping (Wave = U,
  Wave2 = O)

## Technical documentation

- [实现解析与维护手册 (Chinese implementation guide)](docs/IMPLEMENTATION_GUIDE.md)
  — scene/prefab hierarchy, input, physics, Animator combos, guard/counter
  rules, AI, projectile and terrain mesh destruction, effects, shaders,
  camera, UI, and known pitfalls. The document describes the local `main`
  tree, which includes the newer direct-wave feature.

## License and provenance

**New contributions are MIT licensed** — see [LICENSE](LICENSE).

The original game code and recovered art/audio/fonts are **not** relicensed
by this repository. They remain the property of their original authors. This
is an unofficial fan recovery; it is not endorsed by the original author.
See [NOTICE.md](NOTICE.md) for the full scope and the path to a fully
MIT-distributable clean remake.

## Version control

The project uses a local Git repository (`main`). Unity caches such as
`Library/`, `Temp/`, `Logs/`, `UserSettings/`, generated IDE project files and
build outputs are ignored. Add a GitHub remote and push when ready; a
**private** repository is recommended until the original-material rights are
cleared or those materials are replaced.
