# NEW HORIZON — Unity 6 LTS Ocean Survival Game

**NEW HORIZON** is a standalone 3D first-person ocean survival game built for **Windows PC** using **Unity 6 LTS (6000.0.x)**, **Universal Render Pipeline (URP)**, **C#**, and the **Unity New Input System**.

---

## Project Architecture

```
NewHorizon/
├── Assets/
│   ├── Input/
│   │   └── NewHorizonInput.inputactions        # New Input System bindings (Player + UI)
│   ├── Materials/
│   │   └── Mat_OceanWater.mat                  # URP Gerstner Ocean material
│   ├── Resources/                              # ScriptableObject databases (generated via menu or fallback)
│   ├── Scenes/
│   │   ├── MainMenu.unity                      # Main Menu with Mode Select & Settings
│   │   └── OceanTest.unity                     # Full playable survival ocean world
│   ├── Scripts/
│   │   ├── NewHorizon.Runtime.asmdef
│   │   ├── Core/
│   │   │   ├── GameMode.cs                     # Creative, Easy, Normal, Hard Survival modifiers
│   │   │   ├── GameManager.cs                  # Session lifecycle, settings, pause/overlay state
│   │   │   ├── OceanSessionBootstrap.cs        # Runtime scene & save-state initializer
│   │   │   └── SaveSystem.cs                   # JSON save/load persistence
│   │   ├── Ocean/
│   │   │   ├── OceanSurface.cs                 # 4-wave Gerstner CPU/GPU synchronized ocean
│   │   │   ├── OceanMeshGenerator.cs           # High-density ocean surface mesh
│   │   │   └── BuoyancyBody.cs                 # Multi-point wave height & tilt buoyancy
│   │   ├── Raft/
│   │   │   ├── RaftController.cs               # Grid foundation management, drift & sail propulsion
│   │   │   ├── RaftFoundationTile.cs           # 2m x 2m plank tile with durability & repair
│   │   │   ├── BuildableDefinition.cs          # Raft structure catalog & costs
│   │   │   ├── RaftBuildingSystem.cs           # Live green/red 3D placement hologram, repair & salvage
│   │   │   ├── RaftStructure.cs                # Placed structure durability & 50% salvage refund
│   │   │   ├── RaftAnchor.cs                   # Drop/raise anchor interaction
│   │   │   └── RaftSail.cs                     # Wind sail propulsion & heading rotation
│   │   ├── Player/
│   │   │   ├── FirstPersonController.cs        # Smooth walk, sprint, jump, crouch, swim & raft coupling
│   │   │   ├── PlayerHandsController.cs        # Procedural first-person hands & held tool visuals
│   │   │   └── PlayerInteractionController.cs  # Raycast prompts, tool usage & harvesting
│   │   ├── Inventory/
│   │   │   ├── ItemDefinition.cs               # Item ScriptableObject definition
│   │   │   ├── ItemDatabase.cs                 # Full item catalog + Resources loader
│   │   │   ├── InventorySystem.cs              # 30 main slots (+6 Backpack bonus), 9 hotbar, 3 equipment
│   │   │   └── HotbarController.cs             # Keys 1-9 & mouse wheel selection
│   │   ├── Crafting/
│   │   │   ├── CraftingRecipe.cs               # Recipe ScriptableObject definition
│   │   │   ├── CraftingDatabase.cs             # Recipe catalog + chapter locks
│   │   │   └── CraftingSystem.cs               # Ingredient checks, Creative bypass & crafting
│   │   ├── Gathering/
│   │   │   ├── IInteractable.cs                # Unified interaction interface
│   │   │   ├── FloatingResource.cs             # Wave-riding driftwood, plastic, palm, crates
│   │   │   ├── OceanResourceSpawner.cs         # Procedural upwind debris stream
│   │   │   ├── GrapplingHookController.cs      # Physical hook cast + LineRenderer rope reel-in
│   │   │   └── ResourceNode.cs                 # Harvestable island palms, basalt & scrap piles
│   │   ├── Survival/
│   │   │   ├── SurvivalStats.cs                # Health, Hunger, Thirst, Stamina + difficulty scaling
│   │   │   ├── DayNightCycle.cs                # Sun/moon cycle, atmospheric fog & dawn/dusk lighting
│   │   │   ├── WeatherSystem.cs                # Clear, Breezy, Overcast, Rain, OceanStorm + lightning
│   │   │   ├── CropPlot.cs                     # Seed planting, watering, rain boost & harvesting
│   │   │   ├── WaterPurifier.cs                # Seawater boiling & rain collection
│   │   │   ├── CookingGrill.cs                 # Raw potato/fish cooking
│   │   │   └── StorageChest.cs                 # 12-slot raft surplus crate
│   │   ├── World/
│   │   │   ├── IslandBuilder.cs                # Procedural atolls + 4 handcrafted Story Islands
│   │   │   └── OceanWorldGenerator.cs          # Infinite deterministic chunk-based ocean streaming
│   │   ├── Story/
│   │   │   ├── StoryData.cs                    # 5-chapter campaign, journals & radio broadcasts
│   │   │   ├── StoryManager.cs                 # Progression, journal & transmission tracking
│   │   │   ├── JournalPickup.cs                # Collectible expedition logs on islands
│   │   │   └── RadioReceiver.cs                # Frequency scanning transceiver
│   │   ├── UI/
│   │   │   ├── MainMenuUI.cs                   # Mode select, Continue Voyage, Settings, Quit
│   │   │   ├── SurvivalHUD.cs                  # Vital bars, Day/Time, Pause & Death screens
│   │   │   └── SurvivalUIController.cs         # 9-slot hotbar, 30+ slot Pack, Equip, Craft, Build & Story Log
│   │   └── Editor/
│   │       ├── NewHorizon.Editor.asmdef
│   │       └── NewHorizonProjectSetup.cs       # Automated URP/Database/Scene/Windows Build menu
│   └── Shaders/
│       └── URP_OceanWater.shader               # Custom URP HLSL Gerstner water shader
├── Packages/manifest.json
└── ProjectSettings/
```

---

## How to Open, Configure, and Build on Windows

1. **Install Unity 6 LTS**:
   - Open **Unity Hub** on Windows.
   - Install **Unity 6000.0.x LTS** (e.g. `6000.0.32f1`) with **Windows Build Support (IL2CPP or Mono)**.
2. **Open the Project**:
   - Click **Add -> Add project from disk** and select the `NewHorizon/` folder.
   - Unity will resolve `com.unity.render-pipelines.universal`, `com.unity.inputsystem`, and `com.unity.ugui`.
3. **Run One-Click Project Setup (Recommended)**:
   - In the top menu bar, click **`NewHorizon -> Setup Project, Databases & Scenes`**.
   - This creates `URP_PipelineAsset.asset`, `URP_Renderer.asset`, `ItemDatabase.asset`, `CraftingDatabase.asset`, and fully populated Editor-editable `MainMenu.unity` and `OceanTest.unity` scenes.
   - *(Note: Even before running the menu command, both scenes include runtime bootstrappers and fallback UI/database builders so pressing Play works immediately.)*
4. **Test in Play Mode**:
   - Open `Assets/Scenes/MainMenu.unity` and press **Play**.
   - Choose **New Voyage** and select **Creative Mode**, **Easy Survival**, **Normal Survival**, or **Hard Survival**.
5. **Build Windows PC Standalone (`.exe`)**:
   - Click **`NewHorizon -> Build Windows 64-bit Standalone (.exe)`** (or use `File -> Build Profiles -> Windows`).
   - Output is written to `Builds/Windows64/NewHorizon.exe`.

---

## Controls

| Key / Input | Action |
|---|---|
| `W A S D` | Move / Swim |
| `Mouse` | Look |
| `Left Shift` | Sprint / Fast Swim |
| `Left Ctrl` | Crouch |
| `Space` | Jump / Climb out of water onto raft |
| `1 – 9` / `Scroll` | Select Hotbar slot |
| `Left Click` | Use tool (Cast Grappling Hook, Harvest island node, Place raft buildable, Repair) |
| `Right Click` | Repair structure / Consume food or water |
| `E` | Interact (Collect debris, Plant/Water/Harvest crops, Purify water, Cook, Read Journals, Tune Radio, Anchor/Sail) |
| `Tab` or `I` | Open Inventory (30+6 slots), Equipment, Crafting & Raft Build Menu |
| `B` | Toggle Raft Placement Preview mode |
| `R` | Rotate placement preview / Rotate Sail heading |
| `X` | Salvage / Remove targeted raft structure or tile (50% refund) |
| `J` | Open Story Journal & Radio Log |
| `Esc` | Close overlay / Pause Menu (Save, Restart, Main Menu, Quit) |
