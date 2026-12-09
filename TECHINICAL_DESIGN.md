# Technical Design — Waboba Pool Challenge

## 1. System Overview & Architecture
**Waboba Pool Challenge** is a 3D first-person water-physics sports game developed in **Unity 6** for PC. Players swim within level-defined pool lanes and launch a hydro-skipping ball toward a deck-mounted goalpost. The architecture separates game-state orchestration, physics integration, camera tracking, and UI management into modular C# components:

| Script | Responsibility |
| :--- | :--- |
| `GameManager.cs` | Singleton state machine (`MainMenu`, `Playing`, `Paused`, `LevelResult`), 8-level campaign configuration, dynamic play-zone boundary ropes, audio playback, and `PlayerPrefs` progression tracking. |
| `WabobaBall.cs` |  Hydrodynamic water-skipping physics, sub-stepped surface detection, Magnus spin curve forces, dynamic water surface shadow projection, and splash spawning. |
| `PoolWaterVisuals.cs` | Configures the pool water tint, opacity, and ripple strength, then animates the water textures with scrolling offsets. |
| `WabobaThrower.cs` | Input-driven throw charging, spin mode selection (`Backspin`, `LeftCurve`, `RightCurve`), kinematic ballistic trajectory preview (`LineRenderer`), and projectile instantiation. |
| `FirstPersonController.cs` | Swimming locomotion, vertical water jump, mouse-look camera rotation with cursor locking, and horizontal play-zone boundary clamping. |
| `BallFollowCamera.cs` | Full-screen broadcast chase camera that tracks launched balls at low water clearance without inheriting ball spin, lingering on goal/splash impacts before returning to first-person view. |
| `GoalTrigger.cs` | Trigger-zone scoring validation enforcing at least one water skip (`skipCount >= 1`), velocity damping on net impact, V-shaped firework particle emission, and coroutine frame illumination. |
| `GameUIBuilder.cs` | Runtime UI controller managing panel transitions (`MainMenu`, `HUD`, `Pause`, `Settings`, `LevelResult`, `ExitConfirm`), live HUD readouts, callout banners, and `PlayerPrefs` slider persistence. |

## 2. Core Gameplay & Physics Mechanics
* **Hydrodynamic Water-Skipping (`WabobaBall.cs`):** Rather than relying on standard rigidbody buoyancy, the ball evaluates vertical immersion depth against the pool water plane (`Y = 0`). When striking the surface at a shallow incidence angle above minimum horizontal speed, vertical velocity is reflected upward with energy damping while preserving forward momentum and incrementing `skipCount`.
* **Magnus Effect Spin (`WabobaBall.cs` & `WabobaThrower.cs`):** Players apply Backspin, Left Curve, or Right Curve prior to release. During flight, lateral and vertical Magnus acceleration vectors are applied perpendicular to the velocity vector, allowing players to bend shots around acute lane angles.
* **Water-Skip Scoring Rule (`GoalTrigger.cs`):** Entering the goal trigger validates `ball.skipCount >= 1`. Direct aerial shots that bypass the water surface are rejected with visual/audio feedback, requiring players to master throw elevation and charge power.
* **Broadcast Ball-Follow Camera (`BallFollowCamera.cs`):** Upon launch, `Main Camera` yields to `BallCamera`, which tracks the projectile using `Vector3.SmoothDamp` and quaternion `Slerp` along the horizontal velocity vector while clamping `Y >= 0.32m` above the water surface. On resolution, a coroutine holds the frame on the net impact and firework burst before restoring first-person controls.

## 3. Procedural Assets, VFX, Audio & Lighting
* **Procedural Goal & Environment Geometry:** The regulation goalpost (`DeckGoalBuilder`) was constructed procedurally from primitive geometry and combined via `Mesh.CombineMeshes` into optimized navy-and-neon-lime submeshes with fitted box colliders. Dynamic lane boundary ropes resize automatically per campaign level.
* **Particle Systems & Coroutines:** Valid goals trigger a dual-wing V-shaped firework emitter (`GoalFireworksParticles`) with additive glowing trails and gravity-arcing sparks, paired with a coroutine (`PulseGoalFrameRoutine`) that flashes the goalpost accents.
* **Audio :** Four mono `.wav` clips (`SFX_WaterSkip`, `SFX_WaterPlunge`, `SFX_Goal`, `SFX_Miss`) were utilized and played with randomized pitch variation in `GameManager`.
* **Lighting & Reflections:** The pool arena combines directional lighting, soft shadows, and a **Reflection Probe** positioned above the water surface to reflect the goal, sky, and airborne ball.

## 4. Data Persistence (`PlayerPrefs`)
* **User Settings:** `Pref_Sensitivity`, `Pref_Volume`, and `Pref_FOV` save automatically whenever adjusted in the Settings panel and restore on startup.
* **Progression Records:** `Pref_HighestLevelCleared` tracks campaign advancement, and `Pref_FreeShootBest` records the player's highest goal total in Free Shoot mode.

## 5. Packages & Third-Party Credits
* **Engine:** Unity 6 (Universal / Built-in PC Standalone Target)
* **Unity Registry Packages:** `com.unity.inputsystem` (Input System) and `com.unity.textmeshpro` (TextMeshPro UI)
* **External Assets:** None — all scripts, 3D geometry, particle prefabs, textures, and `.wav` sound effects were custom-built for this project.