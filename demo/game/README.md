# Open World City Prototype

This is the first playable game layer built on the existing Godot PhysX example fork. It intentionally uses primitive placeholder geometry so the gameplay loop can be tested before importing final art, animation, audio, and licensed assets.

## Current playable systems

- Two compact city areas: Harbor City and Desert County. Press **M** to travel between them.
- First-person and third-person camera modes. Press **V** to switch.
- WASD movement, Space to jump, mouse look, and an on-screen HUD.
- Placeholder city blocks, roads, civic buildings, and faction compounds.
- Civilian, gang, and police pedestrian agents with simple wandering behavior.
- Faction identity and recruitment points for Street Gang, Police, FBI, Army, Marines, and Navy SEALs. Press **E** near a faction marker to join; interact with your current faction marker again to leave. You must leave your current faction before joining another.
- Gang betrayal: leaving the Street Gang marks the player as a traitor. In Harbor City, former gang members pursue the player. In Desert County, former gang members only become aggressive at close range, representing occasional drive-by encounters. Gang heat gradually fades with time; returning to Harbor City restores the higher threat while heat remains.
- A simple mission marker interaction loop. Press **E** away from a recruiter to start a travel objective; reach the gold marker to complete it.

## Controls

| Key | Action |
| --- | --- |
| WASD | Move |
| Space | Jump |
| Mouse | Look |
| V | Toggle first-/third-person |
| E | Interact / join or leave faction / start mission |
| M | Change city |
| Esc | Release or recapture mouse |

## Important limitations / next implementation milestones

This is a prototype, not a finished GTA-scale release. The current build does not yet include vehicle possession/driving, weapon combat, full wanted-level escalation, functioning FBI/military/Marine/SEAL AI and mission chains, interiors, shops, economy, save/load, character animation, voice/audio, or final environment assets. The wanted-level variable and police pursuit hook are present as a foundation but are not yet driven by combat or crime events. The gang agents are simple capsule placeholders, not actual vehicle-based drive-by squads yet.

Recommended next milestones:
1. Add vehicle enter/exit and driving using the existing PhysX car, motorcycle, and tank demos.
2. Add weapons, damage, arrest/death, and a crime-driven wanted-level system.
3. Build faction-specific mission chains, ranks, uniforms, bases, and acceptance/leave rules.
4. Upgrade NPC navigation, traffic, gang drive-by vehicles, and police pursuit/roadblock behavior.
5. Add interiors, shops, safehouses, money, reputation, save/load, animation, sound, and production art.

## Engine requirement

The source project still requires a custom Godot build containing the godot_physx module as described in the repository root README. Open the project with that custom Godot 4.8 editor/runtime.
