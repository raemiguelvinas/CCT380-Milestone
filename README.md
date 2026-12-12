
# CCT380: Ascend, Avoid, Assassinate

Use your movement and your trusty grappling hook to maneuver quickly thorugh dangerous areas, all while taking out anyone that stands in your way. Can you make it through without getting overpowered by enemies? 



## Controls

- WASD for basic movement
- [SPACE] to jump or wall jump
- [SHIFT] to dash while airborne
- Left Click - Grapple towards an orange surface / grapple onto enemy
- Right Click - Hold to swing on blue surfaces


## Mechanics
**Grapple**

![Grapple demo](grapple.gif)

Left click to cast your grapple onto an orange surface to boost towards it. Grapple onto a nearby floor and jump with good timing to wavebounce, adding extra momentum and refreshing your grapple.

**Swing**

![Swing demo](swing.gif)

Right click to attack your grapple onto a blue surface, and hold to swing. This uses your swing stamina (blue bar next to your crosshair) instead of your grapple.

**Attacking Enemies**

![Swing demo](enemy.gif)

Enemies can be seen through surfaces, and will attack you upon spotting you. Grappling non-orange surfaces will create a distraction that nearby enemies will turn towards. Attack enenmies by grappling onto them. Brutes can't be attacked if they've spotted you.

## Architecture

Unity 6 is the game's engine

**How things are structured**

- Config driven: every tunable number lives in a ScriptableObject config asset in the Data folder, instead of inside Inspector fields.
- Event channels: systems talk through ScriptableObject event assets (Data/Events/). Gameplay raises an event, and sounds, particles, camera effects, hit stop and UI listen for it.

**Player**

PlayerMovementInput is the controller, built on a CharacterController. It handles running, jumping, air dash, wall slide and wall jump, wavejumps, the grapple and the swing. It's tuned by MovementConfig, GrappleConfig and SwingConfig. Camera, rope, hit stop and particle effects live in the Scripts/Effects folder and react to events.

**Enemies**

EnemyAI is the shared logic for each enemy: a state machine (patrol, chase, attack, distracted, grabbed, dead) with a vision cone, a close range sense, hearing and wall avoidance. Each type is a small subclass with its own config extending EnemyConfig:
- BasicEnemy: melee
- BruteEnemy: charge tackle
- ArcherEnemy: aimed arrows
- BirdEnemy: flying attack dives

Ground based enemies move on the NavMesh using GroundEnemy.

**Game flow**

The GameFlow script counts up all enemies at start. When they're all dead, it shows a win message and reloads the scene. When health reaches 0, it reloads and respawns the player at the checkpoint.

## How to run

Download the AscendAvoidAssasinate.zip file and extract it, then run the executable file to run the game. 
