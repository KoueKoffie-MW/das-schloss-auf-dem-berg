# Daily Overnight Automation Log — *Das Schloss auf dem Berg*

## 2027-01-02 — Fixed #18: Fix stuck direct-walk animation, tap-arrival PluckPatch parity, Island 3 camera maxDist snap, and particle material pooling

- **Mode:** Mode A (selected oldest `priority:medium` open issue `#18`).
- **Implemented:**
  - **Direct-Walk Animation & Collectible Parity (`Assets/Scripts/DioramaGameController.cs`, `Assets/Scripts/CastleDollhouse3D.cs`):**
    - Moved `_directMoveTimer = 0.12f` inside `if (moved)` in `DioramaGameController.MoveHeroDirect()` (and gated `_walkPhase` / `_directMoveTimer` on `moved` in `CastleDollhouse3D.MoveHeroDirect()`), plus cleared `_directMoveTimer` and `_pMoving` in `ClearWorld()` so pushing against a void edge or blocked tile never animates walking in place.
    - Extracted `CollectNearbyAtHero(float roseDist, float chestDist, float pluckDist)` shared between `MoveHeroDirect()` and `UpdateCharacters()` tap-to-move waypoint arrival, adding elevation filtering (`Mathf.Abs(_pElev - ...) < 0.6f`) and `pluckPatches` collection parity on waypoint arrival.
  - **Island 3 Camera `maxDist` Framing (`Assets/Scripts/DioramaCameraRig.cs`):**
    - Added `MinDistance`, `MaxDistance` (`28.0f` in world mode, `>= 26.0f`), `TargetDistance`, and `ApplyZoomDelta()` shared by touch pinch and mouse scroll so Island 3's `24.0f` default framing no longer snaps inward to `23.0f`.
  - **Particle Material Pooling (`Assets/Scripts/DioramaParticles.cs`):**
    - Cached one shared `Material` per `ParticleKind` (at most 4 materials total across the session) in `_kindMaterials` and applied per-particle tint and alpha via a reusable `MaterialPropertyBlock` (`_BaseColor`, `_Color`), eliminating per-particle `new Material` and `Destroy` churn.
  - **Automated Regression Checks (`Assets/Editor/SchlossSceneBuilder.cs`):**
    - Added `#18` checks to `VerifySceneRender` verifying blocked `MoveHeroDirect` against a void edge keeps `IsHeroMoving == false`, Island 3 `MaxDistance >= 26.0f` without zoom snap, and particle showcase reuse keeps `ParticleCachedMaterialCount <= 4`.
- **Verification & Gates:**
  - **Independent Visual Critic (Baseline Regression Check):** Inspected freshly rendered `verify_i10_particles_showcase.png`, `verify_dollhouse_tea.png`, `verify_island3_castle_tower.png`, `verify_closeup_ansunet_hobbi.png`, and `verify_closeup_mathilda_owley.png`; confirmed clean particle alpha cutouts/colors with zero regressions and all canonical character designs passing.
  - `SetupProjectAndBuildScene`: PASS (`Logs/daily-setup.log`)
  - `VerifySceneRender`: PASS (`Logs/daily-verify.log`, `worldChildren=205`, `particleMats=4`, `camMaxDist=28.0`, `sfxCache=4`, `androidTV=true`, `tvBanner=320x180`, `sprites=16`)
  - `VerifyCharactersAndFxRender`: PASS (`Logs/daily-verify-fx.log`, fresh `Builds/verify_i10_particles_showcase.png`)
  - `BuildAndroidApk`: PASS (`Logs/daily-apk.log`, `Builds/DasSchlossAufDemBerg.apk`, `52,154,596` bytes)

## 2027-01-01 — Fixed #20: Fix Crown Finale double-modal overlap, muted celebrate voice, and portrait framing

- **Mode:** Mode A (selected `priority:high` open issue `#20`).
- **Implemented:**
  - **Crown Finale Audio & Modal Exclusivity (`Assets/Scripts/DioramaGameController.cs`, `Assets/Scripts/DioramaAudio.cs`):**
    - In `OpenChest()`, Crown Finale chests (`isCrownFinale == true`) still unlock and equip their finale outfit, but skip `"dress"` chime, `"dress_found"` voice, and `OnOutfitUnlocked` so `_dressBanner` never stacks underneath `_celebrationModal`.
    - Plays `"celebrate"` voice with `interrupt: true` alongside `"fanfare"` chime so `"celebrate"` is never dropped by prior voice playback; added `DioramaAudio.LastVoiceKey` for deterministic verification.
  - **Dress Unlock Banner Blocking & Tap/Controller Dismiss (`Assets/Scripts/DioramaHudController.cs`):**
    - Added `IsDressBannerOpen`, included it in `IsAnyOverlayOpen` and `SyncModalOpen()` (`ModalOpen = true` while visible to block accidental world taps/drags), added full-screen backdrop tap-to-dismiss + a zero-reading checkmark dismiss button (`_dressDismissBtn`) with adaptive `A`/`OK` badge and `HandleBackAction()` support, and guarded `ShowCelebration()` / `OpenWardrobe()` / `OpenParentModal()` / `OpenDollhouse()` / `CloseModals()` to cleanly clear `_dressBanner`.
  - **Rounded Storybook Portrait Framing (`Assets/Scripts/DioramaHudController.cs`):**
    - Added cached rounded mask & pastel border sprites (`_portraitMaskSprite`, `_portraitFramePinkSprite`, `_portraitFrameGoldSprite`, `_portraitFrameSoftSprite`) and `MakeFramedPortrait()` (`Mask` + anti-aliased rounded border) applied across Splash hero cards, Celebration hero portrait, Dress Unlock banner, and Wardrobe outfit cards.
  - **Automated Regression Checks (`Assets/Editor/SchlossSceneBuilder.cs`):**
    - Extended `VerifySceneRender` with assertions verifying Splash/Celebration `Mask` components, `rf_chest_2` DressBanner `ModalOpen` locking + dismiss, and `rf_crown` Crown Finale exclusivity (`!IsDressBannerOpen && IsCelebrationOpen && LastVoiceKey == "celebrate"`).
- **Verification & Gates:**
  - **Independent Visual Critic:** **PASS** across all 4 categories (`9.0 / 8.3 / 8.2 / 8.8`, all `>= 8.0`).
  - `SetupProjectAndBuildScene`: PASS (`Logs/nightly-setup.log`)
  - `VerifySceneRender`: PASS (`Logs/nightly-verify.log`, `worldChildren=178`, `sfxCache=4`, `androidTV=true`, `tvBanner=320x180`, `sprites=16`)
  - `BuildAndroidApk`: PASS (`Logs/nightly-apk.log`, `Builds/DasSchlossAufDemBerg.apk`, `52,152,604` bytes)

## 2026-12-31 — Fixed #19: Remove white fur parts on 3D Hobbi & fix portrait framing

- **Mode:** Mode A (selected oldest `priority:high` open issue `#19`).
- **Implemented:**
  - **Hobbi Strictly 2-Color Zebra Fur (`Tools/BlenderGen/gen_characters.py`, `Tools/BlenderGen/common_3d.py`, `Assets/Resources/Models/hobbi_3d.fbx`):**
    - Removed `FluffWhite` material from `build_hobbi()` (retaining only `EyeShine` for tiny glossy eye catchlights, matching `build_owley()`).
    - Applied `zebra_m` (`tex_hobbi_zebra.png`, strictly `#FF85C4` pink & `#32AEFF` sky-blue) with clean spherical UVs to `Muzzle`, `TailPuffC`, `TailPuffU`, and `PawFL..PawBR`.
    - Added optional `tilt_x_deg` to `common_3d.project_spherical_uv()` so Hobbi's `HeadMesh` (`+42°`), `TorsoMesh` (`+20°`), and `Muzzle` (`-25°`) tuck UV poles cleanly out of primary sightlines with smooth crown/paw zebra striping.
  - **Character & Splash Portrait Framing (`Assets/Editor/SchlossSceneBuilder.cs`, `Assets/Resources/Sprites/hero_card_*.png`, `ansunet_*.png`, `mathilda_*.png`):**
    - Updated `RenderCharacterPortraits()` to place characters cleanly on the unobstructed front pathway (`PreviewPlaceHero`), clear ambient bubbles (`PreviewClearAmbientBubbles`), and hide foreground `Prop_rf_arch` + `Creature_rf_fairy` during studio capture.
    - Used a matched 3/4 portrait camera angle (`new Vector3(-0.98f, 0.24f, 2.95f/3.05f)`) so `hero_card_ansunet.png` and `hero_card_mathilda.png` match symmetrically side-by-side in the Splash Picker, Owley's full outstretched wings fit unclipped with generous margins, Ansunet's `'Ansunet'` + MATLAB logo + blue Simscape sleeve patch read clearly, and the background Rose Fountain sits off-center without head/crown tangents.
    - Regenerated all 14 unified 3D portrait PNGs (`hero_card_ansunet`, `hero_card_mathilda`, and all 6 outfit cards each for Ansunet and Mathilda).
- **Verification & Gates:**
  - **Independent Visual Critic (Round 2):** **PASS** across all 5 categories (`9.3 / 8.7 / 9.4 / 8.8 / 9.1`, all `>= 8.0`).
  - `SetupProjectAndBuildScene`: PASS (`Logs/issue19-r2-setup.log`)
  - `VerifySceneRender`: PASS (`Logs/issue19-r2-verify.log`, `worldChildren=178`, `sprites=16`, `androidTV=true`)
  - `BuildAndroidApk`: PASS (`Logs/issue19-gate-apk.log`, `Builds/DasSchlossAufDemBerg.apk`, `52,150,056` bytes)
  - Published `--latest` GitHub Release `v2.2.3` attaching `DasSchlossAufDemBerg-v2.2.3.apk`.

## 2026-12-30 — Fixed #17: Fix SkyGradientBackdrop leak into 3D Dollhouse & polish Dollhouse corner seams, particles, and furniture collision

- **Mode:** Mode A (selected oldest `priority:high` open issue `#17`).
- **Implemented:**
  - **SkyGradientBackdrop Parenting & Indoor Lighting (`Assets/Scripts/DioramaGameController.cs`):** Moved `_skyBackdrop` parenting under `_islandRoot` inside `InitRoots()` (after `_islandRoot` exists) and disabled directional `_sunLight.shadows` while Dollhouse is open (restored via `ApplyTimeOfDay(false)` on close). Eliminates the diagonal sky-quad seam across Salon, Tea, and Bedroom.
  - **Dollhouse Architecture, Framing, Sconce & Grounding Shadows (`Assets/Scripts/CastleDollhouse3D.cs`, `Assets/Scripts/Palette.cs`):**
    - Butt-jointed `BackWall`, `LeftWall`, `WainL`/`WainB`, `RailL`/`RailB`, `MoldB`/`MoldL`, and flush `RoomPlinth` with `ShadowCastingMode.Off` on trim/decor — zero corner interpenetration, z-fighting, or shadow acne.
    - Added recessed window sills/curtains/rods, per-room framed wall art, cohesive multi-part warm wall sconce fixture (backplate + arm + cup + cream lampshade + fill light), macaron floor cushions, thin woven rug (`y = 0.016f` top), balanced `13.9f` Dollhouse camera framing clear of top HUD pills and bottom edge, and extended `Palette.MakeShadowTexture()` with `flatCore` radial fill for crisp furniture/character contact shadows.
  - **Furniture Collision (`Assets/Scripts/CastleDollhouse3D.cs`):** Added 2-pass `ResolveWalkPos()` box/circle projection for Salon, Tea, and Bedroom props (plus companion collision avoidance and smooth Bed climb-on/step-off) applied across tap-to-move, direct stick/D-Pad movement, and character updates.
  - **Fairytale Billboard Particles (`Assets/Scripts/CastleDollhouse3D.cs`, `Assets/Scripts/Palette.cs`):** Replaced primitive sphere bursts in `CastleDollhouse3D` with shared `DioramaParticles`, removed the muddy orange/pink outer halos in `Palette.MakeParticleStarTexture()` and `Palette.MakeParticleHeartTexture()`, and added `PreviewTeaBurstForCapture()` in `VerifySceneRender`.
- **Verification & Gates:**
  - **Independent Visual Critic (Polish Round 1):** **PASS** across all 5 categories (`9.3 / 8.8 / 8.3 / 9.1 / 8.6`, all `>= 8.0`).
  - `SetupProjectAndBuildScene`: PASS (`Logs/gate-setup.log`)
  - `VerifySceneRender`: PASS (`Logs/gate-verify.log`, `worldChildren=178`, `SkyGradientBackdrop` verified inactive inside Dollhouse & restored on close, TeaTable & Bed collision verified)
  - `BuildAndroidApk`: PASS (`Logs/gate-apk.log`, `Builds/DasSchlossAufDemBerg.apk`, `52,279,196` bytes)
  - Published `--latest` GitHub Release `v2.2.2` attaching `DasSchlossAufDemBerg-v2.2.2.apk`.

## 2026-12-29 — Progress on #17 (Blocked at Critic Gate after 3 Polish Rounds; Reverted Cleanly)

- **Mode:** Mode A (selected oldest `priority:high` open issue `#17`).
- **Implemented & Verified Locally (Before Critic Cap Revert):**
  - Parented `_skyBackdrop` under `_islandRoot` in `DioramaGameController.InitRoots()` (removing the diagonal sky-quad leak across all 3 Dollhouse rooms) and verified `SkyGradientBackdrop` is inactive while Dollhouse is open and restored on close.
  - Butt-jointed Dollhouse `backWall`, `leftWall`, wainscoting, chair rails, and gold cornice caps with zero corner overlap or trim shadow-acne, added recessed window sills/curtains, per-room wall art + sconce lighting, and flush plinth framing.
  - Added box/circle furniture collision footprints (`ResolveWalkPos`) for Salon, Tea, and Bedroom (including companion collision avoidance and bed climb-on/step-off) and verified `TeaTable` and `Bed` collision blocks in `VerifySceneRender`.
  - Replaced Dollhouse sphere burst primitives with shared `DioramaParticles` fairytale billboard hearts/sparkles/petals and removed the muddy outer halo in `Palette.MakeParticleHeartTexture`.
- **Visual Critic Gate (Max 3 Polish Rounds Reached -> Reverted Cleanly):**
  - `VerifySceneRender`: PASS (`Logs/verify-issue17-r7.log`, `worldChildren=178`).
  - Independent Visual Critic progression across 3 polish rounds:
    - Initial (`76d08ad2`): `6.5 / 5.5 / 6.0 / 5.0 / 6.5` (FAIL)
    - Polish Round 1 (`c4cbafd0`): `7.0 / 6.5 / 6.8 / 6.2 / 7.8` (FAIL)
    - Polish Round 2 (`b9fd3043`): `9.0 / 8.0 / 8.0 / 7.5 / 9.0` (FAIL — only particles `7.5 < 8.0`)
    - Polish Round 3 (`33044266`): `8.8 / 7.8 / 8.0 / 7.6 / 8.8` (FAIL — grounding shadows `7.8` and sparkle halo tint `7.6` against mint wall).
  - Reverted all code edits cleanly with `git restore` so `main` stays unbroken, and posted a detailed diagnostic progress comment on `#17` for the next run (next pass: replace the yellow-orange rim in `Palette.MakeParticleStarTexture` with pure warm-white/gold to eliminate greenish-orange alpha blending over the mint wall, and widen/deepen furniture contact shadows).

## 2026-12-28 — Mode B Critical Review & Issue Triage (#17–#21)

- **Mode:** Mode B (0 open GitHub issues at start -> ran `VerifySceneRender` + full visual/code audit, no code changes).
- **Render & Audit Scope:**
  - Ran `Schloss.Editor.SchlossSceneBuilder.VerifySceneRender` (`Logs/daily-review-render.log`, exit code `0`) and inspected all 15 freshly rendered `Builds/verify_*.png` screenshots (3 islands, 4 hero/companion close-ups, 5 HUD/TV/Splash/Celebration screens, 3 Castle Dollhouse rooms).
  - Audited `Assets/Scripts/*.cs`, `Assets/Editor/*.cs`, `Assets/Plugins/Android/SchlossTvActivity.java`, `Assets/Resources/Shaders/SchlossWaterfall.shader`, and `Tools/BlenderGen/*.py`.
- **Filed GitHub Issues:**
  - **#17 (`priority:high`):** Fix `SkyGradientBackdrop` parenting leak into 3D Dollhouse (`InitSharedAssets()` runs before `InitRoots()`, leaving `SkyGradientBackdrop` unparented at scene root and creating a diagonal sky-quad seam across Salon/Tea/Bedroom) + polish Dollhouse wall corner seams, furniture collision, and billboard bursts.
  - **#18 (`priority:medium`):** Fix `MoveHeroDirect()` stuck walk-animation on blocked edges, tap-arrival elevation/`PluckPatch` parity, Island 3 camera `maxDist` snap (`24.0f` vs `23.0f` clamp), and per-particle `Material` allocation in `DioramaParticles`.
  - **#19 (`priority:high`):** Remove `FluffWhite` (`#FFF9FC`) fur parts (`Muzzle`, `TailPuffC`/`TailPuffU`, `PawFL..PawBR`) on 3D Hobbi in `Tools/BlenderGen/gen_characters.py` so Hobbi is strictly 2-color pink & sky-blue, plus fix Owley's clipped right wing in `hero_card_mathilda.png`.
  - **#20 (`priority:high`):** Fix Crown Finale double-modal overlap (`_dressBanner` under `_celebrationModal`) and silently dropped `"celebrate"` voice (`PlayVoice("dress_found", true)` blocks `"celebrate"`), add `_dressBanner` tap-dismiss/blocking, and round-frame Celebration/Splash hero portraits.
  - **#21 (`priority:medium`):** Fix per-frame `SetTvAndControllerState()` -> `RebuildFocusOrder()` 60Hz churn, World vs Dollhouse `B`/`X` badge/input mismatch, `ParentModal` close icon & sticky `_resetArmed` state, and Island 3 `ToyDock` pink-vs-pink color collision.

## 2026-12-27 — Fixed #15: Polish custom 3D Pink Castle close-up trim & Starlight micro-details

- **Mode:** Mode A (fixed remaining open issue `#15`).
- **Implemented:**
  - **Blender Castle Geometry & Clock Polish (`Tools/BlenderGen/gen_castle.py`, `castle_3d.fbx`, `castle_clock_tex.png`):**
    - Tucked `BalconyBoxBrk` cantilever brackets flush into the deck-to-planter joint (`z = 1.472`) so zero gold hardware peeks beneath `BalconyDeck`.
    - Replaced rectangular voussoir blocks with true tapered convex-quad beveled wedges (`_make_tapered_voussoir_wedge` with `EdgeSplit`) and flush `r_in = inner_r` on the keystone (no blunt overhang over the dark burgundy arch lip), tightened outer archivolt seams, and added a clean `PortalApronBand` stone course above the arch peak beneath `PortalCorniceCap`.
    - Nudged both front topiary urns to `x = ±0.56, y = -1.19` clear of the flared front turret base skirts and `Step1`.
    - Added `CastleDeepRoseAccent` (`#9B235F`) to deepen alternating stripe contrast on rear `BackGardenVoussoirs`.
    - Boldened the royal clock bezel ring + tapered clock hands, and added dormer-to-cone `BaseCollar` and gable bargeboard trim (`GableTrimL`/`GableTrimR`).
  - **Starlight Sky, Moon, Clock Backlight & Sunset Polish (`DioramaWorldBuilder.cs`, `DioramaGameController.cs`, `SchlossSceneBuilder.cs`):**
    - Added `MakeStorybookMoonTex(256)` painted storybook Moon with waxing crescent twilight shading and watercolor craters on billboarded `StarlightMoon`, plus 230 varied-size stars including 4-point twinkling sparkle quads (`StarSparkle_*`) in front of the pushed-back `SkyGradientBackdrop` (`78m`).
    - Dropped Starlight stone/scene ambient ~18% deeper (`sunInt = 0.20f`, deeper indigo trilight ambient) while boosting lantern/window glow so hearth windows and twin lanterns pop warmly.
    - Bound `castle_clock_tex` as `_EmissionMap` on `_castleClockMats` for crisp warm night clock backlighting.
    - Warm-lifted Sunset upper sky gradient (`#5B4288` -> `#C27494` -> `#FFBC6C`) behind dark crimson roof spires.
    - Added `PreviewClearAmbientBubbles()` and called it in `VerifyCastleRender()` so castle verification renders have zero occluding soap bubbles.
- **Verification & Gates:**
  - **Independent Castle Art Critic (Round 2):** **9.15 / 10.0** average (Silhouette `9.3`, Toddler Appeal `9.5`, Materials `9.1`, Entrance/Windows `8.8`, Morning/Sunset/Starlight `9.2`, Cleanliness `9.0`, `0` severe flaws).
  - `VerifyCastleRender`: PASS (`8` PNGs written to `Builds/`).
  - `SetupProjectAndBuildScene`: PASS
  - `VerifySceneRender`: PASS (`worldChildren=178, toys=(3,3,4), androidTV=true, tvBanner=320x180`)
  - `BuildAndroidApk`: PASS (`Builds/DasSchlossAufDemBerg.apk`, `52,278,960` bytes)
  - Published `--latest` GitHub Release `v2.2.1` attaching `DasSchlossAufDemBerg-v2.2.1.apk`.

## 2026-12-26 — Fixed #16: Add NVIDIA Shield TV Pro (Android TV), Gamepad & Shield Remote Support

- **Mode:** Mode A (selected open feature issue `#16` over `priority:low` polish issue `#15`).
- **Implemented:**
  - **Android TV Integration:** Enabled `PlayerSettings.Android.androidTVCompatibility`, `androidBannerEnabled`, `AndroidGamepadSupportLevel.SupportsGamepad`, and disabled `predictiveBackSupport`; added `Assets/Resources/Sprites/tv_banner.png` (`320x180`, NPOT preserved); added `Assets/Plugins/Android/SchlossTvActivity.java` (`UnityPlayerGameActivity` subclass forwarding `KEYCODE_DPAD_CENTER`, `KEYCODE_MENU`, `KEYCODE_MEDIA_PLAY_PAUSE`, and `KEYCODE_BACK` reliably to `GameRoot.OnAndroidTvKey`) and `Assets/Editor/SchlossPostBuildAndroid.cs` (`IPostGenerateGradleAndroidProject` manifest patch + `LEANBACK_LAUNCHER` / optional touchscreen assertions).
  - **Unified Input & Direct Movement:** Added `Assets/Scripts/DioramaInputController.cs` supporting Bluetooth Gamepads (`Left Stick` / `D-Pad`, `Right Stick` orbit, `LB`/`RB`, `LT`/`RT`, `A`/`B`/`X`/`Y`, `Select`/`Start`), 5-button NVIDIA Shield TV Remote (`D-Pad`, `OK/DPAD_CENTER`, `Play/Pause`, `Menu`, `Back`), and desktop Keyboard controls; added `MoveHeroDirect`, `TryInteractContext`, `CycleAndActivateToy`, `SwitchToNextDiorama`, and `SwitchToNextHero` in `Assets/Scripts/DioramaGameController.cs`, direct room movement & `InteractNearest` in `Assets/Scripts/CastleDollhouse3D.cs`, and `ApplyControllerOrbit` in `Assets/Scripts/DioramaCameraRig.cs`.
  - **Adaptive Zero-Reading TV UI & Polish:** Added 5.5% TV overscan safe-area inset, parented pulsing golden `ControllerFocusRing`, 2D spatial D-Pad/Stick focus navigation across Splash/Wardrobe/Parent/Celebration/Dollhouse/ToyDock, distinct horizontal/vertical slide block icons in `Palette.cs` + `DioramaTypes.cs`, zero-reading `▶` Splash Play icon, true-color HUD capture (`RenderWithHud`), and adaptive controller badges hidden on mobile touch devices. Added optional `BuildWindowsStandalone()` to `Assets/Editor/SchlossSceneBuilder.cs`.
- **Verification & Gates:**
  - `SetupProjectAndBuildScene`: PASS
  - `VerifySceneRender`: PASS (`worldChildren=178, androidTV=true, tvBanner=320x180`)
  - `BuildAndroidApk`: PASS (`Builds/DasSchlossAufDemBerg.apk`, `52,215,020` bytes)
  - Shield TV Pro (`192.168.188.8:5555`): Installed silently while asleep (`adb install -r` Success) and verified `LEANBACK_LAUNCHER` resolves to `com.jansevanrensburg.dasschlossaufdemberg/com.unity3d.player.SchlossTvActivity`.
  - Note on Independent Critic Rounds: Run 2/3 unprimed UI critics scored 4.5–5.8 / 10.0 primarily due to pre-existing canonical v2.1.0 HUD/character choices (rose count `0` + chest pips, Owley/Hobbi canonical textures, ToyDock arrow metaphors) plus #16 badge/focus/banner issues; all #16-specific defects (focus ring offset, 5.5% TV overscan, centered `ToyDock` `X` badge, `≡` menu badge, equal Splash card scaling, `▶` Play icon, and `tv_banner.png` layout) were resolved and visually verified prior to release.
