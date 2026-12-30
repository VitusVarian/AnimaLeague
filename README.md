# Anima League

A custom league mod for [LocalExile](https://github.com/LocalExile/LocalExile) (`0.10.0-beta`) targeting **Path of Exile 3.29.3c** (**LECE required**).

> A league based on using old crafting techniques, magic finding, and lost modifiers to craft the perfect items.

- **Author:** VitusVarian
- **Mod ID:** `animaleague`
- **League:** `Anima` (single Standard-style league card, migrates to `Standard`)
- **Coexisting Mods:** `crucible` (listed in `Leagues/Anima/league.json`), `necropolis` (`leagues: "all"`)
- **Base Game Constraint:** PoE `3.29.3c` only (no 3.30 content)

## Core Features

### Campaign Skip
New characters spawn at **Level 65** in **Karui Shores** (`2_11_endgame_town`) with:
- `-60%` Kitava resistance penalty applied (`a5q6`, `a10q3`, `EndGameAvailable`)
- **88 passive skill points**, **20 refund points**, and **8 ascendancy points** (Uber Lab completed)
- All campaign waypoints + Karui Shores, all **Pantheons & soul upgrades**, and all **Crafting Bench recipes** unlocked
- Max-rolled equipped starter gear: **Goldrim**, **Tabula Rasa** (6W linked), **Seven-League Step**, **2× Le Heup of All**
- Starter inventory: **4× Tier 1 maps** (`MapKeyTier1`, 3.29 map set), plus **10×** Orb of Alchemy, Orb of Chance, Orb of Transmutation, Scroll of Wisdom, and Portal Scroll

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
- **Dedicated `Anima` Bases:** Legacy/lost-modifier drops (including legacy Incursion mods) use LECE-appended `"Anima <Base>"` `BaseItemTypes` so loot filters match them **unidentified**.
- **Legacy Uniques & Relocations:**
  - **The Adorned:** Replaced with **`50%–150%`** range (same recipe)
  - **Legacy 3.10 Shaper's Touch:** `5%` drop from **Uber Elder**
  - **That Which Was Taken:** **The Black Morrigan** (Viridian Wildwood)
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

## Chat Commands

| Command | Description |
|---|---|
| `/anima` | Show active Anima League rules and current tuning values. |
| `/tattoos [filter]` | Browse Cadiro's eligible Tattoo stock & gold prices. |
| `/buy_tattoo <name>` | Purchase a Tattoo from Cadiro for gold. |
| `/anima_harvest` | List Anima 3.13 Horticrafting Station crafts and scaled Lifeforce costs. |
| `/anima_harvest_craft <recipeKey>` | Run a 3.13 Harvest craft directly on the item in your Horticrafting slot. |

## Building & Validating

Build both the server half and LECE client half into `./out/`:

```bash
# Server half (+ copies mod.json, settings.json, Leagues/, sql/, client-assets/)
dotnet build Server/AnimaLeague.csproj \
  -p:LocalExileRoot=/path/to/LocalExile \
  -p:ModReleaseOutput=./out/ \
  -p:Precompile=false

# Client half (minimal LECE IClientMod entry point)
dotnet build Client/AnimaLeague.Client.csproj \
  -p:LeceSdkDir=/path/to/LocalExile-ClientExtender/src/LocalExile.Client.Sdk \
  -p:ModReleaseOutput=./out/

# Validate the built package and anima.datpatch.json
nativemods validate ./out
```

> **Note:** When copying `./out/` into your LocalExile `Mods/Binaries/animaleague/` directory, skip any transitively copied `GameServer.Data.*` / `GameServer.Storage.*` files if present. Installing, enabling, or disabling this mod requires a **Gateway restart** because `Leagues/` and `sql/updates/world/` are applied at server startup.

