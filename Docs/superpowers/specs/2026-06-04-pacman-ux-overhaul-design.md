# Pac-Man Clone — UX Overhaul Design

**Date:** 2026-06-04 · **Branch:** `feature/ux-overhaul`
**Decisions (user-approved):** hybrid classic + stealth identity merged into one mechanic; desktop only; infinite levels with scaling difficulty; power pellets replace the invisible 40-pellet stealth trigger.

## Goals

Elevate the game from functional prototype to a complete arcade experience: responsive input, readable mechanics, lives, classic ghost behavior waves, infinite progression, full HUD, pause, juice and audio.

## Constraints

- Scripts attached in scenes (`GameManager`, `EnemyMovement`, `PlayerMovement`, `GameOverManager`, `WinManager` (WinTutorial.cs), `SecondaryEnemySpawner`, `ProceduralLevelBuilder`, `TutorialPopup` (PopUp.cs), `MenuManager`) keep their class/file names — evolved in place. Scene files are not edited by hand.
- All new behaviours are runtime-created/attached (existing project pattern: `EnsureExists`, `AddComponent`).
- Both Fase1 (tutorial) and Fase2 use the procedural builder. Tutorial detection: scene name `Fase1`.
- No external assets: sprites recolored via `GhostAppearance`, audio via `ProceduralAudio`.

## Architecture

### New static/core types

| Type | Responsibility |
|------|----------------|
| `GameState` (enum on GameManager) | `Ready, Playing, Dying, LevelClear, GameOver` — single source of truth; actors only move in `Playing`. |
| `PowerMode` (replaces `PlayerStealthMode`) | Frightened timer, ghost-eat chain (200/400/800/1600), duration scales down with level. |
| `GhostMode` | Global scatter/chase wave scheduler (timers scale with level); ghosts query current mode. |
| `LevelProgression` | `CurrentLevel` (static, survives scene reload), difficulty params (ghost speed/count, frightened duration, wave lengths), high score via PlayerPrefs. |

### Evolved components

- **PlayerMovement** — buffered input (`desired` + `current` direction): keeps moving in current direction when desired turn is blocked; applies buffered turn the moment it opens; corridor-center cornering assist; frozen unless `Playing`.
- **EnemyMovement** — state machine: `Chase` (personality targeting: Direct / Ambush 4-cells-ahead / Wander), `Scatter` (assigned corner), `Frightened` (flees player, slower, blue + white flash near end, edible), `Eaten` (eyes-only sprite, fast path home, revives). LOS speed boost only in Chase. Removes per-frame `GameObject.Find`.
- **GameManager** — state machine + scoring (pellet 10, power 50, ghost chain, fruit 100×level), lives (3), death sequence coroutine (hit-stop → death anim → respawn or game over), level-clear sequence (maze flash → interstitial → next level), pellets-remaining win condition.
- **ProceduralLevelBuilder** — spawns 4 power pellets in path-corner cells; spawns N ghosts by level (colors + personalities from a fixed table); records ghost home cells; fruit spawn point (center).
- **ScoreHUD** — full HUD: score, high score, level (top), lives icons (bottom-left), power timer bar (blinks when ending), READY!/interstitial banners.
- **GameAudioManager / ProceduralAudio** — siren loop (pitch rises as pellets deplete), frightened theme, ghost-eaten, fruit, extra-life jingles, intro jingle on READY.
- **GameOverManager / WinManager** — game over shows score + high score (NEW RECORD), win in Fase2 auto-advances level (popup only in tutorial Fase1).
- **MenuManager** — shows high score.

### New components (runtime-created)

`PowerPellet`, `BonusFruit` (2 spawns/level at 30%/70% pellets, 10 s lifetime), `PauseMenu` (Esc; resume/restart/menu/volume sliders persisted), `FloatingText` (score popups), `CameraShake`, `ScreenFader` (scene fade), `GhostFrightenedVisual` (folded into EnemyMovement/GhostAppearance).

### Removed behaviour

- Invisible stealth-at-40-pellets trigger (`PlayerStealthMode` deleted; `PlayerStealthVisual` repurposed as power-mode player glow).
- `SecondaryEnemySpawner` becomes inert (kept for scene compat); ghost count now set at build time by level.

## Phases (each independently playable)

1. **Game feel** — input buffering + keep-moving, cornering assist, GameState skeleton, READY! countdown, death sequence (hit-stop, anim, then UI).
2. **Mechanics** — lives, power pellets + frightened/eaten ghosts, ghost AI waves + personalities, real scoring, fruit, level-scaled ghost count.
3. **Progression** — infinite levels with difficulty scaling, interstitial, persistent high score, end screens.
4. **Juice/UI/Audio** — full HUD, pause menu, particles/floating text/shake/fade, siren + new SFX.

## Testing

No Unity test infra in repo; validation = compile-check via reading + user playtest checklist per phase (documented in PR description).

## Progress

- [x] Phase 1 — commit 34c3c9b
- [x] Phase 2 — commit afedd71
- [x] Phase 3 — commit 187a7f4
- [x] Phase 4 — commit 617d6ca

All phases implemented. Pending: compile + playtest in Unity Editor (not available on this machine).

(Boxes ticked as the loop completes each phase.)
