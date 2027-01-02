# Anima League

A custom league mod for [LocalExile](https://github.com/LocalExile/LocalExile) (`0.10.0-beta`) targeting **Path of Exile 3.29.3c** (**LECE required**).

> A league based on using old crafting techniques, magic finding, and lost modifiers to craft the perfect items.

- **Author:** VitusVarian
- **Mod ID:** `animaleague`
- **League:** `Anima` (single Standard-style league card, migrates to `Standard`)
- **Coexisting Mods:** `crucible` (listed in `Leagues/Anima/league.json`), `necropolis` (`leagues: "all"`)
- **Base Game Constraint:** PoE `3.29.3c` only (no 3.30 content)

---

## Core Features

### Campaign Skip
New characters spawn at **Level 65** in **Karui Shores** (`2_11_endgame_town`) with:
- `-60%` Kitava resistance penalty applied (`a5q6`, `a10q3`, `EndGameAvailable`)
- **88 passive skill points**, **20 refund points**, and **8 ascendancy points** (Uber Lab completed; use `/anima ascend` in your hideout for your first Ascendancy choice — **Luminary** is blocked)
- All campaign waypoints + Karui Shores, all **Pantheons & soul upgrades**, and all **Crafting Bench recipes** unlocked
- Max-rolled equipped starter gear: **Goldrim**, **Tabula Rasa** (6W linked), **Seven-League Step**, **2× Le Heup of All**
- Starter inventory: **4× Tier 1 maps** (`MapKeyTier1`, 3.29 map set), plus **10×** Orb of Alchemy, Orb of Chance, Orb of Transmutation, Scroll of Wisdom, and Portal Scroll

### Einhar Bestiary Orb Rework
The **Menagerie** and **Blood Altar** are disabled in Anima League via LocalExile's native `GameEvents.MenagerieDisabled` and `GameEvents.BestiaryCapture` hooks ([LocalExile#2840](https://github.com/LocalExile/LocalExile/pull/2840)):
- `/menagerie`, the World-panel Menagerie pin (`C→S 0x017b`), Einhar's `OpenMenageriePortal` dialogue option, and party travel (`0x0092`) are all blocked natively by `GameEvents.MenagerieDisabled`.
- Einhar missions still spawn in maps and complete both `bestiary1` and `bestiary2` in-map without visiting the Menagerie or crafting at the Blood Altar.
- `GameEvents.BestiaryCapture` sets `SuppressMenagerie = true` so captured beasts never enter the Menagerie store or trigger Menagerie-full notices.
- Capturing any of **10 curated normal map red beasts** drops a directly right-click usable **Beast Crafting Orb** at the capture location (respecting `Copies` for duplicated captures), featuring original dark-fantasy sculpted reliquary artwork (`78×78` RGBA8 `.dds` + `.dds.header`, zero live game assets).
- All 10 Beast Orbs have native slots in the **Fragment stash tab's Allflame sub-tab** (`FragmentStashTabLayout`, `Tab=4, Subtab=1, FirstSlotIndex=11..20`).
- Wildwood **The Black Mórrigan** (`GullGoliath_`) keeps dropping *That Which Was Taken*; map Bestiary **Black Mórrigan** (`GullGoliathBestiary_`) drops the **3-Way Split Orb**.

| Short Key | Beast Orb | Red Beast (`MonsterVarieties.Id`) | Effect |
|---|---|---|---|
| `quality` | **Beast Orb of Ruined Tempering** | *Craicic Vassal* (`ParasiticSquidBestiary`) | Corrupt an armour or weapon to 30% quality |
| `synth` | **Beast Orb of Shifting Synthesis** | *Vivid Watcher* (`HarvestSquidT3MemoryLine_`) | Reroll a Synthesis implicit on a Synthesised unique |
| `cat` | **Beast Orb of the Cat** | *Farric Tiger Alpha* (`TigerBestiary`) | Add Level 30 Aspect of the Cat (Suffix) |
| `crab` | **Beast Orb of the Crab** | *Craicic Savage Crab* (`CrabParasiteLargeBestiary_`) | Add Level 30 Aspect of the Crab (Suffix) |
| `spider` | **Beast Orb of the Spider** | *Fenumal Hybrid Arachnid* (`SpiderPlatedBestiary`) | Add Level 30 Aspect of the Spider (Suffix) |
| `avian` | **Beast Orb of the Avian** | *Saqawine Rhex* (`MarakethBirdBestiary`) | Add Level 30 Aspect of the Avian (Suffix) |
| `imprint` | **Beast Orb of Memory** | *Craicic Maw* (`FrogBestiary`) | Create a bound `CurrencyImprint` of a Magic item |
| `split` | **Beast Orb of Threefold Division** | Map Bestiary *Black Mórrigan* (`GullGoliathBestiary_`) | Split a non-unique, non-split item 3 ways (all 3 tagged `Split`) |
| `meta` | **Beast Orb of Forbidden Craft** | *Wild Bristle Matron* (`HarvestBeastT3MemoryLine_`) | Add a random eligible crafted Meta-modifier (Magic/Rare) |
| `hinekora` | **Beast Orb of Frost Sight** | *Farric Frost Hellion Alpha* (`HellionBestiary2`) | Apply Hinekora's Lock foresight to a Magic item |

### Crafting & Economy
- **Classic 3.13 Harvest + Lifeforce:** Augment / Remove / Remove-non-Add / Reforge Keep Prefixes & Suffixes / More Likely / Fracture (1/3 & 1/5) / Synthesise / Lucky Prefix & Suffix Divine values inside the native Horticrafting Station (works on influenced items, uses Lifeforce + Sacred Lifeforce + Crystallised Rancour).
- **Metamods & Jun-less Veiled Orbs:** All Crafting Bench recipes unlocked from start. Veiled Chaos Orb & Veiled Exalted Orb drop from **Rogue Exiles (`Anarchy`)** and apply right-click without Jun.
- **Kalguur Recombinator Bench (`HideoutSlot.Small`):** Uses **Sentinel 3.18** favorable rules, **right-most output base**, accepts legacy/lost/influenced/fractured/synthesised + double-exclusive & multimod blocking, enforces **0 or 1 Crucible tree** (always kept; 2 trees refused), and charges **Gold only** scaled by item level and mod count.
- **Volatile Vaal Orb:** Uniques only, `50%` destroy, widened to **`78%–140%`**, drops from **Beyond**.
- **Reflecting Mist:** Widened to **`1.5×–2.4×`**, remains in `GlobalRare` pool + **Ritual**.
- **Hinekora's Lock:** Remains in `GlobalRare` pool + **Ritual**, foreseeing **Locus of Corruption**, **Reflecting Mist**, and **Volatile Vaal Orb**.
- **Gold Auto-Loot:** Doubled from `15` → **`30` cells**.
- **Cadiro Tattoo Vendor:** Spawned in both **Karui Shores** and **Hideout** by default, selling current + legacy Honoured Tattoos for Gold (excludes `DNT` and class-specific tattoos). Tiered at `100k` / `400k` / `1M` / `2M` gold, and **`10,000,000` gold** for 7-adjacent-skill (**Makanga**) tattoos.

### Magic Finding & Drop Routing
- **Legacy IIQ gear & Item Quantity Support gem:** Exclusive drop pool on **Eater of Worlds** & **Searing Exarch**.
- **Currency IIR Scaling:** Logarithmic diminishing-returns curve (`picks = 1 + 0.834 * ln(1 + IIR / 100)` → **`1000% IIR ≈ 3.0×` Divine Orb chance**).
- **Dedicated `Anima` Bases:** Legacy/lost-modifier drops (including legacy Incursion mods) use LECE-appended `"Anima <Base>"` `BaseItemTypes` (with `ArmourTypes` and `Flasks` companion rows) so loot filters match them **unidentified**.
- **Legacy Uniques & Relocations:**
  - **The Adorned:** Replaced with **`50%–150%`** range (same recipe)
  - **Legacy 3.10 Shaper's Touch:** `5%` drop from **Uber Elder**
  - **That Which Was Taken:** Viridian Wildwood **The Black Mórrigan** (`GullGoliath_`)
  - **Aura Effect Medium Cluster Jewels** (current 3.29 notables only): **Delirium**
  - **Legacy Aura Effect (amulets only):** **Blight**
  - **Delve Fossils & Resonators + Legacy Delve mods:** **Einhar / Bestiary**
  - **Catalysts:** **Incursion & Breach**
  - **Settlers Runes + Legacy Incursion mods:** **Incursion**
  - **Heist alt-bases & Replicas + Veiled Chaos/Exalt:** **Rogue Exiles (`Anarchy`)**
  - **Legacy Phys-taken-as:** **Abyss**
  - **Legacy Flask mods:** **Breach**
  - **Legacy Explode Chest & Tailwind/Elusive:** **Sirus & Conquerors**
  - **Legacy Shaper/Elder mods:** **Shaper / Elder / Uber Elder / Legion**
  - **Legacy Elevated/Influenced mods:** **Maven**

### Removed Core Modules (10)
`Betrayal`, `Deepwater`, `Delve`, `Expedition` (no Expedition currencies or Rog), `Heist`, `HeistCache`, `Mercenary`, `Sanctum`, `Settlers` (Recombinator re-hosted by Anima), `Ultimatum`.

---

## Commands

All mod commands are grouped under `/anima`:

| Command | Description |
|---|---|
| `/anima` | Show Anima League version and list all commands. |
| `/anima ascend` | Open the Ascendancy class selector in your hideout (first choice only). |
| `/anima tattoos [search]` | Browse Cadiro's eligible Tattoo stock & gold prices. |
| `/anima buy_tattoo <name>` | Purchase a Tattoo from Cadiro for gold. |
| `/anima harvest` | List Anima 3.13 Horticrafting Station crafts and scaled Lifeforce costs. |
| `/anima harvest_craft <key>` | Run a 3.13 Harvest craft directly on the item in your Horticrafting slot. |
| `/anima beast_orbs [count]` | Grant all 10 Beast Orbs to your inventory (testing, `1–10`). |
| `/anima beast_orb <key\|all> [count]` | Grant a specific Beast Orb by key/name substring (testing, `1–10`). |

*(PoE's `/menagerie` command is blocked natively by `GameEvents.MenagerieDisabled`.)*

---

## Tracked Upstream Issues

- [LocalExile#2847](https://github.com/LocalExile/LocalExile/issues/2847) — **Open**: client crash (`0xC0000005`, `rva=0x19E9172`) when wild beast-mod daemons summon.

### Resolved & Adopted
- [LocalExile#2839](https://github.com/LocalExile/LocalExile/issues/2839) / [#2840](https://github.com/LocalExile/LocalExile/pull/2840) — `GameEvents.BestiaryCapture` & `GameEvents.MenagerieDisabled` (all interim prunes, flag helpers, and duplicate packet blocks removed).
- [LocalExile-ClientExtender#156](https://github.com/LocalExile/LocalExile-ClientExtender/pull/156) — `ArmourTypes` / `Flasks` / `WeaponTypes` / `ShieldTypes` companion table appends (custom `Anima*` `BaseItemTypes` re-enabled with companion rows).
- [LocalExile-ClientExtender#158](https://github.com/LocalExile/LocalExile-ClientExtender/issues/158) / [#161](https://github.com/LocalExile/LocalExile-ClientExtender/pull/161) — `FragmentStashTabLayout` append support (10 Beast Orbs placed natively on `Tab=4, Subtab=1, FirstSlotIndex=11..20`).
- [LocalExile-ClientExtender#159](https://github.com/LocalExile/LocalExile-ClientExtender/issues/159) / [#160](https://github.com/LocalExile/LocalExile-ClientExtender/pull/160) — Stash affinity raw allocator fix (legacy `IStashAffinityService.RegisterRoute` fallback removed from `Client/AnimaClientMod.cs`).

---

## Building, Validating & Deploying

Build both the server half and LECE client half into `./out/`:

```powershell
# Server half (+ copies mod.json, settings.json, Leagues/, sql/, client-assets/)
dotnet build Server/AnimaLeague.csproj `
  -p:LocalExileRoot=C:\Users\xgciv\LocalExile `
  -p:ModReleaseOutput=./out/ `
  -p:Precompile=false

# Client half (LECE IClientMod)
dotnet build Client/AnimaLeague.Client.csproj `
  -p:LeceSdkDir=C:\Users\xgciv\LocalExile-ClientExtender\src\LocalExile.Client.Sdk `
  -p:ModReleaseOutput=./out/

# Validate the combined package & anima.datpatch.json
nativemods validate ./out

# Deploy both server and client halves + rebuild .merged-cache
nativemods deploy ./out --target C:\Users\xgciv\LocalExile
```

> **Note:** When copying `./out/` into `Mods/Binaries/animaleague/` manually, skip any transitively copied `GameServer.Data.*` / `GameServer.Storage.*` files. Restart **Gateway** (`scripts\dev\live.ps1 -Only Gateway`) whenever `Leagues/`, `sql/updates/world/`, `mod.json`, or `datPatches` change. Always launch the PoE client through `scripts\dev\live.ps1`.
