# Outstander V3 — Scene Decomposition, World Coordinate Master Layout & Asset Manifest

> **Status**: Engineering Specification (V3 Architecture Freeze)  
> **Project Root**: `<project-root>/Outstander`  
> **Engine / Pipeline**: Unity 6 (`6000.5.9f1`) · URP `17.5.0` · Progressive CPU Lightmapper (`Shadowmask`) · Blender Python + Tripo v2.5 Multi-View Hybrid  
> **Source Authority**: Aligned 1:1 with `WORLD_AND_GAMEPLAY_DESIGN.md`, `Docs/V3_MultiViews/scenes/*.jpg`, `Docs/V3_MultiViews/tripo_inputs/*.jpg`, `OutstanderSceneBuilder.cs`, `OutstanderModelImporter.cs`, `AlgiersScheduleDirector.cs`, `OutstanderGameDirector.cs`, `EndingCinematicDirector.cs`, `MarionetteCourtStage.cs`, and `OutstanderAssetAudit.cs`.

---

## 0. Global Engineering & Art-Bible Invariants

1. **Zero Outlines & Hard Faceted Normals**: Every architectural and hero mesh uses `Outstander/FacetedLowPolyLit` or `Outstander/SignatureAccentHDR` with `_OutlineWidth = 0.0`, flat-shaded triangulated faces (`use_smooth = False`, Unity `normalSmoothingAngle = 0°`), and deep ultramarine shadows (`#10308C`).
2. **Coordinate & Pivot Convention**:
   - **Unity Left-Handed World**: `+X = East`, `+Y = Up`, `+Z = North / Forward`.
   - **Blender `scene_common.py` Mapping**: `u2b(x, y, z) = (-x, -z, y)`; FBX export `axis_forward="-Z"`, `axis_up="Y"`, `apply_scale_options="FBX_SCALE_ALL"`.
   - **Standard Ground Pivot**: Bottom-center at `Y = 0.000m`, front/principal facade facing `+Z`.
   - **Ceiling-Mounted Exception**: Hanging lamps (`Vigil_EnamelPendantLamp`, `Vigil_GeodesicLamp`) and ceiling fans (`Court_CeilingFan`) place their ceiling canopy flush at `Y = 0.000m` and extend strictly into `-Y`.
3. **Camera Far-Clip & Zone Activation**:
   - Raise `Main Camera` and `OutstanderAssetAudit` snapshot camera `farClipPlane` from `420f` to **`500f`** so Belcourt's `220m × 180m` coastal town, distant sea horizon, and NE Courthouse Dome render without horizon clipping while staying strictly short of adjacent zones.
   - All 5 zones remain simultaneously enabled during `OutstanderSceneBuilder.BakePrototypeLighting()` and strictly isolated (`SetZoneActive`) during gameplay and QA captures.
4. **Canonical Material Slot Lock (39 Frozen Slots + 1 Procedural Floor)**:
   - Every Blender & Tripo mesh MUST assign ONLY exact slot names registered in `OutstanderModelImporter.CanonicalSlotNames` (`24 Mat_*` + `15 Accent_*`) so `OutstanderModelImporter.OnAssignMaterialModel` and `ApplyCanonicalMaterials` bind 100% persisted URP materials with **zero** non-canonical fallback materials.
   - **Required `OutstanderModelImporter.cs` Extension**: Register `TripoHeroRoot = "Assets/_Project/Models/TripoHero/"` alongside `ScenesModelsRoot` so all 5 Tripo assets automatically receive `generateSecondaryUV = true` (static assets), `normalSmoothingAngle = 0f`, `isReadable = true`, and canonical material remapping.
5. **Act 4 Strings-Only Absolute Lock**:
   - **ZERO overhead wooden cross-paddles (`CrossBar` / `CrossBeam` / X-crosses)** anywhere in Zone 4 or Ending 3C.
   - **ONLY ultra-thin, taut, cold silver-white vertical strings** descending straight down from dark ceiling shadows (`Y_local = +9.50m`) to wrists, shoulders, and crown of **Judicial Officials & Jurors ONLY** (Presiding Judge, 2 Assessors, Clerk, Prosecutor, 12 Jurors).
   - **ZERO strings** on Public Gallery friends, witnesses (Marie, Céleste, Nurse, Automaton Woman, Salamano, Raymond, rear spectators), or un-submitted Meursault. Only Ending 3C (`MarionetteMask_3C`) drops vertical silver strings onto Meursault's wrists & shoulders.

---

## 1. 5-Zone Master World Coordinate Layout

### 1.1 Inter-Zone Spatial Isolation Summary (Guaranteed `>= 250m` Edge-to-Edge)

All 5 zones are arrayed linearly along `+Z` with a minimum **`316.0m`** static-architecture gap (`>= 250m` guaranteed even including distant sea planes), eliminating baked GI lightmap bleed, shadowmask leakage, and LightProbe cross-talk while staying `< 1700m` from world origin for sub-millimeter float32 precision.

| Zone | Hierarchy Root | World Origin `(X, Y, Z)` | Local Static Footprint `(X, Z)` | Footprint Size `(W × D)` | World Z Static Span | Edge-to-Edge Gap to Next Zone | Primary Reference Sheet |
| :---: | :--- | :---: | :---: | :---: | :---: | :---: | :--- |
| **Zone 1** | `Zone_MarengoVigil` | `(0, 0, 0)` | `X:[-24.0, +10.0]`<br>`Z:[-12.0, +14.0]` | `34.0m × 26.0m` | `[-12.0, +14.0]` | **316.0 m** | `Docs/V3_MultiViews/scenes/mv_act1_marengo.jpg` |
| **Zone 2** | `Zone_AlgiersBalcony` | `(0, 0, 420)` | `X:[-110.0, +110.0]`<br>`Z:[-90.0, +95.0]` | `220.0m × 185.0m` | `[+330.0, +515.0]` | **350.0 m** *(280m from outer sea plane `Z=+585`)* | `Docs/V3_MultiViews/scenes/mv_act2_waterfront.jpg`<br>`Docs/V3_MultiViews/scenes/mv_act2_ruelyon_casbah.jpg` |
| **Zone 3** | `Zone_BlindingBeach` | `(0, 0, 900)` | `X:[-45.0, +185.0]`<br>`Z:[-35.0, +55.0]` | `230.0m × 90.0m` *(~160m curved beach)* | `[+865.0, +955.0]` | **337.5 m** | `Docs/V3_MultiViews/scenes/mv_act3_masson_beach.jpg` |
| **Zone 4** | `Zone_MarionetteCourt` | `(0, 0, 1300)` | `X:[-10.0, +10.0]`<br>`Z:[-7.5, +15.5]` | `20.0m × 23.0m` | `[+1292.5, +1315.5]` | **331.0 m** | `Docs/V3_MultiViews/scenes/mv_act45_court_prison.jpg` |
| **Zone 5** | `Zone_PrisonCell` | `(0, 0, 1650)` | `X:[-3.5, +3.5]`<br>`Z:[-3.5, +3.5]` | `7.0m × 7.0m` *(non-baked star sky @ `Z_local=+28..+52`)* | `[+1646.5, +1653.5]` | — | `Docs/V3_MultiViews/scenes/mv_act45_court_prison.jpg` |

---

### 1.2 Zone 1 — Act 1: Marengo Asylum Compound (`Zone_MarengoVigil`, Origin `(0, 0, 0)`)

Fixes V2's single-room isolation and vaults by implementing authentic 1940s French-Algerian colonial indoor/outdoor transitions: **Sunlit Cypress Courtyard → Shaded Arched Stone Veranda → Flat-Beamed Skylight Mortuary Hall → Pure Indoor Corridor**.

#### Sub-Zone Coordinates & Elevations (Local = World)
| Sub-Zone | Local X Range | Local Z Range | Ground `Y` | Ceiling / Top `Y` | Key Architecture & Spatial Logic |
| :--- | :---: | :---: | :---: | :---: | :--- |
| **1A. Sunlit Cypress Courtyard** | `[-23.0, -9.2]` | `[-9.5, +9.5]` | `0.000m` | Open Sky | Ochre gravel court (`Mat_SunGoldSand`/`Mat_WarmOchre`), perimeter whitewashed walls (`H=3.6m`), West wrought-iron entry gate + brass plaque at `(-22.8, 0, 0.0)`, 6 tall cypresses (`Vigil_CypressTree.fbx`), 2 limestone benches at `(-16.0, 0, -7.2)` & `(-16.0, 0, +7.2)` (seat `Y=0.45m`). |
| **1B. Veranda Entry Steps** | `[-9.8, -9.2]` | `[-3.2, +3.2]` | `0.000 → +0.240m` | Open / Eave | 2 cream-stone risers (`0.12m` each) with smooth `AddSlopedBoxCollider` (`slope = 21.8°`). |
| **1C. Arched Stone Veranda** | `[-9.2, -5.0]` | `[-9.5, +9.5]` | `+0.240m` | `+4.10m` | Shaded flagstone cloister (`Mat_CreamStone`), 3 semicircular colonial arches along `X = -9.0` (`Z = -4.2, 0.0, +4.2`), exposed timber veranda rafters, clear view out to sunlit courtyard & two-story whitewashed asylum wing. |
| **1D. Flat-Beamed Skylight Mortuary Hall** | `[-5.0, +6.2]` | `[-6.5, +6.5]` | `+0.240m` | `+4.60m` | **Zero cross-vaults**. Flat whitewashed plaster ceiling with exposed mahogany cross-beams (`Z = -4.6, -2.75, -0.9, +0.95, +2.8, +4.65`), recessed central frosted skylight `verrière` (`4.2m × 3.4m` centered `(0.6, 4.60, 0.0)`), white-enamel pendant lamp hanging to `Y = 3.44m`. `Mat_VigilMosaicFloor` strictly clipped to `X:[-4.95, +6.15], Z:[-6.45, +6.45]` (terminates at stone door sills). Warm plaster walls + coral wainscot (`Y = 0.24 → 1.40m`). |
| **1E. Pure Indoor Director Corridor** | `[-5.0, +6.2]` | `[+6.5, +11.8]` | `+0.240m` | `+3.80m` | Entered via North wall solid mahogany double doors w/ transom (`X = +0.60, Z = +6.50`, half-open `35°`). Cool shaded pure-interior whitewashed corridor terminating at Director's Office closed double doors (`X = +0.60, Z = +11.65`). |

#### Zone 1 Key Landmarks, Actors & Spawn Points (Local = World)
- **Player Spawn (`VigilSpawn`)**: `(-18.50, 0.06, 0.00)`, yaw `+90°` (arrives in Sunlit Cypress Courtyard facing Arched Veranda & Mortuary Hall; can roam freely before entering!).
- **West Wall Cobalt French Doors (`X = -5.00`)**:
  - South Door (Exit / Funeral Trigger): `(-5.00, 0.24, -2.60)` — inward-opening double cobalt glazed leaves (`W=1.80m, H=2.95m`).
  - North Door (Open Passage): `(-5.00, 0.24, +2.60)` — propped open inward (`105°`) pouring veranda light into hall.
- **Center Coffin Assembly (`Vigil_CoffinAssembly.fbx`)**: `(+0.60, 0.24, +0.40)`, yaw `0°` (aligned N–S along hall axis, `>= 2.2m` clear walk-around aisle on all sides; 4 unscrewed lid screws at `Y = 1.54m`).
- **Sunlit Empty Rush Chair Trigger (`Vigil_RushChair_Tripo.fbx`)**: `(-1.45, 0.24, -1.65)`, yaw `+36°` (foreground center-left in diagonal afternoon sunbeam; seat top `Y = 0.690m` world = `0.240 + 0.450m`).
- **Actor Placements (all grounded at `Y = +0.240m`)**:
  - `Actor_Nurse` (seated, knitting, unobstructed `#E60012` red bandage): `(+2.35, 0.24, +1.55)`, yaw `-145°`.
  - `Actor_Caretaker` + `Vigil_SideTableCoffee` (tucked cleanly beside West wall pier between doors, never blocking doorways): Caretaker `(-3.65, 0.24, +0.10)` yaw `+92°`, Coffee Table `(-3.85, 0.24, -0.75)` yaw `+18°`.
  - `Actor_Perez` + 4 Elderly Inmates (`Actor_Elder_0..3`, seated in neat row along East wall below 2 high cobalt shutter windows at `X = +6.10, Z = -2.4 / +2.4`): `X = +5.10`, `Z = -3.4, -1.7, 0.0, +1.7, +3.4`, yaw `-90°`.
- **Walkable Nav Bounds**: Courtyard `X:[-22.4,-9.2], Z:[-8.8,+8.8], Y=0.00m` ↔ Ramp `X:[-9.8,-9.2], Z:[-3.2,+3.2]` ↔ Veranda `X:[-9.2,-5.0], Z:[-8.8,+8.8], Y=0.24m` ↔ Mortuary Hall `X:[-5.0,+5.8], Z:[-6.1,+6.1], Y=0.24m` (coffin box exclusion `X:[-0.55,+1.75], Z:[-0.75,+1.55]`) ↔ Indoor Corridor `X:[-4.6,+5.8], Z:[+6.1,+11.2], Y=0.24m`.
- **LightProbeGroups**: `VigilProbes_Courtyard` (`(-16, 1.4, 0)`, `12×2.4×16`, `4×2×4`), `VigilProbes_VerandaHall` (`(0.5, 1.6, 0)`, `18×2.4×14`, `6×3×5`), `VigilProbes_Corridor` (`(0.6, 1.5, 9.0)`, `9×2.2×4.5`, `4×2×2`).

---

### 1.3 Zone 2 — Act 2: Belcourt Port Town (`Zone_AlgiersBalcony`, Origin `(0, 0, 420)`)

Full **`220m × 180m`** Mediterranean port town organized into **3 Parallel Coastal Tiers** running East–West (`X ∈ [-110, +110]`, `Z_local ∈ [-90, +90]`). Cardinal convention: **`+Z` = North (Mediterranean Sea)**, **`-Z` = South (Hillside & Casbah)**, **`+X` = East (Commercial Cargo Port)**, **`-X` = West (Bathing Cove & Coastal Road to Masson's Beach)**.

```
                         NORTH (+Z_local = +95m, World Z = 515m)
   ~~~~~~~~~~~~~~~~~~~~~~~~ MEDITERRANEAN SEA (Y = -0.50m) ~~~~~~~~~~~~~~~~~~~~~~~~
   [1A. WEST BATHING COVE]     [1B. SAILBOAT BASIN]       [1C. EAST CARGO PORT]
   Rock Reef | Raft | Jetty    Mole Pier | 7 Sailboats    Lighthouse | Breakwater
   6 Blue/White Cabanas        ========================   2x Tripo Steamers | Crane
   ====== CORNICHE PALM PROMENADE (Z = +26..+36, Y=0.04) === Cargo Warehouses + ShipOffice
        || Sea-Alley W        || Sea-Alley C               || Dock Ave E
        || (X=-56)            || (X=-4)                    || (X=+54)
   [North Arcades] [CINÉMA + CAFÉ CÉLESTE + BILLIARD + GROCER] [East Shops]
   ==== RUE DE LYON HORIZONTAL E-W TRAM BOULEVARD (Z = -9.5..+13.5, Y=0.00) =======
        (Tram X=-78..+78 | Bus Stop & Colonial Bus X=-22..-34 | Fountain | Newsstand)
   [SW Casbah Mouth] [MEURSAULT 2F APT + REAL BALCONY (Y=4.35)] [South Townhouses]
   [SW CASBAH ARCH ALLEY]     [SOUTH TERRACED HILLSIDE Y=+2.4/+5.2/+8.4]  [NE COURTHOUSE
   (Kerosene Lamp, Y=0..3.6)  (Walkable Stone Stairs + Bay Overlook)       DOME Y=+18..38]
                         SOUTH (-Z_local = -90m, World Z = 330m)
```

#### Tier-by-Tier Coordinates & Elevations (Local Coordinates; add `(0, 0, 420)` for World)
| Tier / District | Local X Range | Local Z Range | Ground `Y` | Key Landmarks & Anchors |
| :--- | :---: | :---: | :---: | :--- |
| **Tier 1 · Corniche Palm Promenade** | `[-98.0, +98.0]` | `[+26.0, +36.0]` | `+0.040m` | `10m` wide cream-stone promenade, 12 date palms along `Z=+32.5`, modular `Algiers_CornicheBalustrade` along `Z=+35.8` (open at West Cove steps `X∈[-66,-58]` and East Cargo Quay `X∈[+36,+88]`). |
| **Tier 1A · West Bathing Cove (*Bains du Port*)** | `[-105.0, -34.0]` | `[+34.0, +82.0]` | Sand `0.00m`<br>Jetty `+0.550m`<br>Raft `+0.180m`<br>Sea `-0.500m` | Shielded by curving ochre reef promontories (`X=-102` & `X=-34`). 6 blue/white striped cabanas (`X=-78..-50, Z=+39.5`). Walkable Jetty `(-62.0, 0.0, +44.0)` extending North to `Z=+58.5` (anchor **`V3_WestBathingCove_Steps`** at `(-62.0, 0.55, +58.5)`). Floating Bathing Raft at `(-69.5, -0.34, +63.5)` (top deck `Y=+0.180m`). Far-West cliffside coastal road ramp at `(-102, 0→+4.5, +22)` visually leading to Masson's Beach. |
| **Tier 1B · Center Sailboat Basin** | `[-34.0, +34.0]` | `[+36.0, +82.0]` | Mole `+0.350m`<br>Sea `-0.500m` | Stone inner mole pier jutting North at `X=+10.0, Z∈[+36,+64]`. 7 moored sailboats (`Algiers_Sailboat.fbx`, `Y=-0.34m`) framed cleanly through Central Sea-Alley (`X=-4.0`). |
| **Tier 1C · East Commercial Cargo Port** | `[+34.0, +105.0]` | `[+26.0, +90.0]` | Quay `+0.060m`<br>Sea `-0.500m` | L-shaped concrete breakwater (`Z=+84.0, X∈[+30,+104]`) with **Harbor Lighthouse** at `(+36.0, 0.0, +84.0)`. **2× `Algiers_CargoSteamer_Tripo`** moored at `(+66.0, -0.50, +54.0)` (**`V3_EastCargoPier_Steamer`** anchor at `(+66.0, 0.06, +54.0)`) and `(+66.0, -0.50, +73.0)`. **Hero `Algiers_HarborCrane_Tripo`** at `(+75.5, 0.06, +58.0)` + secondary `Algiers_HarborCranePier` at `(+75.5, 0.06, +74.0)`. 2× `Algiers_CargoWarehouse` along `X=+91.0` (`Z=+46, +65`). **Shipping Office (`Algiers_ShippingOffice`)** at `(+78.0, 0.06, +29.5)` facing West/North onto cargo apron. |
| **Tier 2 · Rue de Lyon Horizontal Tram Boulevard** | `[-98.0, +98.0]` | `[-9.5, +13.5]` | Road `0.000m`<br>Sidewalks `+0.030m` | **Horizontal East–West roadway** (`Z∈[-5.0,+9.0]`, 14m wide). Dual steel rails at `Z=+0.60` (eastbound) & `Z=+3.40` (westbound), `X∈[-94,+94]`. 11 Catenary Arches rotated `90°` along `X = -80..+80` (`16m` pitch, wire `Y=3.850m`). **Patrolling `Algiers_BelcourtTram_Tripo`** runs `X∈[-78,+78]` along `Z=+0.60` (parent rotated `yaw = +90°` so `StreetcarPatrol` local-Z drives East–West cleanly!). South sidewalk furniture: **Tram/Bus Shelter** `(-22.0, 0.03, -8.2)` facing `+Z`, **Colonial Suburban Bus (`Algiers_ColonialBus_Tripo`)** staged in bus bay `(-34.0, 0.0, -5.2)` facing `-X`, **Corner Fountain** `(-14.5, 0.03, -7.8)`, **Newsstand Kiosk** `(+18.5, 0.03, -7.8)`. Tram Shadow Figures under North arcade at `(-22.5, 0.03, +10.4)`. |
| **Tier 2 · 3 Perpendicular Palm Sea-Alleys** | West: `[-59.6, -52.4]`<br>Center: `[-7.6, -0.4]`<br>East: `[+49.0, +59.0]` | `[+13.5, +26.0]` | `+0.030m` | Unobstructed north–south sightline corridors lined with date palms connecting Rue de Lyon to the Corniche: West frames Bathing Cove, Center frames Sailboats & East Crane from Meursault's Balcony, East opens directly into Cargo Port. |
| **Tier 2 · North Commercial Strip (Opposite Balcony)** | `[+1.5, +46.0]` | `[+13.5, +24.5]` | `+0.030m` | All rotated `yaw = 180°` (facing South `-Z` toward Meursault's Balcony): **Cinéma Fernandel** `(+7.5, 0, +15.0)`, **Café Céleste** `(+17.2, 0, +15.0)` w/ striped awning & 4 bistro tables on terrace `Z∈[+9.8,+13.4]`, **Raymond's Billiard Bar** `(+26.6, 0, +15.0)`, **Fruit Grocer Stall** `(+35.0, 0.03, +13.6)`. |
| **Tier 2 · Meursault 2F Apartment & Real Balcony** | `[-14.0, +14.0]` | `[-16.0, -8.3]` | Ground `0.000m`<br>2F Deck `+4.350m` | Facade along `Z = -11.8` facing North (`+Z`). Ground white stone entry steps **`V3_Apartment_WhiteSteps`** at `(0.0, 0.0, -10.2)` (Ending 3D reunion). Exterior Cream-Stone Staircase (`Algiers_ExteriorStaircase.fbx`) on East flank rising `Y = 0.000 → 4.350m` (`X=+9.5, Z=-4.2 → -11.6`, smooth sloped ramp collider `29.53°`). Continuous 2F Corridor Deck (`Y=4.350m, X∈[-12.0,+11.5], Z∈[-12.6,-10.4]`) with 3 apartment doors: Salamano `(-9.2)`, Meursault `(0.0)`, Raymond `(+6.5)`. **Overhanging 2F Iron Balcony (`Algiers_OverhangingBalcony.fbx`)** at `(0.0, 4.11, -10.4)` (top slab flush `Y=4.350m`, `X∈[-3.56,+3.56], Z∈[-10.4,-8.3]`, anchor **`V3_RueDeLyon_Balcony`**). |
| **Tier 3A · SW Casbah Old-Town Stepped Arch Alley** | `[-88.0, -18.0]` | `[-76.0, -13.5]` | `0.000 → +3.600m` | Mouth off South-West Rue de Lyon at `(-28.0, 0, -13.5)`. Stepped cobble alley ascending SW (`3` landings @ `Y=0.0, +1.80, +3.60m`, smooth sloped ramps). 2× **Flying Stone Arch Bridges (`Algiers_AlleyArchBridge`)** with overhead laundry lines & wall kerosene lantern at `(-34.0, 0.0, -24.5)` (`yaw = 0°`) and `(-46.5, 1.80, -36.0)` (`yaw = 28°`). `OldTownKeroseneLight` mounted at `(-31.82, 2.85, -23.35)`. |
| **Tier 3B · South Terraced Hillside Residences** | `[-10.0, +95.0]` | `[-82.0, -22.0]` | Tier 1 `+2.40m`<br>Tier 2 `+5.20m`<br>Tier 3 `+8.40m` | Stepped saffron/coral colonial townhouse rows climbing the Mediterranean slope. Walkable cream-stone hillside stairs (`X=+26.0, Z=-22.0 → -46.0`) reaching **Hillside Bay Overlook** at `(+32.0, +5.20, -48.0)`. |
| **Tier 3C · NE Distant Courthouse Hill & Dome** | `[+80.0, +110.0]` | `[-78.0, -46.0]` | Hill Base `+18.0m`<br>Dome Peak `+38.0m` | Non-walkable skyline landmark (`Algiers_CourthouseDome.fbx` centered `(+96.0, 18.0, -62.0)`) on terraced ochre ridge visible from Corniche, Bathing Cove, and Hillside Overlook — visually foreshadowing Act 4. |

#### Zone 2 Player Spawn & Canonical Dynamic NPC Anchors (Local to `(0, 0, 420)`)
- **Player Spawn (`BalconySpawn`)**: `(0.00, 4.41, -9.20)`, yaw `0°` (spawns directly on Meursault's real 2F Balcony overlooking Rue de Lyon & sea; Day 3 initial spawn optionally at West Bathing Cove `(-62.0, 0.61, +46.5)` facing Marie & floating raft).
- **Dynamic Relocation Anchors (`AlgiersScheduleDirector.cs`)**:
  - `MarieJettyAnchor`: `(-62.0, 0.55, +54.8)`, yaw `180°` (on West Bathing Jetty beside floating raft)
  - `MarieCinemaAnchor`: `(+7.5, 0.03, +11.4)`, yaw `180°` (under Cinéma Fernandel marquee)
  - `CelesteTerraceAnchor`: `(+16.8, 0.03, +11.6)`, yaw `180°` (at Café Céleste terrace)
  - `RobotCafeAnchor`: `(+19.8, 0.03, +12.2)`, yaw `-165°` (seated at Café Céleste window bistro chair)
  - `RobotTramAnchor`: `(-19.5, 0.03, -7.2)`, yaw `+25°` (standing beside Rue de Lyon Tram Stop)
  - `RaymondBilliardAnchor`: `(+26.6, 0.03, +11.5)`, yaw `172°` (outside Raymond's Billiard Bar)
  - `RaymondTramShadowAnchor`: `(-21.8, 0.03, -7.5)`, yaw `+15°` (in Tram Stop shadow pointing across boulevard)
  - `RaymondUpstairsAnchor`: `(+6.2, 4.35, -11.4)`, yaw `-90°` (outside Raymond's 2F apartment door)
  - `SalamanoAlleyAnchor`: `(-28.5, 0.03, -16.8)`, yaw `+12°` (at SW Casbah Arch Alley entrance with dog)
  - `SalamanoDoorwayAnchor`: `(-34.0, 0.03, -22.8)`, yaw `+18°` (under glowing Casbah wall kerosene lamp on Day 11 Lost Dog Night!)
  - `BossPierAnchor`: `(+74.5, 0.06, +32.0)`, yaw `-145°` (at East Shipping Office portico overlooking Cargo Steamers & Crane)
- **LightProbeGroups (7 District Volumes)**: `RueDeLyon_W`, `RueDeLyon_E`, `Balcony2F`, `WestBathingCove`, `CenterCorniche`, `EastCargoPort`, `SWCasbahAlley`.

---

### 1.4 Zone 3 — Act 3: Masson Sea-Facing Bungalow & ~160m Blinding Beach (`Zone_BlindingBeach`, Origin `(0, 0, 900)`)

Fixes V2's short 10m walk and enforces the user's explicit architectural lock: **Masson's Bungalow sits anchored into the rear sandstone cliff bluff, with its shaded blue-and-white veranda & front stairs facing NORTH (`+Z`) directly onto the turquoise Mediterranean sea and ~160m crescent beach**.

#### Sub-Zone Coordinates & Elevations (Local; add `(0, 0, 900)` for World)
| Sub-Zone | Local X Range | Local Z Range | Ground `Y` | Spatial & Gameplay Function |
| :--- | :---: | :---: | :---: | :--- |
| **3A. Rear Sandstone Cliff Backing** | `[-35.0, +160.0]` | `[-32.0, -9.5]` | `0.00 → +15.0m` | Continuous ochre/coral coastal dune bluff backing Masson's Bungalow and framing the southern boundary of the 160m beach (invisible cliff-toe collider along `Z = -8.8`). |
| **3B. Masson's Sea-Facing Bungalow** | `[-6.0, +6.0]` | `[-11.5, +1.5]` | Veranda `+1.150m`<br>Sand `0.000m` | `Beach_MassonBungalow.fbx` centered `(0.0, 0.0, -6.5)`, facing **North (`+Z`)** directly toward ocean! Covered shaded veranda (`X∈[-5.2,+5.2], Z∈[-4.5,-1.0], Y=+1.150m`) with blue-white striped canvas awning, wine table (`(-2.1, 1.15, -2.5)`), **Marie** `(-2.8, 1.15, -2.4)` & **Raymond** `(+2.6, 1.15, -2.6)`, and central timber front stairs descending `Z = -1.0 → +1.2` (`Y: 1.15 → 0.00m`, smooth sloped ramp collider `27.6°`). Anchor **`V3_Beach_MassonVeranda`** at `(0.0, 1.15, -2.4)`. |
| **3C. ~160m Curved Golden Beach Corridor** | `[-8.0, +158.0]` | `[-8.5, +17.5]` | `0.000 → +0.600m` | `Beach_CurvedSandTerrain.fbx` (`185m × 52m` faceted dune mesh w/ exact `MeshCollider`). Walkable beach sweep runs **West→East `X = +0.0 → +156.0` (`156m` true walking distance!)** along a gentle crescent bay (`Z_waterline(x) = +13.0 + 6.5 * sin(π * x / 160)`). 4× tiled `Beach_OceanWaves.fbx` curl cleanly along the crescent waterline (`Y = -0.18m`), backed by cobalt deep sea (`Z ∈ [+22, +95]`). Blazing faceted sun disc overhead at `(+78.0, +48.0, +72.0)`. |
| **3D. Terracotta Spring Headland & Cove** | `[+154.0, +178.0]` | `[-18.0, +24.0]` | Sand `+0.140m`<br>Cliff `+11.8m` | `Beach_SpringCoveHeadland.fbx` centered `(+166.0, -0.25, +1.5)` projecting northward into surf to cast a deep ultramarine shadow cave/overhang over the **Freshwater Spring Basin** (`(+160.5, 0.16, +1.2)`, `3.2m × 2.5m` turquoise pool ringed by 12 faceted pebbles). **Musa (`Beach_Musa`)** at `(+159.4, 0.14, +0.6)`, yaw `-96°` facing West. Anchor **`V3_Beach_SpringConfrontation`** at `(+155.5, 0.14, +0.8)`. |

- **Player Spawn (`BeachSpawn`)**: `(0.00, 1.21, -2.60)`, yaw `+24°` (stands on Masson's shaded sea-facing veranda looking out over turquoise surf and the sweeping 160m golden beach toward the distant red headland!).
- **Walkable Nav Bounds**: Veranda `X:[-5.0,+5.0], Z:[-4.3,-1.1], Y=1.15m` ↔ Front Stair Ramp `X:[-1.15,+1.15], Z:[-1.1,+1.3]` ↔ Curved Beach Corridor `X:[-6.0,+158.0], Z:[-8.2, Z_waterline(x)-1.0]`, clamped by surf-edge invisible rail & rear dune collider.
- **Distance-Driven Heat Escalation Curve**: `walkProgress01 = InverseLerp(12f, 152f, playerLocalX)` smoothly scales `SensoryHeat (0.35 → 1.00)`, `VertigoTarget (0.05 → 0.92)`, `OrdealController` walk drag (`1.00 → 0.34`), and automatically transitions FP hands (`None` on shaded veranda → `ShieldSun` across mid-beach `X ∈ [35, 130]` → `Revolver` approaching headland `X >= 135`).

---

### 1.5 Zone 4 — Act 4: Realistic French *Cour d'Assises* (`Zone_MarionetteCourt`, Origin `(0, 0, 1300)`)

Rebuilt from scratch to match an authentic 1940s French Assize Court (*Cour d'Assises*) per `mv_act45_court_prison.jpg` and the **Strings-Only / Zero Cross-Paddles / Unstrung Friends** mandate.

#### Architectural Shell & Zone Elevations (Local; add `(0, 0, 1300)` for World)
- **Hall Interior**: `18.4m W (X ∈ [-9.2, +9.2]) × 21.6m D (Z ∈ [-6.6, +15.0]) × 9.6m H`.
- **Upper Shadow Void (`Y = 6.80 → 9.60m`)**: Deep ultramarine-dark coffered ceiling shadow vault (`Mat_PrisonFloor`/`CellNightBlue`) from which ultra-thin glowing silver strings descend straight down vertically (`Y = 9.50m → actor anchors`) — **ZERO wooden gantry bars, ZERO wooden cross-paddles**.
- **West Wall (`X = -9.20`)**: 4 tall arched colonial windows (`Court_TallWindowUnit.fbx`, `Z = -1.5, +2.5, +6.5, +10.5`, sill `Y = 1.45m`) pouring warm diagonal volumetric sunbeams into the well of the court.
- **Ceiling Fans**: 2 slow colonial ceiling fans (`Court_CeilingFan.fbx`) hung at `(-3.4, 6.80, +6.2)` and `(+3.4, 6.80, +6.2)`.

#### Authentic French *Cour d'Assises* Seating, Coordinates & String-Ownership Contract

| Courtroom Station | Local Position `(X, Y, Z)` | Yaw | Asset / Actors | Vertical Silver Strings? |
| :--- | :---: | :---: | :--- | :---: |
| **Judge & Assessors Dais** | `(0.00, 0.00, +11.80)` | `180°` | 2-step chamfered mahogany dais (`Y = 0.00 → +0.26 → +0.78m`), monumental arched wooden backdrop (`Z = +14.6`), twin judicial chamber doors (`X = ±6.2`). | — |
| **Center 3-Seat Judge + Assessors Bench** | `(0.00, 0.78, +11.40)` | `180°` | `Court_ThreeSeatJudgeBench.fbx`: Presiding Judge `(0.0, 0.78, +12.35)` + Left Assessor `(-1.95, 0.78, +12.25)` + Right Assessor `(+1.95, 0.78, +12.25)` | **YES — STRUNG** (`RegisterJudicialPuppet`) |
| **Clerk Desk (*Greffier*)** | `(0.00, 0.26, +9.25)` | `180°` | `Court_ClerkDesk.fbx` + seated `Court_Clerk` `(0.0, 0.26, +9.85)` | **YES — STRUNG** (`RegisterJudicialPuppet`) |
| **Right 2-Row Tiered Jury Box (*Banc des Jurés*)** | `(+6.80, 0.00, +6.70)` | `-90°` | `Court_TieredJuryBox.fbx`: Row 1 (`X=+5.90, Y=0.32m`) × 6 Jurors (`Z=+3.2..+10.2`, `1.4m` pitch); Row 2 (`X=+7.30, Y=0.72m`) × 6 Jurors (`Z=+3.2..+10.2`). | **YES — ALL 12 STRUNG** (`RegisterJudicialPuppet`) |
| **Left Prosecutor Podium (*Ministère Public*)** | `(-4.60, 0.00, +5.40)` | `+128°` | `Court_ProsecutorLectern.fbx` + standing `Court_Prosecutor` `(-5.15, 0.00, +5.85)` (scarlet sash) | **YES — STRUNG** (`RegisterJudicialPuppet`) |
| **Center Witness Bar (*Barre des Témoins*)** | `(0.00, 0.00, +5.80)` | `0°` | `Court_WitnessBar.fbx` + `WitnessStandAnchor` `(0.00, 0.00, +5.15)` facing Judge (`yaw = 0°`). Dynamic Beat 2 witnesses (`Witness_Celeste`, `Witness_Marie`, `Witness_Salamano`, etc.) | **NO — NEVER STRUNG** |
| **Foreground Mahogany Defendant Dock** | `(0.00, 0.00, +1.40)` | `0°` | `Court_DefendantDock.fbx` (anchor **`V3_Court_DefendantDock`** at `(0.0, 0.0, +1.40)`). Player spawn `CourtSpawn` at `(0.0, 0.06, +0.25)` inside open rear of dock. | **NO** *(Ending 3C ONLY drops vertical silver strings onto Meursault's wrists/shoulders — ZERO cross-paddles!)* |
| **Left-Side & Rear Public Gallery** | Rear: `Z = -3.40` (`X = ±4.6`)<br>Left: `X = -7.20` (`Z = +2.8, +6.4`) | Rear `0°`<br>Left `+90°` | Separated by `Court_GalleryDividerRail.fbx` along `Z = -1.20`. Friends seated cleanly in view: `Gallery_Marie`, `Gallery_Celeste`, `Gallery_Nurse`, `Gallery_RobotWoman`, `Gallery_Salamano`, plus rear public spectators. | **NO — STRICTLY UNSTRUNG (0 STRINGS)** |

- **Walkable Nav Bounds (Zone 4)**: Pre-trial dock approach well `X ∈ [-1.10, +1.10], Z ∈ [-0.85, +1.95], Y = 0.000m` (player can step up to the front mahogany rail, turn to view the unstrung friends in the gallery, look up at the fans & judicial strings, and press `[E]` to grip the dock rail and commence the trial).

---

### 1.6 Zone 5 — Act 5: Condemned Prison Cell (`Zone_PrisonCell`, Origin `(0, 0, 1650)`)

Barrel-vaulted Mediterranean stone condemned cell (`mv_act45_court_prison.jpg`) designed for unhurried philosophical solitude before the Chaplain's intrusion.

#### Cell Geometry & Key Props (Local; add `(0, 0, 1650)` for World)
- **Vaulted Cell Enclosure (`Prison_VaultedCellShell.fbx`)**: Clear interior `5.2m W (X ∈ [-2.6, +2.6]) × 5.4m D (Z ∈ [-2.7, +2.7]) × 4.20m H` barrel vault, cold blue-stone walls (`Mat_PrisonStone`) and flagged floor (`Mat_PrisonFloor`, `Y = 0.000m`).
- **North Wall High Barred Starry Window (`Prison_BarredWindow.fbx`)**: Centered at `(0.00, 1.65, +2.65)` (anchor **`V3_Prison_StarryWindow`**), iron bars opening cleanly onto `StarSkyAnchor` (`(0.0, 4.2, +28.0)`), 12 subtle celestial glints + crescent moon + `NightSeaHorizon` (`(0.0, -2.5, +52.0)`). Volumetric silver-blue moonlight shaft (`PrisonMoonlightShaftA/B`) slanting down to floor center `(0.0, 0.0, +1.1)`.
- **West Wall Wrought-Iron Cot (`Prison_IronCot.fbx`)**: `(-1.82, 0.00, -0.35)`, yaw `0°`, pillow at North end (`Z = +0.45`), mattress top `Y = 0.620m` (anchor `V3_Prison_CotLiePos` at `(-1.82, 0.85, +0.30)` looking up toward barred window & vault ceiling).
- **Wooden Stool w/ Folded Czech Traveler Newspaper (`Prison_StoolCzechPaper.fbx`)**: `(+1.15, 0.00, +1.65)`, yaw `-28°` (catching the edge of the silver moonlight shaft so the yellowed newspaper clipping reads immediately!).
- **East Wall Arched Peephole Iron Door (`Prison_ArchedPeepholeDoor.fbx`)**: `(+2.55, 0.00, +0.40)`, yaw `-90°` (anchor **`V3_Prison_PeepholeDoor`**), studded dark wood/iron arch with glowing warm amber peephole (`Accent_WindowGlow` + soft baked corridor glow `PrisonPeepholeLight` at `(+2.25, 1.55, +0.40)`).
- **Chaplain (`Prison_Chaplain`)**: Inactive on initial entry (`SetActive(false)`) during player solitude; enters to `(+0.55, 0.00, +1.15)`, yaw `-162°` when player triggers `prison_door_footsteps` (also placed here by `RestoreDefaultStaging()` for QA & replay safety!).
- **Player Spawn (`PrisonSpawn`)**: `(-0.30, 0.06, -1.65)`, yaw `+6°` (frames Iron Cot on left, Barred Starry Window & Moonlight Shaft ahead, Czech Newspaper Stool & Glowing Peephole Door on right).
- **Walkable Nav Bounds**: `X ∈ [-1.15, +2.10], Z ∈ [-2.15, +2.10], Y = 0.000m` (cot footprint excluded when standing; entered via `SmoothLieOnCot`).

---

## 2. Pre-Modeling Asset Split Table (Blender Precision Architecture vs. Tripo Hero Sculptural Assets)

### 2.1 Tripo v2.5 Multi-View Hero Sculptural Assets (5 Candidates → `Assets/_Project/Models/TripoHero/`)

All 5 assets MUST be generated from their locked 4-view reference sheets in `Docs/V3_MultiViews/tripo_inputs/` and passed through a mandatory **Blender Post-Processing Normalization Gate** before Unity import:
1. Decimate / remesh cleanly to `2,500 – 8,500` triangles, triangulate, and apply **`use_smooth = False`** (hard flat-faceted normals) + `bmesh.ops.recalc_face_normals` (zero inverted normals!).
2. Scale to **exact Target Dimensions (meters)**, place pivot at **bottom-center `Y = 0.000m`** (`+Z` forward), apply transforms, and re-export `.fbx` (`axis_forward="-Z"`, `axis_up="Y"`).
3. Strip Tripo raw PBR materials and assign **exact canonical slot names** (`Mat_*` / `Accent_*`) by mesh region so zero non-canonical materials enter Unity.

| # | Target FBX Filename | Unity Target Folder | Pre-Modeling 4-View Sheet | Target Dimensions `(W × D × H)` | Pivot & Forward | Unity Collision Requirement | Canonical Material Slots | Placement & Fallback |
| :-: | :--- | :--- | :--- | :---: | :---: | :--- | :--- | :--- |
| 1 | `Algiers_CargoSteamer_Tripo.fbx` | `Assets/_Project/Models/TripoHero/` | `Docs/V3_MultiViews/tripo_inputs/tripo_ref_steamer.jpg` | `6.20m × 24.00m × 8.80m` | Bottom-center waterline `Y=0`, bow `+Z` | Solid `BoxCollider` (`6.0 × 8.5 × 23.5m`) | `Mat_WroughtIron`, `Mat_TerracottaDark`, `Mat_WarmPlaster`, `Mat_WarmOchre`, `Mat_MahoganyWood`, `Mat_BrassGold`, `Mat_DeepOcean` | Zone 2 East Cargo Port ×2 (`(+66, -0.5, +54)` & `(+66, -0.5, +73)`) |
| 2 | `Algiers_BelcourtTram_Tripo.fbx` | `Assets/_Project/Models/TripoHero/` | `Docs/V3_MultiViews/tripo_inputs/tripo_ref_tram.jpg` | `2.25m × 6.80m × 3.850m` *(exact pantograph shoe @ `Y=3.850m`!)* | Bottom-center rail contact `Y=0`, travel `+Z` | Dynamic `BoxCollider` (`2.20 × 2.95 × 6.65m`) | `Accent_TramRed`, `Accent_TramGold`, `Mat_CreamStone`, `Mat_WroughtIron`, `Mat_BrassGold`, `Mat_DeepOcean`, `Accent_WindowGlow` | Zone 2 Rue de Lyon E–W Track (`StreetcarPatrol`); fallback `Algiers_Streetcar.fbx` |
| 3 | `Algiers_HarborCrane_Tripo.fbx` | `Assets/_Project/Models/TripoHero/` | `Docs/V3_MultiViews/tripo_inputs/tripo_ref_crane.jpg` | `4.40m × 7.20m × 10.60m` | Bottom-center plinth `Y=0`, boom `+Z` | Composite `BoxCollider` base (`3.8 × 3.2 × 3.8m`) + trigger | `Mat_WroughtIron`, `Mat_TerracottaDark`, `Mat_BrassGold`, `Mat_CreamStone`, `Mat_DeepOcean` | Zone 2 East Cargo Quay `(+75.5, 0.06, +58.0)`; fallback `Algiers_HarborCranePier.fbx` |
| 4 | `Algiers_ColonialBus_Tripo.fbx` | `Assets/_Project/Models/TripoHero/` | `Docs/V3_MultiViews/tripo_inputs/tripo_ref_bus.jpg` | `2.45m × 8.20m × 3.15m` | Bottom-center tire contact `Y=0`, hood `+Z` | Solid `BoxCollider` (`2.45 × 3.10 × 8.10m`) + boarding trigger | `Mat_CreamStone`, `Mat_CobaltShutter`, `Mat_WarmOchre`, `Mat_WroughtIron`, `Mat_BrassGold`, `Mat_DeepOcean`, `Accent_WindowGlow` | Zone 2 Rue de Lyon Bus Bay `(-34.0, 0.0, -5.2)`, yaw `-90°` |
| 5 | `Vigil_RushChair_Tripo.fbx` | `Assets/_Project/Models/TripoHero/` | `Docs/V3_MultiViews/tripo_inputs/tripo_ref_chair.jpg` | `0.48m × 0.48m × 0.94m` *(exact seat top @ `Y=0.450m`!)* | Bottom-center legs `Y=0`, seat front `+Z` | Solid `BoxCollider` (`0.46 × 0.92 × 0.46m`) + trigger | `Mat_MahoganyWood`, `Mat_WarmOchre`, `Mat_AmberCoffin` | Zone 1 Sunlit Empty Chair Trigger `(-1.45, 0.24, -1.65)`; fallback `Vigil_WoodenChair.fbx` |

---

### 2.2 NEW V3 Blender Precision Architecture Assets (`Assets/_Project/Models/Scenes/`)

Built exclusively in Blender Python (`Tools/Blender/scene_*.py`) via `FacetedBuilder` for exact millimeter floor-height alignment, watertight openings, crisp bevels, and zero UV/normal defects.

| Zone | Blender Script | Target FBX Filename (`Assets/_Project/Models/Scenes/`) | Target Dimensions `(W × D × H)` | Pivot & Orientation | Collision Requirement | Canonical Material Slots |
| :-: | :--- | :--- | :---: | :---: | :--- | :--- |
| **Z1** | `scene_vigil.py` | `Vigil_SkylightMortuaryShell.fbx` | `11.60m × 18.80m × 4.85m` | Floor top `Y=0.000` (placed at `Y=0.240m`), hall + north corridor `+Z` | Composite `BoxCollider` per wall (leaving West French Doors & North Corridor Doorway open!) | `Mat_WarmPlaster`, `Mat_CoralTerracotta`, `Mat_MahoganyWood`, `Mat_CreamStone`, `Accent_WindowGlow` |
| **Z1** | `scene_vigil.py` | `Vigil_ArchedVerandaBay.fbx` | `4.40m × 19.00m × 4.35m` | Veranda deck `Y=0.000` (placed at `Y=0.240m`), arches face `-X` | Floor `BoxCollider` + pier `BoxCollider`s + west entry sloped ramp | `Mat_WarmPlaster`, `Mat_CreamStone`, `Mat_WarmOchre`, `Mat_MahoganyWood` |
| **Z1** | `scene_vigil.py` | `Vigil_MarengoCourtyardWall.fbx` | `14.20m × 19.40m × 3.80m` | Bottom-center `Y=0`, West gate `-X` | Perimeter `BoxCollider`s + 2 bench `BoxCollider`s | `Mat_WarmPlaster`, `Mat_CreamStone`, `Mat_WroughtIron`, `Mat_BrassGold`, `Mat_TerracottaDark` |
| **Z1** | `scene_vigil.py` | `Vigil_CypressTree.fbx` | `1.60m × 1.60m × 6.40m` | Bottom-center trunk `Y=0` | Trunk `BoxCollider` (`0.6 × 3.0 × 0.6m`) | `Mat_PalmTrunk`, `Mat_PalmEmerald` |
| **Z1** | `scene_vigil.py` | `Vigil_FrenchDoorDouble.fbx` | `1.84m × 0.36m × 2.95m` | Threshold bottom-center `Y=0`, leaves open `+Z` | Leaf `BoxCollider` (disabled on open passage; trigger on Exit Door) | `Mat_CobaltShutter`, `Mat_MahoganyWood`, `Mat_BrassGold`, `Mat_DeepOcean` |
| **Z1** | `scene_vigil.py` | `Vigil_EnamelPendantLamp.fbx` | `0.56m × 0.56m × 1.16m` | Canopy top `Y=0.000`, hangs down to `Y=-1.160m` | None (overhead) | `Mat_WarmPlaster`, `Mat_BrassGold`, `Mat_WroughtIron`, `Accent_WindowGlow` |
| **Z2** | `scene_algiers.py` | `Algiers_CargoWarehouse.fbx` | `16.00m × 10.00m × 7.60m` | Bottom-center `Y=0`, loading arches face `+Z` | Solid `BoxCollider` (`16.0 × 7.4 × 9.8m`) | `Mat_SaffronWall`, `Mat_WarmOchre`, `Mat_CoralTerracotta`, `Mat_TerracottaDark`, `Mat_CreamStone`, `Mat_WroughtIron` |
| **Z2** | `scene_algiers.py` | `Algiers_HarborLighthouse.fbx` | `4.40m × 4.40m × 14.50m` | Bottom-center `Y=0` | `BoxCollider` (`4.2 × 14.0 × 4.2m`) | `Mat_WarmPlaster`, `Mat_CreamStone`, `Mat_WroughtIron`, `Mat_BrassGold`, `Accent_WindowGlow` |
| **Z2** | `scene_algiers.py` | `Algiers_ShippingOffice.fbx` | `12.00m × 8.50m × 8.80m` | Bottom-center `Y=0`, portico & desk alcove face `+Z` | Walkable portico floor + rear/side wall `BoxCollider`s + desk trigger | `Mat_WarmPlaster`, `Mat_CreamStone`, `Mat_SaffronWall`, `Mat_TerracottaDark`, `Mat_CobaltShutter`, `Mat_MahoganyWood`, `Mat_BrassGold` |
| **Z2** | `scene_algiers.py` | `Algiers_CornicheBalustrade.fbx` | `8.00m × 0.48m × 1.06m` | Bottom-center `Y=0`, sea side `+Z` | `BoxCollider` (`8.0 × 1.15 × 0.48m`) | `Mat_CreamStone`, `Mat_WarmOchre` |
| **Z2** | `scene_algiers.py` | `Algiers_HillsideTerraceBlock.fbx` | `14.00m × 9.00m × 10.50m` | Bottom-center `Y=0`, sea-facing facade `+Z` | Solid `BoxCollider` (`14.0 × 10.4 × 8.8m`) | `Mat_SaffronWall`, `Mat_CoralTerracotta`, `Mat_WarmPlaster`, `Mat_CreamStone`, `Mat_TerracottaDark`, `Mat_CobaltShutter`, `Mat_TurquoiseShutter` |
| **Z2** | `scene_algiers.py` | `Algiers_HillsideStairs.fbx` | `3.20m × 4.80m × 2.40m` | Bottom step front-center `Y=0`, climbs `+Z` to `Y=2.400m` | Sloped `BoxCollider` ramp (`26.57°`) + side cheek wall colliders | `Mat_CreamStone`, `Mat_WarmOchre`, `Mat_WroughtIron` |
| **Z2** | `scene_algiers.py` | `Algiers_CourthouseDome.fbx` | `22.00m × 16.00m × 20.00m` | Bottom-center `Y=0`, pediment faces `+Z` | None (distant skyline landmark) | `Mat_WarmPlaster`, `Mat_CreamStone`, `Mat_WarmOchre`, `Mat_BrassGold` |
| **Z2** | `scene_algiers.py` | `Algiers_CoveBreakwaterRock.fbx` | `16.00m × 12.00m × 5.40m` | Bottom-center `Y=0` | `BoxCollider` perimeter blockers | `Mat_WarmOchre`, `Mat_CoralTerracotta`, `Mat_TerracottaDark` |
| **Z2** | `scene_algiers.py` | `Algiers_ChangingCabanaRow.fbx` | `4.80m × 2.00m × 2.85m` | Bottom-center `Y=0`, doors face `+Z` | Solid `BoxCollider` (`4.8 × 2.8 × 2.0m`) | `Mat_CobaltShutter`, `Mat_CreamStone`, `Mat_MahoganyWood`, `Mat_BrassGold` |
| **Z2** | `scene_algiers.py` | `Algiers_BreakwaterQuayWall.fbx` | `12.00m × 4.20m × 2.80m` | Deck top `Y=0.000` (skirt to `Y=-2.80m`) | Walkable `BoxCollider` deck | `Mat_CreamStone`, `Mat_WarmOchre`, `Mat_WroughtIron` |
| **Z3** | `scene_beach_prison_fp.py` | `Beach_MassonBungalow.fbx` | `10.60m × 8.20m × 5.20m` | Ground contact `Y=0`, **veranda & front stairs face `+Z` (Sea!)**; deck `Y=1.150m` | Walkable veranda `BoxCollider` (`Y=1.15m`) + sloped stair ramp (`27.6°`) + cabin wall solid + railing guards | `Mat_MahoganyWood`, `Mat_WarmOchre`, `Mat_TerracottaDark`, `Mat_CoralTerracotta`, `Mat_CobaltShutter`, `Mat_CreamStone`, `Mat_BrassGold` |
| **Z3** | `scene_beach_prison_fp.py` | `Beach_CurvedSandTerrain.fbx` | `185.00m × 52.00m × 3.20m` | Center `Y=0` (beach flats `Y=0.00..0.60m`, rear berm `Y=3.2m`) | **Walkable `MeshCollider`** (non-convex static) | `Mat_SunGoldSand`, `Mat_WarmOchre` |
| **Z3** | `scene_beach_prison_fp.py` | `Beach_SpringCoveHeadland.fbx` | `22.00m × 20.00m × 11.80m` | Bottom-center `Y=0`, shaded spring cove faces `-X/+Z` | Composite `BoxCollider`s around cliff faces (leaving spring basin approachable!) | `Mat_CoralTerracotta`, `Mat_TerracottaDark`, `Mat_WarmOchre` |
| **Z4** | `scene_courtroom.py` | `Court_ThreeSeatJudgeBench.fbx` | `6.80m × 1.85m × 1.58m` | Bottom-center `Y=0` (placed on dais `Y=0.78m`), front faces `+Z` (rotated `180°`) | Solid `BoxCollider` (`6.8 × 1.58 × 1.85m`) | `Mat_MahoganyWood`, `Mat_WarmOchre`, `Mat_BrassGold`, `Mat_TurquoiseShutter` |
| **Z4** | `scene_courtroom.py` | `Court_ClerkDesk.fbx` | `2.40m × 1.15m × 0.96m` | Bottom-center `Y=0` (placed at `Y=0.26m`), front faces `+Z` | Solid `BoxCollider` (`2.4 × 0.96 × 1.15m`) | `Mat_MahoganyWood`, `Mat_WarmOchre`, `Mat_CreamStone`, `Mat_BrassGold` |
| **Z4** | `scene_courtroom.py` | `Court_TieredJuryBox.fbx` | `3.40m × 9.20m × 1.75m` | Bottom-center `Y=0`, faces `+Z` (rotated `-90°` to face West) | Solid `BoxCollider` front enclosure | `Mat_MahoganyWood`, `Mat_WarmOchre`, `Mat_BrassGold` |
| **Z4** | `scene_courtroom.py` | `Court_WitnessBar.fbx` | `2.20m × 0.55m × 1.08m` | Bottom-center `Y=0` | `BoxCollider` (`2.2 × 1.08 × 0.55m`) | `Mat_MahoganyWood`, `Mat_WarmOchre`, `Mat_BrassGold` |
| **Z4** | `scene_courtroom.py` | `Court_GalleryDividerRail.fbx` | `7.60m × 0.28m × 1.04m` | Bottom-center `Y=0` | `BoxCollider` (`7.6 × 1.04 × 0.28m`) | `Mat_MahoganyWood`, `Mat_WarmOchre` |
| **Z5** | `scene_beach_prison_fp.py` | `Prison_VaultedCellShell.fbx` | `5.80m × 6.00m × 4.45m` | Floor top `Y=0.000`, window cutout `+Z`, door cutout `+X` | Floor + 4 wall `BoxCollider`s | `Mat_PrisonStone`, `Mat_PrisonFloor` |
| **Z5** | `scene_beach_prison_fp.py` | `Prison_ArchedPeepholeDoor.fbx` | `1.45m × 0.34m × 2.45m` | Bottom-center `Y=0`, interior face `+Z` | Solid `BoxCollider` + trigger `prison_door_footsteps` | `Mat_PrisonStone`, `Mat_MahoganyWood`, `Mat_WroughtIron`, `Mat_BrassGold`, `Accent_WindowGlow` |
| **Z5** | `scene_beach_prison_fp.py` | `Prison_StoolCzechPaper.fbx` | `0.44m × 0.44m × 0.52m` | Bottom-center `Y=0`, paper top `Y=0.52m` | Solid `BoxCollider` + trigger `prison_czech_paper` | `Mat_MahoganyWood`, `Mat_WarmOchre`, `Mat_CreamStone` |

### 2.3 Reused & Preserved V2 Blender Assets (`Assets/_Project/Models/Scenes/`)
- **Zone 1**: `Vigil_CoffinAssembly.fbx`, `Vigil_SideTableCoffee.fbx`, `Vigil_LouveredShutterDoor.fbx`, `Vigil_WoodenChair.fbx`, `Prop_CanaryMug.fbx` *(note: `Vigil_VaultedBackWall.fbx` is retired from Zone 1 in V3)*.
- **Zone 2**: All 18 V2 `Algiers_*.fbx` modules (`Algiers_FacadeArcadeUnit`, `Algiers_OverhangingBalcony`, `Algiers_ExteriorStaircase`, `Algiers_CinemaFacade`, `Algiers_BathingJettyRaft`, `Algiers_BathingRaft`, `Algiers_HarborCranePier`, `Algiers_AlleyArchBridge`, `Algiers_CornerFountain`, `Algiers_NewsstandKiosk`, `Algiers_TramBusStop`, `Algiers_GrocerStall`, `Algiers_BistroSet`, `Algiers_PalmTree`, `Algiers_Sailboat`, `Algiers_StreetLamp`, `Algiers_CatenaryArch`, `Algiers_Streetcar`).
- **Zone 3**: `Beach_CoastalCliff.fbx`, `Beach_OceanWaves.fbx`.
- **Zone 4**: `Court_DefendantDock.fbx`, `Court_ProsecutorLectern.fbx`, `Court_GalleryBench.fbx`, `Court_TallWindowUnit.fbx`, `Court_PilasterWallBay.fbx`, `Court_CeilingFan.fbx`, `Court_CofferedCeilingTile.fbx`, `Prop_JudgeToque.fbx`.
- **Zone 5 & First-Person**: `Prison_IronCot.fbx`, `Prison_BarredWindow.fbx`, `FP_LeftHand.fbx`, `FP_RightHand.fbx`, `FP_Revolver.fbx`, `FP_Cigarette.fbx`.

---

## 3. Diegetic Spatial Agency Trigger & Interactable ID Contract

> **Core Agency Rule**: Every Act enters in **Free Exploration Mode** (zero bottom choice bars, zero forced popups, zero silence countdown pressure). Looking at an interactable displays only a restrained French paper tag `[E] ...`. Leisure activities NEVER consume Belcourt daily action slots; main-plot state transitions fire ONLY when the player performs the corresponding embodied spatial action.

### 3.1 Act 1 — Marengo Asylum Compound (`Zone_MarengoVigil`, Origin `(0, 0, 0)`)

| Interactable ID | Kind | World Coord `(X, Y, Z)` | Gaze Prompt (`[E] ...`) | Embodied Action & State-Machine Transition |
| :--- | :---: | :---: | :--- | :--- |
| `vigil_courtyard_plaque` | Inspect | `(-22.40, 1.45, 0.00)` | `[E] 阅读马朗戈养老院铜牌` | Logs sensory line; `VigilFreeRoam` unchanged. |
| `vigil_courtyard_bench` | Leisure | `(-16.00, 0.55, -7.20)` | `[E] 在柏树荫石凳小坐抽烟` | `SmoothSitOnSeat(1.4f)` → `PlayLeisureSmokeCigarette(2.6f)` → `[E]` `SmoothStandUp(1.2f)`. No plot advance. |
| `vigil_coffin` | Inspect | `(+0.60, 0.90, +0.40)` | `[E] 端详松木棺与四枚未拧紧螺丝` | Logs `INSP_COFFIN_BOLTS` (+1 Lucidity); `VigilFreeRoam` unchanged. |
| `vigil_shutter` | Inspect | `(+5.85, 1.85, +0.00)` | `[E] 推开钴蓝百叶窗缝` | Logs `INSP_VIGIL_SHUTTER` (+1 Lucidity). |
| `vigil_nurse` | Inspect | `(+2.35, 1.10, +1.55)` | `[E] 凝视静默织毛线的红绷带护士` | Logs `INSP_VIGIL_NURSE` (+1 Lucidity). |
| `vigil_coffee` | Leisure / Inspect | `(-3.85, 0.72, -0.75)` | `[E] 端起看门人的热牛奶咖啡` | `PlayLeisureDrinkCoffee(2.2f)` + logs `INSP_VIGIL_COFFEE`. |
| **`vigil_empty_chair`** | **Main Trigger** | `(-1.45, 0.75, -1.65)` | `[E] 坐上棺木旁的空木椅守灵` | **`SmoothSitOnSeat(eye=(-1.45, 1.32, -1.65), look=(+0.60, 1.05, +0.40), 1.4f)`** → transitions `VigilFreeRoam` → `VigilSeatedBeat0` (coffee/coffin beat, `TornPaper 3.2s`) → `VigilSeatedBeat1` (midnight smoking) → `SmoothStandUp(1.2f)` → `VigilReadyToExit`. |
| **`vigil_exit_french_doors`** | **Act Exit Trigger** | `(-5.00, 1.50, -2.60)` | `[E] 推开钴蓝落地大门迈入烈日院落` | Active only in `VigilReadyToExit` → triggers `VigilFuneralSunGlare` (Day 2 black-tar road) → `EnterAlgiersAfterPrologue()` (`GameStage.AlgiersBalconyCalendar`). |

---

### 3.2 Act 2 — Belcourt Port Town (`Zone_AlgiersBalcony`, Origin `(0, 0, 420)`)

*(All coordinates below are **World Coordinates** = Local + `(0, 0, 420)`.)*

| Interactable ID | Kind | World Coord `(X, Y, Z)` | Gaze Prompt (`[E] ...`) | Embodied Action & State-Machine Transition |
| :--- | :---: | :---: | :--- | :--- |
| `leisure_balcony_smoke` | Leisure (0-slot) | `(-0.35, 5.10, 410.85)` | `[E] 反坐二楼阳台木椅 · 抽烟看电车` | `SmoothSitOnSeat(1.4f)` + `PlayLeisureSmokeCigarette(2.6f)` overlooking live E–W tram & sea-alley; `[E]` stands up (`SmoothStandUp`). Zero slot cost! |
| `leisure_balcony_coffee` | Leisure (0-slot) | `(+0.35, 5.15, 410.95)` | `[E] 饮一口阳台温热咖啡` | `PlayLeisureDrinkCoffee(2.2f)`. Zero slot cost. |
| `leisure_balcony_clipping` | Leisure (0-slot) | `(-0.15, 5.15, 411.05)` | `[E] 端详剪下的旧报浴盐广告` | `PlayReadNewspaper(2.0f)`. Zero slot cost. |
| `algiers_railing` | Leisure / Inspect | `(+1.65, 5.15, 411.55)` | `[E] 扶着滚烫铁艺栏杆俯瞰里昂街与海湾` | `SmoothApproachAndHold(1.2f)` + sensory observation. |
| `leisure_raft_swim` | Leisure (0-slot) | `(-69.50, 0.80, 483.50)` | `[E] 登上西湾浮木筏听海浪晒太阳` | Gentle wave-bobbing contemplation at West Bathing Cove; zero slot cost. |
| `belcourt_raft` | Inspect | `(-63.10, 1.25, 476.50)` | `[E] 俯望西湾海滨浴场浮木筏` | Preserved V2 inspection (+1 Tether). |
| `belcourt_cinema` | Inspect | `(+7.50, 1.50, 432.60)` | `[E] 驻足费尔南德尔滑稽影院海报橱窗` | Preserved V2 inspection (+1 Lucidity). |
| `belcourt_fountain` | Leisure / Inspect | `(-14.50, 1.05, 412.20)` | `[E] 掬一捧街角石砌饮水泉凉水` | Preserved V2 inspection (+1 Lucidity). |
| `belcourt_newsstand` | Inspect | `(+18.50, 1.25, 412.20)` | `[E] 翻看报刊亭《阿尔及尔晚报》` | Preserved V2 inspection (+1 Lucidity). |
| `belcourt_grocer` | Inspect | `(+35.00, 1.15, 432.60)` | `[E] 查看街角杂货铺柑橘木箱` | Preserved V2 inspection (+1 Tether). |
| `belcourt_crane` | Inspect | `(+75.50, 1.40, 476.20)` | `[E] 仰望东港货运吊机与蒸汽货轮` | Preserved V2 inspection (+1 Lucidity). |
| `belcourt_kerosene` | Inspect | `(-32.40, 1.35, 400.20)` | `[E] 端详老城拱桥壁挂煤油灯` | Preserved V2 inspection (+1 Tether). |
| `belcourt_busstop` | Inspect | `(-22.00, 1.25, 412.40)` | `[E] 查看电车与马松海滩巴士时刻表` | Preserved V2 inspection (+1 Lucidity). |
| **`event_marie`** | **Story Trigger** | Jetty `(-62.0, 1.45, 474.8)`<br>Cinema `(+7.5, 1.15, 431.4)` | `[E] 走向玛丽 · 西湾浮筏 / 影院街角` | Dynamic position via `AlgiersScheduleDirector`; consumes 1 daily slot → Marie Rank 1–4 / Milestone. |
| **`event_celeste`** | **Story Trigger** | `(+16.80, 1.00, 431.60)` | `[E] 坐进塞莱斯特餐馆露台空位` | `SmoothSitOnSeat(1.4f)` → consumes 1 slot → Céleste Rank 1–3 / AuthenticBond. |
| **`event_robot`** | **Story Trigger** | Café `(+19.8, 1.00, 432.2)`<br>Tram `(-19.5, 1.15, 412.8)` | `[E] 坐到自动人偶女人对面临窗桌` | `SmoothSitOnSeat` (at Café) or standing (at Tram) → consumes 1 slot → RobotWoman Rank 1–3. |
| **`event_salamano`** | **Story Trigger** | Alley `(-28.5, 1.15, 403.2)`<br>Night `(-34.0, 1.15, 397.2)`<br>2F Door `(-9.2, 5.40, 407.6)` | `[E] 叩响萨拉马诺木门 / 老城煤油灯巷交谈` | Dynamic Day 11 Night relocation under kerosene lamp → consumes 1 slot → Salamano Rank 1–3 / `MetMusaInOldTown`. |
| **`event_raymond`** | **Story Trigger** | Bar `(+26.6, 1.15, 431.5)`<br>Tram `(-21.8, 1.15, 412.5)`<br>2F Door `(+6.5, 5.40, 407.6)` | `[E] 走进台球吧 / 叩响二楼雷蒙木门` | Dynamic relocation → consumes 1 slot → Raymond Rank 1–3 / Letter Choice. |
| **`event_boss`** | **Story Trigger** | `(+78.00, 1.05, 451.00)` | `[E] 走进东港货运行坐上办公桌` | `SmoothSitOnSeat(1.4f)` at Shipping Office desk → consumes 1 slot → Boss Rank 1–3 / Paris Offer. |
| **`event_balcony`** | **Day-End Trigger** | `(-0.35, 5.15, 411.35)` | `[E] 翻开二楼阳台日程本（结束今日）` | `SmoothSitOnSeat(1.4f)` + `PlayLeisureSmokeCigarette` → consumes remaining slot → advances calendar day. |
| **`belcourt_bus_depart`** | **Act 2 Exit Trigger** | `(-34.00, 1.35, 414.80)` | `[E] 登上城郊巴士赴马松海滩` | Enabled on **Day 18 Morning** (after completing Day 17) → `ResolveDay18Gate()` (routes early endings `1A / 1B / 2` OR enters `GameStage.BeachClimax`!). |

---

### 3.3 Act 3 — Masson Bungalow & 160m Beach (`Zone_BlindingBeach`, Origin `(0, 0, 900)`)

| Interactable ID | Kind | World Coord `(X, Y, Z)` | Gaze Prompt (`[E] ...`) | Embodied Action & State-Machine Transition |
| :--- | :---: | :---: | :--- | :--- |
| `beach_veranda_wine` | Leisure | `(-2.10, 1.95, 897.50)` | `[E] 在面海露台喝一口冷葡萄酒` | `PlayLeisureDrinkCoffee(2.2f)` (wine glass sip) in cool veranda shade. |
| `beach_veranda_marie` | Leisure / Dialogue | `(-2.80, 2.15, 897.60)` | `[E] 与荫凉下的玛丽闲聊` | Brief sunlit pre-walk conversation on sea-facing veranda. |
| `beach_veranda_raymond` | Leisure / Dialogue | `(+2.60, 2.15, 897.40)` | `[E] 与露台旁的雷蒙交谈` | Brief conversation noting Raymond's sun-dazed mood & revolver weight. |
| `beach_surf_wade` | Leisure | `(+18.00, 0.55, 913.00)` | `[E] 踩进松石绿清凉碎浪` | Brief tactile contrast before walking into the 42°C glare. |
| **`beach_spring`** | **Main Trigger** *(+ auto proximity `< 4.5m`)* | `(+158.00, 1.10, 901.00)` | `[E] 踏入赤红礁石泉眼阴影` | Transitions `BeachFreeWalk` → `BeachConfrontation`: Musa rises, blade flash explodes; arms Hold-Space 5-Shot Sequence (**Shot 1 → `1.65s` dead silence → 4 shots @ `0.65s`**) OR Secret 25s Rapid-Tap QTE (Ending 4) if prerequisites met! |

---

### 3.4 Act 4 — Realistic French *Cour d'Assises* (`Zone_MarionetteCourt`, Origin `(0, 0, 1300)`)

| Interactable ID | Kind | World Coord `(X, Y, Z)` | Gaze Prompt (`[E] ...`) | Embodied Action & State-Machine Transition |
| :--- | :---: | :---: | :--- | :--- |
| `court_observe_hands` | Inspect | `(0.00, 1.15, 1301.80)` | `[E] 低头端详自己空无一物的双手` | Confirms player has zero strings prior to trial. |
| `court_observe_gallery` | Inspect | `(-5.20, 1.25, 1298.80)` | `[E] 回望旁听席上毫无丝线的亲友` | Sensory line contrasting unstrung friends against strung judicial machinery. |
| **`court_dock`** *(alias `court_dock_grip`)* | **Main Trigger** | `(0.00, 1.05, 1302.20)` | `[E] 双手扶上红木被告栏站定` | **`SmoothApproachAndHold(eye=(0,1.64,1301.60), look=(0,1.65,1311.40), 1.2f)` + `PlayGripDockTransition(1.2f)`** → first gavel strike → `MarionetteCourtStage.SetTheaterActive(true)` (vertical silver strings ONLY on judicial officials & 12 jurors; ZERO cross-paddles; ZERO strings on gallery!) → transitions `CourtPreTrialObservation` → `TrialBeat1` → `TrialBeat2` (unstrung witnesses at center Witness Bar) → `TrialBeat3` (verdict) → `GameStage.PrisonCellChaplain`. |

---

### 3.5 Act 5 — Condemned Prison Cell (`Zone_PrisonCell`, Origin `(0, 0, 1650)`)

| Interactable ID | Kind | World Coord `(X, Y, Z)` | Gaze Prompt (`[E] ...`) | Embodied Action & State-Machine Transition |
| :--- | :---: | :---: | :--- | :--- |
| `prison_cot` | Leisure | `(-1.82, 0.72, 1649.65)` | `[E] 躺上铁床仰望高窗星光` | **`SmoothLieOnCot(eye=(-1.82, 0.90, 1650.25), look=(0.0, 3.60, 1652.65), 1.5f)`**; press `[E]` again → `SmoothStandUp(stand=(-0.85, 0.06, 1649.65), 1.2f)`. |
| `prison_czech_paper` | Leisure / Lore | `(+1.15, 0.65, 1651.65)` | `[E] 翻读木凳上的捷克旅客旧报纸残片` | **`PlayReadNewspaper(2.0f)`** + Camus's canonical Czech traveler newspaper story prose. |
| `prison_window` | Leisure / Inspect | `(0.00, 1.85, 1652.35)` | `[E] 立于高窗下仰望地中海星海听汽笛` | `SmoothApproachAndHold(1.2f)` + harbor steamer horn ambience (+1 Lucidity, +1 Tether). |
| **`prison_door_footsteps`** | **Main Trigger** | `(+2.35, 1.35, 1650.40)` | `[E] 走向拱形铁门回应走廊脚步声` | Transitions `PrisonSolitude` → reveals `Prison_Chaplain` at `(+0.55, 0.0, 1651.15)` → `ChaplainConfrontation` → Hold-Space catharsis burst / silence / kneel → `EndingCinematicDirector.PlayEndingCinematic(...)` (`10.5s – 13.5s`) → `JudicialDossier`. |

---

## 4. QA Audit Camera Waypoints & Named Ending Anchor Contract

### 4.1 Coordinate-Resilient Named Ending Anchors (Aligned with `EndingCinematicDirector.cs`)

`OutstanderSceneBuilder.cs` MUST emit these exact child anchor `Transform` names under their respective zone roots so `EndingCinematicDirector.FindAnchorOrFallback(...)` frames every V3 landmark cleanly regardless of town expansion:

| Anchor Transform Name | Parent Zone Root | Local Position `(X, Y, Z)` | Local Euler | Consumed By |
| :--- | :--- | :---: | :---: | :--- |
| `V3_RueDeLyon_Balcony` | `Zone_AlgiersBalcony` | `(0.00, 4.35, -9.20)` | `(0, 0, 0)` | Ending 1A (`EternalSunday_1A`) |
| `V3_EastCargoPier_Steamer` | `Zone_AlgiersBalcony` | `(+66.00, 0.06, +54.00)` | `(0, 180, 0)` | Ending 1B (`GreyParis_1B`) |
| `V3_WestBathingCove_Steps` | `Zone_AlgiersBalcony` | `(-62.00, 0.55, +58.50)` | `(0, 0, 0)` | Ending 2 (`DarkSea_2`) |
| `V3_Apartment_WhiteSteps` | `Zone_AlgiersBalcony` | `(0.00, 0.03, -10.20)` | `(0, 0, 0)` | Ending 3D (`ThreeYearsLight_3D`) |
| `V3_Beach_MassonVeranda` | `Zone_BlindingBeach` | `(0.00, 1.15, -2.40)` | `(0, 0, 0)` | Act 3 Spawn & Ending 4 Part A |
| `V3_Beach_SpringConfrontation` | `Zone_BlindingBeach` | `(+155.50, 0.14, +0.80)` | `(0, 90, 0)` | Ending 4 (`InvincibleSummer_4`) Part A |
| `V3_Court_DefendantDock` | `Zone_MarionetteCourt` | `(0.00, 0.00, +1.40)` | `(0, 0, 0)` | Ending 3C (`MarionetteMask_3C`) |
| `V3_Prison_StarryWindow` | `Zone_PrisonCell` | `(0.00, 1.65, +2.65)` | `(0, 0, 0)` | Ending 3A (`GentleIndifference_3A`) & 3B |
| `V3_Prison_PeepholeDoor` | `Zone_PrisonCell` | `(+2.55, 0.00, +0.40)` | `(0, -90, 0)` | Ending 3B (`IsolatedScapegoat_3B`) |

---

### 4.2 Full V3 QA Audit Camera Waypoint Matrix (`OutstanderAssetAudit.cs`)

All captures render at `1280 × 720` with `MeursaultPlayer` disabled, `farClipPlane = 500f`, `renderPostProcessing = true`, and active zone isolated.

#### A. Five Primary Act Anchors (`AuditCameraAnchor` → `AuditLookAtAnchor`, Local Coords)
| Snapshot Filename | Zone Root | `AuditCameraAnchor` (Local) | `AuditLookAtAnchor` (Local) | FOV | Lighting Preset | Must-Verify Visual Checklist |
| :--- | :--- | :---: | :---: | :---: | :--- | :--- |
| `act1_vigil.png` | `Zone_MarengoVigil` | `(-3.20, 2.05, -4.40)` | `(+1.10, 1.15, +1.20)` | `56°` | Warm Interior + Sun | Flat-beamed skylight ceiling (ZERO vaults), mosaic tile stopped at threshold, sunlit Empty Rush Chair foreground-left, coffin + 4 screws, unobstructed Nurse red bandage, Caretaker beside pier, half-open North pure-indoor corridor door. |
| `act2_algiers.png` | `Zone_AlgiersBalcony` | `(+0.45, 5.85, -8.80)` | `(+4.00, 1.80, +24.00)` | `58°` | Day 17 Sunlit | Real 2F Balcony railing foreground, horizontal E–W Rue de Lyon tram below, Cinéma Fernandel + Café Céleste opposite, Central Palm Sea-Alley framing blue sea, sailboats, East Crane & West Cove in distance. |
| `act3_beach.png` | `Zone_BlindingBeach` | `(-1.60, 2.55, -2.10)` | `(+42.00, 1.40, +5.50)` | `58°` | Blazing 42°C Beach | Masson's shaded striped veranda facing turquoise ocean (+Z), front timber stairs descending to ~160m sweeping crescent golden beach, distant terracotta headland on right. |
| `act4_court.png` | `Zone_MarionetteCourt` | `(0.00, 2.25, -0.45)` | `(0.00, 2.05, +9.80)` | `58°` | Trial Theater Active | Realistic French *Cour d'Assises*: Center 3-seat Judge+Assessors bench, Clerk desk below, Right 2-row 12-juror box, Left Prosecutor podium, Center Witness bar, Defendant dock foreground; **vertical silver strings ONLY on officials/jurors, ZERO cross-paddles, ZERO strings on friends/gallery!** |
| `act5_prison.png` | `Zone_PrisonCell` | `(-0.35, 1.52, -1.95)` | `(+0.15, 1.38, +2.00)` | `58°` | Starry Night Cell | Barrel-vaulted cold blue stone cell, Iron Cot left, Barred Starry Window ahead casting moonlight shaft onto Czech Newspaper Stool, Arched Peephole Door with warm amber glow right. |

#### B. Dedicated V3 Architectural Landmark Audit Matrix (16 Targeted Shots)
| # | Snapshot Filename | Zone Root | Camera Pos (Local) | LookAt Target (Local) | FOV | Schedule / Stage State | Landmark Verification Focus |
| :-: | :--- | :--- | :---: | :---: | :---: | :--- | :--- |
| 1 | `v3_act1_courtyard_veranda.png` | `Zone_MarengoVigil` | `(-20.20, 2.10, -4.80)` | `(-7.20, 1.90, +0.60)` | `56°` | Day 1 Afternoon | Sunlit cypress gravel courtyard, limestone bench, 3-arch colonial veranda, cobalt French doors leading into hall. |
| 2 | `v3_act1_indoor_corridor.png` | `Zone_MarengoVigil` | `(+0.60, 1.70, +3.20)` | `(+0.60, 1.55, +11.40)` | `52°` | Day 1 Afternoon | Half-open solid wood back doorway opening cleanly into pure-interior whitewashed asylum corridor (zero outdoor leak). |
| 3 | `v3_act2_master_aerial.png` | `Zone_AlgiersBalcony` | `(-82.00, 68.00, -76.00)` | `(+10.00, 0.00, +24.00)` | `52°` | Day 17 Midday | Full `220m × 180m` 3-tier parallel port plan: North 3-Basin Waterfront, Middle horizontal E–W Rue de Lyon, South Terraced Hillside & SW Casbah. |
| 4 | `v3_act2_west_bathing_cove.png` | `Zone_AlgiersBalcony` | `(-46.00, 9.50, +36.00)` | `(-66.00, 0.50, +56.00)` | `54°` | Day 17 Midday | Rock-shielded West Bathing Cove, 6 blue/white cabanas, timber jetty, Marie, floating raft & turquoise shallow water. |
| 5 | `v3_act2_east_cargo_port.png` | `Zone_AlgiersBalcony` | `(+42.00, 11.50, +34.00)` | `(+72.00, 3.80, +62.00)` | `54°` | Day 17 Midday | 2× `Algiers_CargoSteamer_Tripo`, `Algiers_HarborCrane_Tripo`, breakwater lighthouse, cargo warehouses, Shipping Office & Boss. |
| 6 | `v3_act2_ruelyon_tram_strip.png` | `Zone_AlgiersBalcony` | `(-26.00, 3.80, -3.50)` | `(+16.00, 2.80, +10.50)` | `56°` | Day 17 Midday | Horizontal E–W `Algiers_BelcourtTram_Tripo` under catenary wire (`Y=3.85m`), `Algiers_ColonialBus_Tripo`, Cinéma Fernandel, Café Céleste, Billiard Bar, Grocer. |
| 7 | `v3_act2_balcony_sea_alley.png` | `Zone_AlgiersBalcony` | `(-0.20, 5.75, -9.00)` | `(-4.00, 1.80, +48.00)` | `52°` | Day 17 Afternoon | View from Meursault's 2F balcony chair straight down Central Palm Sea-Alley (`X=-4`) to sailboats & sea horizon. |
| 8 | `v3_act2_casbah_night.png` | `Zone_AlgiersBalcony` | `(-28.50, 2.15, -16.50)` | `(-34.20, 1.75, -24.50)` | `54°` | **Day 11 Night** | SW Casbah flying arch bridge, overhead laundry, glowing warm kerosene lantern, stooped Salamano (`Char_SalamanoDog` hidden). |
| 9 | `v3_act2_hillside_courthouse.png` | `Zone_AlgiersBalcony` | `(+32.00, 7.20, -48.00)` | `(+72.00, 18.00, -56.00)` | `50°` | Day 17 Afternoon | South hillside stepped residences looking toward NE Classical Courthouse Dome skyline & bay. |
| 10 | `v3_act3_bungalow_cliff_back.png` | `Zone_BlindingBeach` | `(+14.00, 4.20, +10.50)` | `(-1.00, 2.40, -6.50)` | `54°` | 42°C Beach | Proves Masson's Bungalow sits anchored into rear sandstone cliff bluff with veranda & stairs facing directly seaward (`+Z`). |
| 11 | `v3_act3_spring_headland.png` | `Zone_BlindingBeach` | `(+148.50, 1.85, +3.20)` | `(+160.20, 1.15, +0.90)` | `52°` | 42°C Beach | Stepped terracotta spring headland overhang, deep ultramarine shadow, pebble-ringed turquoise spring basin & Musa blade glint. |
| 12 | `v3_act4_strings_only_closeup.png` | `Zone_MarionetteCourt` | `(-2.40, 2.90, +4.20)` | `(+3.20, 3.60, +8.80)` | `56°` | Trial Theater Active | High-angle verification of Judge+Assessors, Clerk, and 12 Jurors: taut vertical silver strings ascending cleanly into dark ceiling shadows with **ZERO wooden cross-paddles**. |
| 13 | `v3_act4_gallery_unstrung.png` | `Zone_MarionetteCourt` | `(+1.80, 2.10, +3.20)` | `(-6.20, 1.45, +2.60)` | `56°` | Trial Theater Active | Explicit audit confirming Marie, Céleste, Nurse, Automaton Woman & public spectators have **ZERO marionette strings**. |
| 14 | `v3_act5_cell_solitude.png` | `Zone_PrisonCell` | `(-1.35, 1.45, -1.65)` | `(+1.15, 0.85, +1.55)` | `56°` | Pre-Chaplain Solitude | Quiet solitude state (`Prison_Chaplain` hidden): Czech newspaper on wooden stool in moonlight + glowing arched peephole door. |
| 15 | `v3_act5_cot_starry_window.png` | `Zone_PrisonCell` | `(-1.82, 0.92, +0.25)` | `(0.00, 2.45, +2.65)` | `58°` | Pre-Chaplain Solitude | First-person `SmoothLieOnCot` vantage gazing up through barred window into Mediterranean starry sky. |
| 16 | `v3_act5_chaplain_entry.png` | `Zone_PrisonCell` | `(-0.80, 1.55, -1.65)` | `(+0.55, 1.35, +1.15)` | `54°` | Chaplain Entered | `Prison_Chaplain` standing cleanly in moonlight shaft for Act 5 climax & replay-safety check. |

#### C. All 8 Bespoke Ending Keyframes (`EndingCinematicDirector.ConfigureEndingKeyFrame`)
Preserved 100% (`ending_1a.png`, `ending_1b.png`, `ending_2.png`, `ending_3a.png`, `ending_3b.png`, `ending_3c.png`, `ending_3d.png`, `ending_4.png`), dynamically anchored to the 9 named `V3_*` anchors in Section 4.1, with `ending_3c.png` explicitly verified for **strings-only / zero cross-paddles** compliance and `RestoreDefaultStaging()` asserted afterward.
