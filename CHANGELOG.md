# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

> **Versioning note:** versions use the four-part `MAJOR.MINOR.PATCH.BUILD` form that KSP/Unity DLLs expect. The first three parts follow SemVer; the fourth part (`BUILD`) is repurposed here to mark pre-release / beta iterations of an upcoming version.

## v3.4.2 - 2026-12-27

### Added

- Linux shortcut (Ctrl+Alt+Y) - opens JRTI's window without switching to a text console

### Changed

- Camera zoom (Settings, Stream / Capture) - cameras now zoom only as far as their part allows in Hullcam, and parts with a fixed view do not zoom. Turn on Unlock camera zoom to go past the limits as before

### Fixed

- Closing a camera window - no longer leaves the camera streaming on its own


## v3.4.1 - 2026-11-28

### Fixed

- Sunflare (Scatterer) - camera feeds show the sun flare again after loading into flight, and it no longer disappears when the main camera looks away from the sun
- Star brightness (Distant Object Enhancement) - camera feeds dim their stars from their own view, instead of brightening and dimming as the main camera moves


## v3.4.0 - 2026-11-27

### Added

- Save recordings to this device (Settings, Finished recordings) - the web UI downloads each recording when it stops, so recordings land on the computer watching the feeds as well as the KSP one. On by default on every device except the KSP computer

### Fixed

- Firefly re-entry (Visual Mod Integrations) - with Deferred installed, re-entry plasma no longer turns huge and drops the game below 1 FPS when feeds are open on parts with built-in cameras, like SEP's onboards. This is a workaround until Firefly merges my proper fix (https://github.com/M1rageDev/Firefly/pull/58), see Troubleshooting
- Planet from orbit (Scatterer, Deferred) - camera feeds keep the atmosphere over the planet after loading a save in orbit, instead of showing improperly drawn atmosphere
- Hull lighting in orbit (Scatterer) - shiny hulls on camera feeds are no longer lit from where the main camera is looking


## v3.3.0.2 - 2026-11-27

### Fixed

- Fix the timing at which the JRTI cameras copy depth buffer to avoid lighting artifacts.


## v3.3.0.1 - 2026-11-26

### Added

- Web API (`/api/v1`) - This allows you to make your own apps, pages and overlays on the same JRTI feeds as the default proposed interface, with an optional control key for other devices if need be. Pages from other websites can no longer change anything, as a security measure. See the API page of the docs for more information
- Your own pages and styles (`PluginData/Apps/`, `PluginData/Web/`) - you can now make your own pages and styles, kept across updates

### Fixed

- Atmosphere seen from orbit (Scatterer) - feeds no longer cut the atmosphere off along a line that follows where the main view looks, at least from what my testing has shown... Answers issue [#39](https://github.com/RELMYMathieu/JustReadTheInstructions/issues/39)


## v3.3.0 - 2026-11-11

### Added

- Trajectories (Visual Mod Integrations) - the Trajectories prediction line is hidden on camera feeds and recordings and stays in the main view. Tick "Trajectories (Show on Feeds)" to show it on feeds too
- Volumetric Ground FX (Visual Mod Integrations) - launch pad steam, ground dust and water spray from VGFX now show on camera feeds, drawn at each feed's own size and only while a cloud or blast mark is in view. Its GPU cost shows as "ground fx" on the Diagnostics page and the Ctrl+Alt+F6 overlay

### Fixed

- Camera part hiding - scorch/texture/any other marks a mod adds to a camera part during flight, such as Losket scorching and dust, no longer cover that camera's own view


## v3.2.0 - 2026-10-16

### Added

- Pan and track (TurretCam, LaunchCam) - turn the camera head all the way round and tilt it up to straight up, from the web viewer (Pan, arrows or arrow keys) or a camera card, or let it follow the active vessel or your target with auto zoom. Zooming while tracking sets how tight it frames. Joint names from KerbCast, thanks to Jon Pepler
- Hold to zoom (web viewer, + and - keys) - smooth zoom on any camera, also as buttons in Pan
- GPU timing and video memory (Diagnostics page, Ctrl+Alt+F6 overlay, CSV log) - GPU time per camera split by layer (near, terrain, scaled, galaxy), JRTI's share of each frame on the GPU, and the game's video memory use against its budget. Only measured while one of them is open, DirectX 11 only
- VRAM census (Ctrl+Alt+F6 overlay) - lists every render texture in the game by size in KSP.log, to see which mod holds the video memory
- Documentation site (relmymathieu.github.io/JustReadTheInstructions) - guides for install, cameras, layouts and OBS, sound, recording, settings and troubleshooting, with a Linux and Proton page and a settings reference. Opens from the Docs tab in the web UI and the Documentation button in the settings window

### Changed

- Field of view - zooms in to 0.25° on every camera, with a log scale slider in the web viewer and the in-game window for fine control at long range, flagged only when wider than the camera part allows
- Sonic booms - the shocks come closer together, both the gap after the first one and the gap between the last two
- Card snapshots (Cameras page, layout tray) - each snapshot takes one render instead of about three, so opening the Cameras page costs far less GPU time

### Fixed

- Hullcam filters per camera - each feed runs its own filter, so feeds no longer flicker or bleed into each other, and opening a feed no longer resets Hullcam's filter on the main view
- Hullcam filters on Linux - no longer black on modern drivers, using a rebuilt Linux shader bundle of HullcamVDS's own shaders
- Night vision on the main view - switching the game view to a night vision Hullcam no longer brightens every JRTI feed
- Camera housing in its own feed - HullcamVDS's camera parts (LaunchCam visor, TurretCam head...) no longer show at the edges of their own feed at wide fields of view
- Auto gain on camera sound - sonic booms are no longer measured, so they never turn the engine down after them, and a loud engine after a long quiet stretch settles in about two seconds instead of blasting then fading away
- Engine warble on camera sound - fast vessels no longer wobble in pitch, as their positions are now timed to the physics step they come from
- Supersonic Doppler - a vessel slowing through Mach 1 toward a camera now roars in loud and high-pitched with its boom, then drops in pitch as it slows, instead of fading in seconds later. Sounds coming towards a camera are a little louder and those going away a little quieter
- Stock engine sounds on camera sound - built-in sounds KSP keeps compressed (the vent when an engine starts or stops, flameouts...) now play on cameras instead of being skipped
- Engine mode switches on camera sound - switching a multi-mode engine (the Tundra Falcon 9 booster going from nine to three to one engine...) keeps the roar going without a gap, and leaves out the start and stop vents of the switch
- Sounds cut off on far cameras - a sound that stops while its vessel still comes at the camera faster than sound (an engine switching mode or shutting down on a landing booster...) now plays out in full instead of going silent


## v3.1.1 - 2026-10-09

### Changed

- Booms sound more varied - each boom's length and depth now follow the vessel's size and the camera's distance (a long booster far away booms longer and deeper, a small craft close by snaps), plus a slight random pitch so repeated booms from the same craft never sound identical
- Booms come in twos and threes - every boom is heard as a lead shock from the bottom of the vessel, then a gap set by its length and the camera's distance, then the shock from its top, and vessels over 25 m long split that into a close pair (interstage, fins), so a returning booster gives its BOOM... BOOM BOOM. Each one picks its own sound and pitch

### Fixed

- Sound leaves where it was made - each camera hears a sound from where its source was when it made it, so pitch rises and falls by the true Doppler amount (a vessel coming at half the speed of sound sounds twice as high, it was 1.5 times) and a vessel coming faster than sound is silent on the External and Onboard mics until its boom, then heard as it slows, with what it made on the way in played back after the boom
- Far sounds arrive on time - sound can now take up to 18 s to reach a camera (about 6 km), it was cut at 8 s (about 2.7 km), so a distant engine no longer arrives before its own boom
- Stars stay still on a feed - the star skybox on a feed no longer slides around as the game view moves, most visible on a ground camera at night


## v3.1.0 - 2026-10-09

### Added

- Auto-stream every camera (main JRTI window) - streams every camera on loaded vessels to the browser, and each new one as it appears (staging, docking, a vessel coming into range), without pressing Stream. This setting isOff by default.

### Fixed

- Cameras reach their Max FPS while watched - the next frame no longer waits for the previous stream picture to be encoded, so a recorded or streamed camera at high JPEG quality no longer stalls around 30 fps
- Streams no longer lag after switching back to the browser - the viewer, layout and camera cards pause their streams while the tab is hidden and reconnect live when it is shown, and big frames are read with much less copying
- Moving parts no longer flicker on camera feeds - feeds are now drawn once every part has finished moving for the frame, as the game view is, so landing leg struts (example: KRE landing legs) stop jumping between deployed and stowed and animated parts stop shaking
- Part details close to a surface no longer shimmer - feeds now get the same high-precision depth as the game view (32 bits instea of 24) so we get less odd "shimmering" on the edges of parts (unsure how to describe it with words haha)
- No more stray wet-surface patterns on camera feeds with EVE - each feed now draws its own wet surfaces instead of reusing the game view's, which put a strange dotted pattern on the feed that moved with the game camera.
- Sky and planets seen from the camera's own position - planets, atmosphere and stars on a feed were drawn from the active vessel's position, so a ground camera filming a launch showed the sky as seen from the rocket
- Stars fade per camera - each feed now dims the star skybox for its own air, daylight and sun glare, instead of reusing the game view's, so a ground camera keeps a daytime sky while the game view is in space or zoomed far out (this is an experimental fix, for now!)
- No sonic boom on a vessel's own cameras - a camera onboard a vessel no longer hears a boom when the vessel crosses Mach 1, since its shock trails behind and never reaches it (hi physics!)
- Nothing heard from a vessel before its boom - a vessel coming toward a camera faster than sound stays silent there on the External mic type (a faint rumble on Game mix, as should be the case) until its boom arrives, so a landing booster's engines no longer light up before its boom is heard, note that this is something that will be tweaked with more time to make the sound replication more accurate, I am not perfect at this...


## v3.0.0 - 2026-10-04

### Added

- Sound per camera in the camera viewer (Listen, M) - hear the game from where that camera is, with its own distance and left/right placement. `viewer.html?id=<id>&audio=1` starts it on load, so an OBS browser source ("Control audio via OBS") gets that camera's sound. What you hear in the game does not change
- Sound within the in-game recordings - every recording holds its camera's sound (AAC, 48 kHz stereo), in sync with the picture, on Windows as well as Linux and macOS. Pausing cuts both, and a camera with nothing to hear records silence
- Mic per camera (Adjust in the camera viewer) - Game mix, External or Onboard, plus a sound gain, applied in the game for every viewer and recording. External sound arrives late from far away, changes pitch as things fly past, picks up a ground echo and grit with distance, and stops in vacuum except for the camera's own vessel
- Sound on the layout page (Listen, M) - hear the spotlight tile, or pick a tile with its speaker button; the choice is saved with the layout. `layout.html?program&audio=1` plays the layout on air in OBS and crossfades on Take
- Rocket Sound Enhancement support - its enhancements play on cameras with Harmony installed; its ignition, flameout and decoupler sounds are heard too, and a supersonic vessel stays a faint rumble on each camera until its shock arrives with RSE's sonic boom. Cameras on the vessel itself hear a boom each time it crosses Mach 1 in air, either way. Booms are louder and deeper for heavier vessels, as in RSE, and hit hardest on the External mic
- Camera sound on the Diagnostics page - cameras listened, sounds playing, game-thread and mixer time, with a warning when a sound cannot be read
- Mic picker on each camera card - set a camera's mic from the main page without opening its viewer, with what each mic hears written under it
- Big engines carry further - an engine's sound reaches further with its thrust, on every mic, so a pad camera still hears a heavy launch kilometres away
- Auto gain (Adjust in the camera viewer) - keeps a camera near a steady level, lifting quiet sound up to +24 dB and bringing loud sound down so booms stand out, off by default
- Mastering (Adjust in the camera viewer) - compresses a camera like the game does with Rocket Sound Enhancement, denser and louder, off by default
- Cameras remember their sound - each camera keeps its mic, gain, auto gain and mastering across flights, reverts, quickloads and relaunches of the same craft
- Sonic booms on descent - a boom reaches a camera each time a vessel's speed toward it crosses the speed of sound, after the sound's travel time, so a returning booster can boom several times. Each boom is a double crack from the nose and tail shocks
- RSE air treatment per sound - each RSE sound keeps the echo, grit and highpass its config gives it, grit is strongest behind a vessel, and a supersonic vessel's sound comes back gradually after its cone passes
- Re-entry roar per vessel - each vessel's RSE re-entry sound follows its own heating instead of the vessel you fly
- Stock aero effects on camera feeds - re-entry plasma and Mach effects of the vessel you fly now show in camera feeds without Firefly (Stock Aero Effects in the integration settings)

### Changed

- AV1 recordings on Windows - with ffmpeg on the PATH or in `PluginData/ffmpeg/`, the AV1 codec choice records through ffmpeg (graphics card if it encodes AV1, else the CPU). H.264 still uses Windows' own encoder, and falls back to ffmpeg where Media Foundation is missing
- Record groups (Group on a camera card) - pick G1 to G4 or no group from a menu that shows how many cameras each group holds, instead of clicking through them. The group buttons at the bottom of the page say how many cameras they start or stop
- Camera card menu (More) - every entry says what it opens or copies. Open viewer is gone, Watch does the same
- Recordings panel - each recording shows its camera and time first, with the file name below
- Camera viewer - Adjust is split into Picture and Sound and says first that changes reach every viewer and recording, Auto gain is an Off/On choice with its effect written under it, and Cameras moved next to the camera name at the bottom
- Offline cameras - Record stays off until the camera is back, and More has Forget this camera to take it off the page
- Stopping a recording on a camera card says it was saved, with Show to open Recordings, and the card keeps its size as "Saved 1.1 MB"
- Small hint popup when settings are saved

### Fixed

- In-game recording works when playing KSP through Proton on Linux - JRTI records through a Linux build of ffmpeg placed in `PluginData/ffmpeg/`, on the graphics card (VA-API, NVENC or Vulkan) like native Linux, instead of failing with `MFCreateSinkWriterFromURL failed`. See the README
- TUFX no longer blurs camera feeds - its effects run once on the finished image instead of up to four times, and motion blur stays off on JRTI cameras
- The camera viewer's buttons no longer run off the left edge on phones
- The main page's tabs and status line no longer hide buttons off screen on phones
- The camera viewer's Adjust panel now says when a change could not reach the game
- When the game cannot start a recording, the card says so instead of quietly recording in the browser (or doing nothing)
- Pressed viewer buttons (Listen, Adjust) no longer turn blank when hovered or tapped
- Camera names on the main page use the whole top border, so they are no longer cut short on phones
- Menus can be moved through with the arrow keys

### Removed

- Browser recorder - recordings are made in the game only. When the game cannot record, Record stays off and says why instead of recording in the browser, and "Record with", "On signal loss while recording" and the in-game recording toggle are gone. The upload endpoints (`/recordings/<session>/<action>`) and the MP4/WebM fixers went with it


## v2.5.1 - 2026-10-01

### Fixed

- In-game recordings no longer crush dark scenes or oversaturate colors on Windows, which was most visible as the sky darkens during ascent. Videos are now saved in the standard HD color format (BT.709, TV range) and say so in the file, so players, editors and OBS show them as they looked in game
- In-game recordings on Linux and macOS use the same standard HD colors, fixing slightly shifted hues
- In-game recording on Windows no longer fails to start when JRTI cannot use the graphics card for color conversion


## v2.5.0 - 2026-09-29

### Added

- Features from v2.4.1.1, v2.4.1.2 and v2.4.1.3 deemed stable, and now added to stable version
- For a full changelog, see below (version 2.4.1.1 to 2.4.1.3)


## v2.4.1.3 - 2026-09-27

### Added

- Columns option on the layout page (L) - keep cameras side by side (or stacked) instead of letting the page pick, for example two cameras side by side on a smaller screen


## v2.4.1.2 - 2026-09-27

### Added

- Saved layouts - save a layout under a name from the layout page's menu and open it anywhere with `layout.html?layout=Name`. Every screen showing it, OBS included, follows changes made from another device
- Clean feed for OBS (`layout.html?program`) - one browser source that shows the layout currently on air, with no controls. Switch with Take on air or Shift+1 to 9, and cameras glide into place. Stream Deck buttons can switch it through `/program/take/<layout name>`
- Camera list on the layout page (C) - click a camera to add it, or drag it onto a tile. Tiles can be dragged onto each other to swap them
- Undo on the layout page - an Undo button after removing or swapping tiles, and Ctrl+Z for any change
- Recordings panel - lists recordings saved on the KSP computer, with Play and Download from any device on the network
- Record, pause and stop from the camera viewer (Watch), not only from the main page
- The web UI shows the address other devices on your network can open

### Changed

- New web UI look: overall more readable style with a bundled font, words instead of icons, and color only for recording, paused and watched
- The web UI no longer loads anything from the internet, so it works on a LAN without internet access
- The camera viewer shows the camera's name and recording state, and reconnects on its own
- Spotlight sizes the small tiles to match the big one, and they no longer jump to the bottom in fullscreen
- Settings are saved in `PluginData/settings.cfg` so updates no longer reset them. Your current settings move there automatically (CKAN users may need to set them once more)
- Performance overlay moved to Ctrl+Alt+F6 (Ctrl+Alt+F7 also opened the main window)

### Fixed

- The Record button no longer stays disabled in browsers that cannot record on their own
- Camera cards no longer request snapshots while the page is in a background tab
- Card order and record groups are kept after a game restart


## v2.4.1.1 - 2026-09-26

### Added

- Performance overlay (Ctrl+Alt+F7 in flight, or Settings > Diagnostics) - game FPS and frame time, JRTI's own cost per frame, memory and garbage collections, plus per-camera render and stream stats. Can log to CSV (`PluginData/PerfLogs/`), and the latest sample is served as JSON at `/debug/stats`
- Diagnostics page in the web UI (gauge button, or `/debug.html`) - the same numbers live, with the last two minutes charted and values needing attention highlighted
- "Spread camera renders across frames" setting (on by default) - cameras take turns rendering instead of all on the same frame, evening out frame times with several cameras open or streaming
- Camera layout page in the web UI (grid button, or `/layout.html`) - watch several cameras in one window, with Spotlight (one large tile), Fullscreen and Fill (edge to edge split screens). Layouts are saved by camera name and can be shared as a link (`layout.html?cams=10,11,12`), handy as a single OBS browser source
- All cameras of a layout stream over one connection (`/streams?ids=1,2,3`), so large layouts no longer hit the browser's limit of 6 connections per host
- In-game recording, now the default - the Record button records an MP4 inside the game with the graphics card's encoder (Media Foundation on Windows, ffmpeg on Linux and macOS). Steady frame rate, keeps recording when the web page is closed, stays playable if the game crashes and scrubs cleanly in every player
- "Video codec" option in the web UI's recorder settings - H.264 stays the default, AV1 is available on Linux and macOS when ffmpeg has an AV1 encoder (not on Windows yet). See the README's "Recording & Codecs" section
- The browser recorder stays as a fallback when in-game recording can't start, and can still be picked in "Record with" (for example to save to another device). In-game recording can be turned off in the settings window

### Changed

- Every camera now renders at most Max FPS times per second, whether it has an in-game window, a stream, or both, instead of every (other) game frame. Streamed cameras only render when the stream needs a new frame. Camera windows used to render at half the game's frame rate (72 FPS on a 144 FPS game), so this is much lighter at high frame rates. Max FPS is now correctly labeled "camera windows and streams" since it applies to both respectively.
- Much less memory churn while streaming, which should reduce stutter. Each camera reuses its frame buffers instead of allocating a new one per frame (about 2.7 MB per frame at 720p), and per-render camera lookups no longer allocate
- At most two frames per camera are read back and encoded at once, so JPEG encoding can no longer pile up behind a slow CPU, while a slow readback or encode no longer lowers the stream's frame rate
- OpenGL (no async readback) no longer uploads every captured frame back to the GPU
- Stream captures now land on the game frame closest to when they are due instead of the first frame after, so a stream's frame spacing stays even when the game runs at about a multiple of Max FPS
- The main page's live card previews (shown for cameras someone is watching) now share one connection instead of opening one each, so the main page open next to a layout page or several viewers no longer runs into the browser's limit of 6 (or whatever the browser limits it to) connections per host

### Deprecated

- The browser recorder (MediaRecorder in the web page, uploaded in chunks) is now the legacy recorder, shown as "legacy" in the web UI. It will be removed in v3.0.0 along with its upload endpoints and the MP4/WebM fixers, as the in-game recorder is a much better solution and is much easier to maintain and debug.

### Removed

- Render camera windows every other frame setting has been replaced by the Max FPS setting which applies to both camera windows in game and in the streamer Web UI.

### Fixed

- When the web UI's port is taken by another program, JRTI now says so on screen and in the settings window next to the Port field, instead of only writing it to KSP.log.
- Streamed cameras now **properly** pace their frames attempting to hover towards the "Max framerate" option when being watched, which makes the viewing experience a lot smoother.
- Camera feeds recover on their own after closing the map view. Opening the map switches KSP's cameras and visual mods like Scatterer and EVE to map mode, and JRTI cameras kept the broken rendering until they were closed and reopened. They are now rebuilt half a second after the map closes, without interrupting streams, viewers or recordings (may cause a very brief freeze or lag spike to cameras that are rendering)
- Recordings no longer get stuck on "Saving..." or keep showing as recording after the game has already saved them. When the server closes a recording on its own (no data for 30 seconds), the web UI now notices and returns to idle instead of sending requests that keep failing, and saving gives up waiting after 15 seconds and leaves the file to the server
- Recording heartbeats now use their own endpoint and no longer pile up while the connection is slow
- A recording's camera stream now reconnects on its own when it ends (for example when the camera is closed and reopened in game), so a recording paused on signal loss records live frames again when it resumes instead of a frozen image


## v2.4.1 - 2026-09-22

### Fixed

- Cameras sharing the same part (e.g. Starship Expansion Project's booster and ship parts) now work independently; opening or streaming one camera no longer marks every camera on that part as open/streaming. A custom ID set on such a part now numbers its cameras in order (ID 10 gives 10, 11, 12...), and a custom name is suffixed with each camera's own name (thanks to Recoleto for bringing this to my attention)
- The plugin DLL's assembly version now matches the release; it had been left at `2.3.0.0` since v2.3.0, so tools reading the DLL version reported the wrong release


## v2.4.0 - 2026-09-20

### Added

- Features from v2.3.0.1 deemed stable, and now added to stable version
- Merged PR#25 (restore OpenGL far-PQS camera rendering- #25); many thanks to ruedigerlenz for contributing!


## v2.3.0.1 - 2026-05-31

### Added

- **(Experimental)** Scatterer sun flare now renders through JRTI cameras - the per-camera sun flare hook is mirrored onto our cameras via reflection so the flare stops being culled on the JRTI feed. Requires Scatterer integration enabled. This beta is lightly tested - please report flares that fail to appear at some sun angles, look misplaced, or affect the main view

### Fixed

- Night-vision camera mode no longer brightens the main game view - the night-vision filter cloned onto JRTI cameras was forcing the scene-global ambient light high every frame, which bled onto the main camera; the boost is now confined to the JRTI camera's own render pass. Builds on andredichev's fix for the same issue


## v2.3.0 - 2026-05-30

### Added

- (Experimental) Option to disable the web streaming server entirely - run JRTI with in-game camera windows only, no HTTP server, browser streaming, or recording. Lighter on low-end machines. Toggle in Settings > Stream / Capture, or set `EnableStreamServer` in `settings.cfg`. Takes effect on next flight scene entry
- Per-camera brightness, contrast, and gamma controls in the web viewer - adjustments are applied server-side so all viewers on the local network see the same image
- Per-camera FOV control in the web viewer (shown when the camera reports a valid FOV range from KSP)

### Changed

- In-game UI polish pass - more spacious layouts, larger text, roomier buttons and camera controls

### Fixed

- Camera IDs are now scoped to a flight session and freed when a craft is recovered or unloaded - relaunching a craft reliably restores its chosen IDs instead of them being bumped because a now-gone craft still held the number
- The web server no longer reaches into live in-game camera state from its request threads, removing a rare race that could surface as a crash near the web UI
- Two memory structures (the runtime camera-ID map and the finalized-recording set) no longer grow unbounded over a long session
- Camera windows now cascade on screen when opened instead of all stacking in the bottom-right corner
- Camera windows now open in full UI mode by default - minimal mode (preview only) can be enabled in settings or toggled per-window with a double-click
- Double-clicking the camera preview to toggle minimal mode now correctly resizes the window immediately (used to bug out and not properly resize until the next manual resize from the user)


## v2.2.0.1 - 2026-04-24

### Added

- Cameras can now be named & given a unique ID via the right-click part menu in the VAB - stored in the craft file, no external config needed

### Fixed

- Opening more than 4 viewer tabs no longer stalls - the status poll in the viewer now only starts after signal loss, eliminating the persistent per-tab connection that was saturating the browser's HTTP/1.1 connection pool
- WebM VINT encoding bitwise-or on sign-extended operand


## v2.2.0 - 2026-04-24

### Changed

- Settings menu now auto-saves instead of requiring the user to click "Save" (which is now removed), and applies changes immediately without needing to close the menu
- Cleaned up disposition of Web UI

### Added

- Docking camera overlay with telemetry (credits to andredichev for the PR)
- A new parameter `FixedPreviewAspectRatio` (boolean) to `settings.cfg`, allowing the in-game camera preview to be forced to a 1:1 aspect ratio (thanks to andredichev for the PR again)
- Mod version label in settings menu
- Minimal UI option in settings
- Fixed preview aspect ratio when `FixedPreviewAspectRatio` is enabled, so it doesn't stretch to fit the container (user setting, thanks to andredichev for the PR, once more :D)
- Added recording groups to allow recording a select subset of cameras within a group

### Fixed

- Drag the in-game preview by the camera image (on large screens, it can be difficult to target the title bar with the mouse... courtesy of andredichev)
- More space for the streaming label (suggestions from KSP forums && changes by andredichev)
- Mac camera streaming now works via a synchronous GPU readback fallback (Metal does not support Unity's async readback API)


## v2.1.0 - 2026-04-22

### Added

- Draggable camera cards instead of static, "randomly" (not really :p) ordered camera cards
- New "render every other frame" setting exposed, allowing rendering every frame (with warning about performance)

### Changed

- We now show live feed when camera is already being watched (costs no performance and nice to have)
- The camera status ("Idle" label, by default) clearer, i.e : when a camera being watched
- The two notes above close issue #13 proposing nice QoL changes
- Refactored the camera streaming JavaScript code (no functionality change)
- We now take a snapshot whenever camera goes to an inactive state from an active one doesn't watse ressources since it was active up until that point, smoothly allows to transition between active and inactive view
- Fix customlos.png not found (error 404) in some instances, where the code would mistakenly interpret is as always present when it's only conditionally there
- Watch button now still usable after camera disconnects (in cases where signal may come back)
- Bumped up default settings (performance improvements since v1.0.0 allows for that!!)
- Use Hullcam's FoV instead of our "own" FoV (still allow to modify it with the slider, but by default match Hullcam's if it's applicable)

### Fixed

- Anti-Aliasing minimum option from 1 to 0 (so it's clearer 0 means NO AA)
- Mobile experience should feel a lot better with the new responsive layout and touch-friendly controls


## v2.0.1 - 2026-04-22

### Fixed

- "Stop" button now properly turns green if a client is requesting the camera feed


## v2.0.0 Web UI Recording, Polishing, QoL and more! - 2026-04-20

### Added

- Recording is now available in this new version
- Unified **Settings & Integrations** menu merging the former Settings and Debug menus into a single scrollable window with four collapsible sections: Stream/Capture, Visual Mod Integrations, Diagnostics, and Troubleshooting
- Visual mod integrations (Deferred, TUFX, Scatterer, EVE, Parallax, Firefly) are now toggleable directly from the unified menu with live availability indicators
- **HullcamVDS Camera Filter** integration - discovers the active Hullcam filter/overlay material at runtime via reflection and blits it over the stream frame; falls back silently to raw frame when unavailable or unset
- Integration enable/disable state now persists to `settings.cfg` and is restored on launch (previously runtime-only)
- Stream All button on in-game Flight UI - streams all available cameras in one click (shown only when more than one camera is available)
- Settings button on in-game Flight UI - opens the unified settings menu directly from the flight toolbar window
- Custom LOS screen support (drop `customlos.png` alongside `los.png` to override)
- `GET /session` endpoint returning a per-launch UUID, used by the web client to detect a fresh game session
- Troubleshooting section in the unified menu documenting when a camera or feed reload is needed, with a one-click "Reload Integrations" button

### Fixed

- Persisted offline/destroyed camera cards from a previous game launch are now cleared on page load when a new game session is detected - the web client compares the stored session UUID against the server's and wipes `localStorage` on mismatch
- Firefox integration now properly allows recording (however, not constantly reliable, see known issues)

### Changed

- Integration enable flags moved from `JRTIDebugMenu` (runtime-only statics) to `JRTISettings` (persisted properties)  **Parallax still defaults to `false`**
- `JRTIDebugMenu` removed; all functionality absorbed into the unified `JRTISettingsGUI`
- Ctrl+Alt+F8 (former debug menu) and Ctrl+Alt+F9 (former settings) now both open the same unified menu

### Known Issues

- Firefox recording output is unreliable - the recorded file may be corrupt or unplayable
- Stale zero-byte buffer files are sometimes left in the recordings folder after a recording session ends
- macOS is not properly supported - a GPU async API used by this Unity version is unavailable on macOS (legacy KSP/Unity quirk); a fix is being investigated
- Performance degradation with Parallax enabled - Parallax integration is disabled by default for this reason


## v2.0.0-beta.4 Web UI Recording (Beta 4) - 2026-04-17

There is nothing permanent except change

### Added

- Server-side SIDX (segment index) injection on MP4 finalize, enabling frame-accurate scrubbing and seeking in all recorded files without any post-processing step

### Fixed

- Pause/Resume button on recording cards stayed visible when idle - `.btn` uses `display: inline-flex`, which overrode the HTML `hidden` attribute (whose default is `display: none`). Added a single `[hidden] { display: none !important; }` rule so the attribute works as expected everywhere it's used
- Camera-card footer size label now reads `LAST RECORDING SIZE = X MB` instead of a bare byte count, and persists after the recording ends instead of clearing the moment the state flips to idle
- Accidentally hardcoded WebM as mimeType instead of accepting whichever other flag was available in the candidate list, which caused recording to fail on certain occasions
- MP4 recordings were never seekable  `FixMp4` was silently crashing on every finalize due to a 4-byte header miscalculation in the SIDX builder (`28` → `32`), causing an `IndexOutOfRangeException` that was swallowed by the outer catch
- Offline camera cards disappeared on page refresh - `localStorage` was overwritten with only the live camera list on each sync, immediately evicting any card that had just gone offline. Persistence now snapshots all cards after each sync loop completes

### Changed

- `camera-card.js` refactor for readability (no behaviour change): state-dependent UI mutations now driven by a `REC_STATES` lookup table instead of a four-branch `if/else`, DOM construction split across `_buildPreview` / `_buildInfo` / `_buildFooter`, and the three near-identical copy-button blocks replaced by `makeButton` / `makeCopyButton` helpers
- The disabled-when-unsupported record button now uses a `.btn-unsupported` CSS class instead of inline `opacity` / `pointerEvents` styles, to match the existing `.btn.watch-disabled` pattern
- Removed WebM support due to inconsistent browser support. The list of MIME types is now just MP4 variants, which should be supported widely enough for the time being
- `JRTIStreamServer` split into partial class files by concern (`Http`, `Recording`, `Mp4`, `Types`) to reduce the size of the monolith
- `FixMp4` is now self-contained - wrapped in its own try-catch that logs full exceptions with stack trace and never propagates to `FinalizeRecordingSession`

### Known Issues

- Faint reflection/shadow artifact visible on Kerbin and the Mun through JRTI cameras when Scatterer and/or EVE are installed. Actual shadows render correctly, so this looks like a hook or reflection probe tied to the main camera's frustum bleeding into the mod camera. Under investigation
- Sometimes, there will be MP4 files with a size of 0 bytes that do not get cleaned up in the recordings folder. This problem is being investigated.


## v2.0.0-beta.3 Web UI Recording (Beta 3) - 2026-04-17

### Added

- Manual pause/resume button on recording cards
- Loss-of-signal triggered pause now waits 5 s before acting - the recording is allowed to capture the LOS screen during that window

### Fixed

- Grid layout broken after live/offline section split - `#cameras` rule was orphaned; replaced with rules targeting `#cameras-live` and `#cameras-offline`
- Recording cards no longer show a double preview: the recorder canvas is now absolutely positioned and the offline overlay is explicitly hidden on mount
- Snapshot loop no longer fires immediately on every card at once after the jitter refactor; first fetch is immediate, jitter only offsets the interval start

### Changed

- LOS signal to the recorder is decoupled from the visual offline state - the recorder has its own 5 s delay independent of the overlay delay
- Paused status text no longer reads "signal lost", since pause is now also user-triggered


## v2.0.0-beta.2 Web UI Recording (Beta 2) - 2026-04-17

### Added

- Remote viewers (non-localhost) get a local Save-As dialog instead of uploading to the KSP machine
- "Copy URL" copies the viewer page link; new "Copy Raw" button copies the bare MJPEG feed URL for OBS and other external tools (with a hover tooltip)

### Fixed

- Removed `video/x-matroska;codecs=avc1` from the MIME candidate list - it is unsupported by all major browsers and was masking the correct VP9 WebM fallback on Linux
- Cameras no longer render when nobody is watching - the lazy rendering guard is now applied before `SetCamerasEnabled`, not after. Previously the GPU rendered every frame regardless of active clients
- Snapshot polling interval raised to 10 s (was 2 s) and snapshot interest window reduced to 3 s, so cameras sleep between polls rather than staying hot continuously
- Heartbeat and server-side session management are now skipped entirely for remote (local-save) recordings


## v2.0.0-beta.1 Web UI Recording (Beta 1) - 2026-04-16

### Added

- Basic recording support in the web UI (experimental)
- Recording support in the C# API


## v1.0.0 - 2026-04-15

### Added

- Initial public release
