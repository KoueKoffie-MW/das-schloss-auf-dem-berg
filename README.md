# Das Schloss auf dem Berg

A cozy, **zero-reading**, **zero-fail** 3D fairytale diorama adventure built for toddlers (Android landscape, spoken audio in German, Afrikaans, and English).

## Quick Download & Install on Android

Get the latest build from the **[Releases page](https://github.com/KoueKoffie-MW/das-schloss-auf-dem-berg/releases/latest)**:

1. Tap **`DasSchlossAufDemBerg-v2.0.0.apk`** on the Latest Release page to download it.
2. Open the downloaded file on your Android phone or tablet. If prompted, tap **Settings** and enable **Allow from this source** for your browser.
3. Tap **Install**, then **Open** — turn the device sideways (**landscape**) and play!

## Screenshots

| Island I — Zero-Reading HUD | Island III — Pink Castle Tower |
| :---: | :---: |
| ![Island I - Rose Fountain Garden](Docs/screenshots/island1-rose-fountain.png) | ![Island III - Pink Castle Tower](Docs/screenshots/island3-castle-tower.png) |

| 3D Castle Dollhouse — Royal Salon | 3D Castle Dollhouse — Tea Party |
| :---: | :---: |
| ![3D Dollhouse Salon](Docs/screenshots/dollhouse-salon.png) | ![3D Dollhouse Tea Party](Docs/screenshots/dollhouse-tea.png) |

| 3D Castle Dollhouse — Canopy Bedroom | Island Complete Celebration |
| :---: | :---: |
| ![3D Dollhouse Bedroom](Docs/screenshots/dollhouse-bedroom.png) | ![Crown Celebration](Docs/screenshots/crown-celebration.png) |

| Choose Your Hero! | Mathilda & Owley |
| :---: | :---: |
| ![Choose Your Hero](Docs/screenshots/splash-hero-picker.png) | ![Mathilda and Owley](Docs/screenshots/mathilda-and-owley.png) |

## What's New in `v2.0.0`

- **100% Zero-Reading Icon HUD:** Crisp procedural vector icons replace all gameplay button text and Roman numerals.
- **Full 3D Cutaway Castle Dollhouse:** Live 3D Salon, Tea Party, and Canopy Bedroom where **Ansunet/Mathilda** and **Hobbi/Owley** walk, twirl at the mirror, bounce on the throne, pour tea, eat cupcakes, toggle the bedside nightlight, and tuck into bed.
- **Strict Captain Toad Controls & Camera Feel:** DPI-normalized tap deadzone, smooth damped orbit inertia, closer framing with hero-follow look bias, auto-walk to nearest reachable tile with glowing mechanism highlight, and brief camera focus on off-screen mechanisms.
- **Richer Storybook Lighting & Unified 3D Portraits:** Deeper grass, cliff, sky, and ACES contrast, plus matching 3D studio portraits for all 6 outfits of **both** Ansunet and Mathilda.
- **Crown Celebration Flow:** Big icon **Next Island →** (or **Castle Door** on Island III) and **Keep Exploring** checkmark card on island completion.
- **Leaner & Leak-Free Build:** Removed ~25 MB of dead legacy 2D sprites and fixed runtime GPU `Material` cleanup.

## How to Play (No Reading Needed)

- **Choose Your Hero:** Pick **Ansunet & Hobbi** (pink-and-blue zebra bunny) or **Mathilda & Owley** (yellow-and-red leopard owl) on the start screen — or switch anytime inside the **Dress** wardrobe!
- **Move:** Tap any ground tile, staircase, sliding block, or lift to walk your hero (and companion!) there. If a tile is blocked, your hero walks as close as possible and pulses the matching mechanism button.
- **Look Around:** Drag anywhere on the screen (or tap `<` and `>`) to spin and tilt the 3D fairytale island.
- **Interactive Mechanisms:** Use the color-coded buttons in the bottom-center dock to move matching sliding blocks (`↔`), petal lifts (`↑` / `↓`), and rainbow bridges. A glowing gold ring highlights the button when your hero is standing on a lift/block or when a hint points to it.
- **Dress Up, Dollhouse & Fun:** Tap the **Dress** icon for the 6-outfit wardrobe, the **Wand** icon to summon a helper fairy, the **Spin** icon to twirl, and the **Door** icon (on Island III) to enter the live 3D Castle Dollhouse.
- **Parent Settings:** Hold the **Gear** icon (top-right) for **2 seconds** to switch spoken language (**Deutsch / Afrikaans / English**), enable **Free-Roam Mode** (unlocks all 6 outfits immediately), or reset progress.

## Features

- **2 Playable 3D Heroes & Companions:** **Ansunet & Hobbi** (zebra bunny) and **Mathilda & Owley** (yellow-and-red leopard owl), each with 6 swappable 3D outfits.
- **3 Handcrafted 3D Islands:** Rose Fountain Garden, Rainbow Elevator Cliffs, and Pink Castle Tower.
- **3 Live 3D Castle Dollhouse Rooms:** Royal Salon, Mint Tea Party, and Lavender Canopy Bedroom.
- **Day / Sunset / Starlight Modes:** Toggle lighting and glowing lanterns anytime.
- **Spoken Fairytale Audio:** German (default), Afrikaans, and English voice lines (46 clips each = 138 total) with synthesized chimes and music.

## Tech Stack

- **Engine:** Unity 6 (`6000.7.1f1`) with Universal Render Pipeline (URP)
- **3D Models:** Custom Blender 5.3 pipeline (`Tools/BlenderGen/`)
- **Target:** Android ARM64 (API 26+, Landscape)
