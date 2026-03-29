# Echo of the World

> *A vast, decaying kingdom waits in silence. Its history, its gods, its failures — all still echoing.*

**Echo of the World** is a dark, atmospheric 2D Metroidvania built in **Unity 2022.3 LTS** with **URP 2D**. It features tight responsive combat, a deeply interconnected world gated by movement abilities, and a melancholic narrative told through environmental detail and NPC dialogue.

| Aspect | Detail |
|---|---|
| Engine | Unity 2022.3 LTS |
| Render Pipeline | Universal Render Pipeline (URP) 2D |
| Camera | Cinemachine (Virtual Cameras + Impulse) |
| Input | New Input System (InputActions asset) |
| Save System | JSON via Newtonsoft + `ISaveable` interface |
| Dialogue | Typewriter ScriptableObject system |

---

## ✨ Features

### Movement & Combat
- Responsive physics movement with coyote time, input buffering, and variable-height jumping
- Directional melee nail attacks (up, forward, down-strike pogo)
- Heal mechanic that consumes Soul — risk/reward channel time
- Spells and Nail Arts unlocked through progression
- Dash with invincibility frames, wall jump, double jump, swim — all ability-gated

### World
- **15 hand-crafted interconnected zones**, each with unique tileset, enemies, music, and atmosphere
- Hidden breakable walls, illusory floors, and secret rooms
- Fast travel via save benches and stag stations
- Purchasable map pins and zone reveal system

### Progression
- **Geo** currency with risk-reward death mechanic (geo ghost on death, one chance to recover)
- **Mask Shards** and **Vessel Fragments** for health/soul upgrades
- **Charm system** with notch-limited equip slots and 40+ passive modifiers
- **Dream Essence** collected from dream bosses — required for the secret ending

### Enemies & Bosses
- 7 enemy archetypes (patrol, flying, charging, projectile, burrowing, shielded, swarm)
- 12 main bosses with multi-phase fights and unique mechanics
- Dream Boss variants — harder remixed versions unlocked post-game
- Full stagger system, hit-stop, and screen shake

### Narrative & Endings
- Environmental storytelling, NPC questlines, item descriptions
- Dream Nail system for reading lore from enemies and objects
- **Three endings**: Base, True, and Secret (requires full dream essence + dream boss clear)
- NPC migration to central hub town as the world opens

### Endgame
- **Boss Rush** with S–D rank scoring (time + deaths)
- **Steel Soul** permadeath mode
- **New Game+** with per-cycle enemy HP/DMG/Geo scaling (keeps abilities and charms)
- Local achievement system (no external SDK)

---

## 🚀 Getting Started

### Requirements
- Unity **2022.3 LTS**
- Universal Render Pipeline (URP) 2D
- Cinemachine
- TextMeshPro
- Input System (New)

### Required packages (`Packages/manifest.json`)

| Package | Version |
|---|---|
| Universal RP (URP) | 14.0.8 |
| Cinemachine | 2.9.7 |
| TextMeshPro | 3.0.6 |
| Input System | 1.7.0 |
| 2D Tilemap Extras | 3.1.2 |
| Newtonsoft Json | 3.2.1 |

### Setup

1. Clone the repo and open the project folder in **Unity Hub → Open project from disk**.
2. In **Project Settings → Player**, set the product name to `Echo of the World`.
3. Create the **Input Actions asset** (`Assets/Input/EchoControls.inputactions`) with a **Gameplay** action map containing:  
   `Move`, `Jump`, `Attack`, `Heal`, `Spell`, `Dash`, `Pause`, `Map`, `CastDown`, `Interact`  
   And a **Dialogue** map with `AdvanceDialogue`. Assign it to the `InputReader` ScriptableObject.
4. Create the **PlayerData** ScriptableObject at `Assets/Data/PlayerData.asset`.
5. Run **Tools → Echo of the World → Validate Build Readiness** to check for missing assets and scenes.
6. Open `Scene_Boot` and enter Play Mode.

> **TextMeshPro essentials** — Unity will prompt you to import TMP Essential Resources on first open. Accept the prompt.

---

## 🗺️ Zones

| # | Zone | Description |
|---|---|---|
| 1 | Aashroot Hollow | Starting woodland ruins, moss-covered stone |
| 2 | Vergewood | Ancient petrified forest, amber light |
| 3 | Crystal Caverns | Bioluminescent crystal mines, refracted light |
| 4 | Drowned Depths | Flooded subterranean lake, swim-gated |
| 5 | Fungal Underbelly | Spore-thick mushroom warrens |
| 6 | Cinder Wastes | Ash plains above a dormant caldera |
| 7 | Root Warren | Impossibly dense root network below the Vergewood |
| 8 | The Abyss | Lightless void beneath all zones, true-ending gated |
| 9 | Ancient Halls | Clockwork ruin of the old kingdom's engineers |
| 10 | Shattered Spire | Crumbling tower piercing the clouds |
| 11 | Dreamscape | Surreal dream realm, Dream Nail required |
| 12 | The Sanctum | Final citadel of the last god |
| 13 | Palace Ruins | Optional endgame white palace equivalent |
| 14 | Hidden Realm | Secret ending area, requires 1800 dream essence |
| 15 | The Refuge | Central hub town, NPCs migrate here |

---

## 🏗️ Architecture

```
Assets/Scripts/
├── Audio/          AudioManager, MusicManager, SFXLibrary, FootstepController
├── Bosses/         BossBase, BossData, all 12 boss roster files
├── Camera/         CameraController (Cinemachine, look-ahead, arena lock)
├── Combat/         PlayerCombat, AttackHitbox, HitStop, KnockbackHandler, Projectile
├── Core/           GameEvents, InputReader, SaveSystem, SceneLoader, ServiceLocator
├── Endgame/        BossRushManager, DreamBossBase, SteelSoulManager, NewGamePlusManager
│                   DreamEssenceManager, AchievementManager
├── Enemies/        EnemyBase + 7 archetype subclasses, GeoPickup
├── Map/            MapData, MapReveal, MapPin
├── NailArts/       NailArtBase + GreatSlash, CycloneSlash, DashSlash
├── Narrative/      DialogueSystem, NPCBase, EndingEvaluator, DreamNailInteract
├── Player/         PlayerController, PlayerStateMachine, PlayerHealth, PlayerSoul
│                   PlayerCombat, PlayerAnimator, PlayerData
├── Progression/    GeoManager, CharmManager, AbilityManager, MaskShardManager
│                   VesselFragmentManager, ShopNPC (namespace: EchoOfTheWorld.Progression)
├── Spells/         SpellBase, SoulBlast, SoulDive, SoulTornado
├── UI/             HUD, PauseMenu, MapScreen, InventoryScreen, DialogueUI
├── Utilities/      Singleton<T>, Timer, ObjectPool
└── World/          WorldStateManager, RoomController, RoomTransition, ZoneConfig
                    ZoneApplier, Chest, NailPickup, WaterZone, BenchSave
```

**Total: 152 C# scripts**

### Key Namespaces

| Namespace | Contents |
|---|---|
| `Core` | GameEvents, InputReader, SaveSystem, SceneLoader |
| `Player` | All player scripts |
| `EchoOfTheWorld.Progression` | GeoManager, CharmManager, MaskShardManager, VesselFragmentManager |
| `Progression` | AbilityManager, ShopNPC |
| `World` | WorldStateManager, RoomController, ZoneConfig/Registry |
| `Bosses` | BossBase, all boss classes |
| `Endgame` | Boss rush, dream bosses, NG+, steel soul |
| `Narrative` | Dialogue, NPCs, ending logic |
| `Audio` | All audio managers |
| `Camera` | CameraController |

### Global namespace (no namespace declaration)
`IDamageable`, `DamageInfo`, `DamageType`, `AttackHitbox`, `HitStop`, `KnockbackHandler`, `PlayerCombat`, all `SpellBase` subclasses, all `NailArtBase` subclasses, all enemy archetype subclasses.

### Architecture patterns

**ServiceLocator** — managers register in `Awake`, any script retrieves without Inspector wiring:
```csharp
ServiceLocator.Get<AudioManager>().PlaySFX("hit");
```

**GameEvents static bus** — decoupled cross-system events:
```csharp
GameEvents.OnBossDeath += HandleBossDeath;
GameEvents.RaiseBossDeath("hollow_warden");
```

**ScriptableObject data** — all tuning lives in SOs (`PlayerData`, `EnemyData`, `BossData`, `CharmData`). Runtime modifiers handle charm effects without mutating the SO.

---

## ⚙️ Game Feel Constants

| Parameter | Value |
|---|---|
| Move speed | 8.5 u/s |
| Jump height | 3.8 u |
| Gravity multiplier (fall) | 2.5× |
| Coyote time | 0.08 s |
| Input buffer | 0.12 s |
| Dash speed / duration | 20 u/s / 0.16 s |
| Attack duration / cooldown | 0.35 s / 0.25 s |
| Hit-stop | 0.04 s |
| I-frames (damage) | 1.0 s |
| I-frames (dash) | 0.25 s |
| Heal channel time | 0.8 s |

---

## 🔧 Layer Setup

Set in **Edit → Project Settings → Tags and Layers**:

| Index | Name | Purpose |
|---|---|---|
| 6 | Player | Player character body |
| 7 | Enemy | Enemy bodies and hitboxes |
| 8 | Ground | Solid terrain |
| 9 | Hazard | Instant-kill hazards |
| 10 | Interactable | NPCs, doors, benches |
| 11 | Projectile | Player and enemy projectiles |

### Physics Collision Matrix (Physics 2D settings)

|  | Player | Enemy | Ground | Hazard | Projectile |
|---|---|---|---|---|---|
| **Player** | ✗ | ✅ | ✅ | ✅ | ✗ |
| **Enemy** | ✅ | ✗ | ✅ | ✅ | ✅ |
| **Ground** | ✅ | ✅ | ✗ | ✗ | ✅ |
| **Projectile** | ✗ | ✅ | ✅ | ✗ | ✗ |

---

## 📋 Development Status

All 152 C# scripts are complete. The following requires Unity Editor work before a playable build:

- [ ] Input Actions `.inputactions` asset
- [ ] ScriptableObject assets (PlayerData, ZoneRegistry, EnemyData, BossData, CharmData)
- [ ] 15 zone scenes with tilemap layouts and room transitions
- [ ] Prefabs (player, enemies, bosses, projectiles, VFX, pickups)
- [ ] Animator Controllers (player FSM, enemy archetypes)
- [ ] Cinemachine VirtualCamera + Confiner2D setup
- [ ] Art assets, audio clips, music tracks

---

## 🔬 Debug Tools

In Development Builds, press **F1** to open the debug overlay:
- Full heal, add geo, add essence, unlock all abilities
- Manual save/load and save-slot round-trip validation

Run **Tools → Echo of the World → Validate Build Readiness** in the editor for a pre-build checklist.

---

## Contributing

```
feat(player): add wall-jump with variable height
fix(enemy): patrol AI stops at ledge correctly
refactor(ui): extract FloatingText into its own pool
```

Always include the co-author trailer for AI-assisted commits:
```
Co-authored-by: Copilot <223556219+Copilot@users.noreply.github.com>
```

---

## License

*All game assets (art, audio, narrative) are proprietary and not for redistribution.  
Engine code in this repository is available under the [MIT License](LICENSE.md).*
