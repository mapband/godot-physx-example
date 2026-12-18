# Complete C# Migration Plan

## Scope and baseline

This migration covers the entire Godot project on `game/gta-prototype`, not only the playable GTA prototype.

Repository inventory at the start of this migration:
- 269 GDScript (`.gd`) files across `demo/` and `test/`.
- 0 C# (`.cs`) files.
- 0 existing C# project or solution files.
- Godot project targets 4.8 and selects the custom `PhysX` 3D physics backend.

Every GDScript file is tracked in [`gdscript-inventory.tsv`](gdscript-inventory.tsv). No file is considered migrated merely because a C# counterpart exists: the replacement must compile, preserve behavior and scene/resource references, and pass an appropriate runtime or editor test before the GDScript source is removed.

## Migration rules

1. Preserve all scenes, resources, node paths, input actions, signals, exported properties, editor tooling, and test coverage.
2. Port runtime scripts to idiomatic Godot C# using `GodotObject`, `Node`, `Resource`, typed signals/events, and explicit lifecycle handling as appropriate.
3. Port `@tool` scripts as C# `[Tool]` scripts and verify their inspector and gizmo behavior in the editor.
4. Port test scripts and test harnesses too; do not silently drop GPU, Flow, cloth, destruction, vehicle, or PhysX coverage.
5. Update every `.tscn`, `.tres`, project setting, preload/load path, and documentation reference that points to a migrated script.
6. Keep the existing PhysX backend and optional Flow/GPU/Blast capabilities. A missing C#-enabled PhysX engine is a blocker to runtime verification, not a reason to switch the project to Jolt.
7. Delete a `.gd` file only after its C# replacement is integrated and verified. Final acceptance requires zero project-owned `.gd` files and a successful C# editor/runtime/test pass.

## Required engine compatibility gate

The current project depends on the custom Godot engine fork documented in the root README and its `godot_physx` module. Before switching the project to C#, build or obtain a Godot 4.8 .NET editor/runtime that includes that same PhysX module. Confirm the generated Godot C# API assemblies and verify that the engine reports `PhysX` as an available physics backend. The standard Godot .NET SDK package does not itself add the custom PhysX module.

## Phases

- [x] **0 — C# foundation:** add the Godot .NET project, pin the intended SDK/runtime, and document the custom engine build requirements.
- [ ] **1 — GTA prototype (in progress):** port the active city scene and its gameplay systems; preserve first/third-person controls, factions, gang betrayal/heat, city travel, NPCs, and mission flow.
- [ ] **2 — Shared runtime:** port `demo/common/` and shared runtime helpers, then all `demo/cpu/` and `demo/gpu/` scripts.
- [ ] **3 — Editor demos:** port all `@tool` scripts and editor-facing demos; verify inspector exports, gizmos, and generated resources.
- [ ] **4 — Flow and advanced features:** port Flow, cloth, destruction, vehicles, and GPU-related scripts without reducing feature coverage.
- [ ] **5 — Tests:** port every script under `test/`, retain test intent and expected results, and execute tests against the C# + PhysX engine.
- [ ] **6 — Cutover and cleanup:** remove all migrated GDScript files and obsolete UID references, update docs, and verify zero remaining project-owned `.gd` files.

## Current status

The C# project foundation is committed. C# counterparts have been added for the GTA city controller, C# counterparts for nine scripts: the GTA city controller; six shared demo utilities (`MovingPlatform`, `GiToggle`, `GearboxKeys`, `RenderTime`, `FlyCamera`, `FlightRing`, and `BombLook`); and the CPU physics smoke test (with a C# runner scene). These nine ports are tracked as in progress, not complete: none has yet been compiled or run against the required C# + PhysX engine, and the original GDScript files remain until replacements are integrated and verified. The other 260 scripts remain pending. The inventory is the source of truth for tracking the full conversion.
