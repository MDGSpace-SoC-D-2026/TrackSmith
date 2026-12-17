# TrackSmith

**Draw your circuit. Build it. Drive it. Improve your lap.**

A browser-based, low-poly 3D racing and custom-track design game developed as part of **MDGSpace SoC-D 2026, IIT Roorkee**.

[Official repository](https://github.com/MDGSpace-SoC-D-2026/TrackSmith) · [Issues](https://github.com/MDGSpace-SoC-D-2026/TrackSmith/issues) · [Pull requests](https://github.com/MDGSpace-SoC-D-2026/TrackSmith/pulls)

**Project status:** Initial development and environment setup. This README documents the intended architecture, development workflow and four-week deliverables. Features and commands that depend on unfinished modules are identified below; this is not a claim that the complete game has already shipped.

## Contents

- [Overview](#overview)
- [Scope and gameplay](#scope-and-gameplay)
- [System architecture](#system-architecture)
- [Technology stack](#technology-stack)
- [Installation and local development](#installation-and-local-development)
- [Development commands](#development-commands)
- [Repository structure](#repository-structure)
- [Track geometry and validation](#track-geometry-and-validation)
- [Vehicle physics](#vehicle-physics)
- [Timing, telemetry and lap analysis](#timing-telemetry-and-lap-analysis)
- [Data model](#data-model)
- [Phone controller and networking](#phone-controller-and-networking)
- [Team responsibilities and roadmap](#team-responsibilities-and-roadmap)
- [Git and contribution workflow](#git-and-contribution-workflow)
- [Testing and acceptance criteria](#testing-and-acceptance-criteria)
- [Troubleshooting](#troubleshooting)
- [Deployment](#deployment)
- [Team and references](#team-and-references)

## Overview

Most racing games provide a fixed set of circuits. Existing track editors often separate construction from testing, making it difficult for beginners to understand why a particular corner, slope or layout is not suitable for driving.

TrackSmith brings these activities into one browser-based experience. A player draws a closed route using control points, adjusts its width and elevation, generates a 3D road with matching physics collision, validates the resulting circuit and then drives a timed lap. After driving, the player can review sector times and identify where time was lost.

The emphasis is on responsive controls, reliable track geometry, meaningful driving physics and useful performance feedback rather than photorealistic graphics. Tracks are generated from user-defined curves, not real-world maps or predefined road tiles.

## Scope and gameplay

### Core four-week deliverable

| Feature | Intended behaviour |
| --- | --- |
| Track editor | Add, move and delete control points; edit width; place checkpoints. |
| Elevation editor | Raise or lower points or sections, preview the elevation profile and inspect slope. |
| Track generation | Create a continuous 3D road, curbs, barriers and corresponding collision geometry. |
| Validation | Highlight invalid or difficult sections with understandable errors and warnings. |
| Driving | Single-player keyboard-controlled arcade-style driving on flat, hilly and banked tracks. |
| Time trial | Record valid laps and sector times using ordered checkpoints. |
| Ghost replay | Save and replay the player's own best valid lap as a translucent car. |
| Performance report | Compare sector performance against an estimated reference lap and identify the largest losses. |
| Track library | Save and load tracks locally; import and export JSON. |
| Presentation | Low-poly scenery, menus, speed display, chase camera and a shareable browser build. |

### Stretch goals

- Optional phone steering through motion sensors and touch throttle/brake controls.
- A rule-based practice-track generator targeting a player's weakest type of sector.

Multiplayer, live opponents, remote accounts, online leaderboards, real-world map integration and AI-generated coaching are **not part of the initial deliverable**. No paid or key-based external API is required for the core game.

### Intended player flow

```mermaid
flowchart TD
    A[Open TrackSmith] --> B[Create or load track]
    B --> C[Draw and edit route]
    C --> D[Adjust width and elevation]
    D --> E[Build and validate]
    E --> F{Blocking errors?}
    F -->|Yes| C
    F -->|No| G[Drive time trial]
    G --> H[Review laps, sectors and ghost]
    H --> I{Next action}
    I -->|Improve driving| G
    I -->|Modify track| C
    I -->|Save or export| J[Local track library]
```

Keyboard input is the baseline. The exact key bindings will be finalized in the control configuration and shown in the in-game help. A proposed starting mapping is `W`/up arrow for throttle, `S`/down arrow for brake and `A`/`D` or left/right arrows for steering. Phone pairing will remain optional and will not be a prerequisite for driving.

## System architecture

TrackSmith is primarily a client-side application. Three.js renders the scene; Rapier simulates physics in the browser. The Node.js server serves the production frontend and, if the phone controller is implemented, relays controller input. It is not an authoritative multiplayer physics server.

```mermaid
flowchart LR
    subgraph Browser[Desktop game browser]
        UI[Menus and track editor] --> GEO[Track geometry and validator]
        GEO --> RENDER[Three.js renderer]
        GEO --> PHYS[Rapier physics]
        INPUT[Keyboard or controller input] --> PHYS
        PHYS --> RENDER
        PHYS --> TIME[Checkpoints, timing and telemetry]
        GEO --> REF[Reference lap model]
        TIME --> REPORT[Ghost and sector report]
        REF --> REPORT
        UI <--> DB[(IndexedDB)]
        REPORT --> DB
        DB <--> JSON[JSON import and export]
    end
    subgraph Server[Node.js / Express]
        HOST[Static frontend hosting]
        RELAY[WebSocket relay and in-memory rooms]
    end
    PHONE[Optional phone controller] <-->|HTTPS and WSS| RELAY
    RELAY -->|Normalized input| INPUT
    HOST -->|Serves game pages| UI
    HOST -->|Serves controller page| PHONE
```

The track geometry module and vehicle physics module share a consistent coordinate system: metres, seconds, kilograms, `Y` as the vertical axis and `X`/`Z` as the horizontal plane. The renderer and collision system must use the same generated road data. Timing is based on fixed physics steps rather than rendering frames. Track data and personal lap history are stored locally in the browser; temporary phone rooms are stored in server memory only.

## Technology stack

### Runtime dependencies

All npm packages are installed locally inside the project; do not install them globally. Exact resolved versions are recorded in `package-lock.json`, which is the authoritative dependency snapshot.

| Package | Responsibility |
| --- | --- |
| `three` | Rendering, camera, lights, geometry, spline sampling, model loading and instanced scenery. |
| `@dimforge/rapier3d-compat` | WebAssembly physics, rigid bodies, raycast vehicle controller, trimesh collision and sensors. |
| `express` | HTTP server and production static asset hosting. |
| `ws` | Server-side WebSocket communication for the optional controller. |
| `dotenv` | Environment configuration where needed. |
| `idb` | Promise-based access to browser IndexedDB. |
| `zod` | Validation of imported tracks and other structured input. |
| `chart.js` | Elevation and driving-performance graphs. |
| `stats.js` | Development FPS/performance monitoring. |

### Development and testing dependencies

| Package | Responsibility |
| --- | --- |
| `vite` | Frontend development server and production bundling. |
| `vitest` | Automated unit and integration tests. |
| `eslint`, `@eslint/js`, `globals` | JavaScript linting and environment definitions. |
| `prettier` | Consistent code formatting. |
| `@playwright/test` | Automated browser and end-to-end tests. |
| `supertest` | HTTP server testing. |
| `fake-indexeddb` | IndexedDB testing in Node.js. |
| `@types/node`, `@types/three`, `@types/express`, `@types/ws`, `@types/stats.js`, `@types/supertest` | Editor autocomplete and JavaScript type information; planned development dependencies. |

The application uses JavaScript ES modules, HTML and CSS. The Rapier compatibility package contains its compiled WebAssembly runtime. No separate C/C++, Rust, Java, Python or WebAssembly compiler is required for this architecture. Unity, Unreal, Godot, React, Flutter and a database server are not prerequisites. C++/WASM optimizations would be considered only if profiling demonstrates a need.

Browser APIs include IndexedDB, File, WebSocket, Performance and, for the optional controller, DeviceMotion and Screen Wake Lock. They do not require npm installation.

## Installation and local development

### 1. Prerequisites

The shared development environment targets 64-bit Windows with a modern, WebGL2-capable desktop browser. Other platforms may work but must be tested separately.

| Tool | Requirement / purpose |
| --- | --- |
| [Node.js](https://nodejs.org/en/download/archive/v24.23.0) | **v24.23.0**, pinned for the initial setup. Use the exact version declared in `package.json` if the team updates it. |
| npm | Bundled with Node.js; initial verified version: **11.21.3**. |
| [Git](https://git-scm.com/download/win) | Git command-line client. GitHub Desktop is optional. |
| [Visual Studio Code](https://code.visualstudio.com/download) | Shared editor and integrated terminal. |
| [Google Chrome](https://www.google.com/chrome/) or equivalent | Local game testing and developer tools, with graphics acceleration enabled. |
| GitHub account | Authorized access to the official MDGSpace repository for contributors. |
| [Blender LTS](https://www.blender.org/download/lts/) | For members creating or editing 3D assets; export glTF/GLB. |
| [Postman](https://www.postman.com/downloads/) | Optional HTTP/WebSocket debugging tool. |
| [Cloudflared](https://developers.cloudflare.com/tunnel/downloads/) | Optional HTTPS tunnel for phone-controller development. |

Install Node.js and Git with their executable folders on `PATH`. Restart VS Code and terminals after installation. The Windows ZIP distribution of Node.js is also suitable if its extracted folder is added to the user PATH. Use a stable, approved Node.js release rather than a nightly or alpha build.

In VS Code, open the Command Palette (`Ctrl+Shift+P`), select **Terminal: Select Default Profile**, and choose **Command Prompt** on Windows. The commands below use CMD syntax.

Verify:

```bat
node --version
npm --version
npx --version
git --version
code --version
where node
where npm
where git
node -p "process.platform + ' ' + process.arch"
```

The pinned Node.js version should match the repository's `engines.node`; `win32 x64` is the normal result on 64-bit Windows. A different npm patch version is not automatically a failure, but contributors should use the agreed environment and the committed lockfile.

### 2. Configure Git and clone the official repository

Use your own GitHub account and Git identity; accept the organization invitation if required. Do not create a second project repository or initialize Git inside a directory that was already cloned.

```bat
git config --global user.name "YOUR_NAME"
git config --global user.email "YOUR_GITHUB_EMAIL"
git config --global init.defaultBranch main
git config --global core.editor "code --wait"
git config --global core.longpaths true

if not exist C:\dev mkdir C:\dev
cd /d C:\dev
git clone https://github.com/MDGSpace-SoC-D-2026/TrackSmith.git
cd TrackSmith
git remote -v
git status
code .
```

Replace the name and email placeholders with your own Git identity. An empty-repository warning is expected **only** before the first commit. If the repository is still empty, wait for the agreed bootstrap commit rather than having all three members independently initialize it.

### 3. Install the shared npm dependencies

Once `package.json` and `package-lock.json` exist in the cloned repository, run from its root:

```bat
npm ci
npm ls --depth=0
npm audit
```

`npm ci` installs the locked dependency graph and fails if the manifest and lockfile disagree. Do not delete the lockfile or run `npm audit fix --force` to hide an installation problem. Audit findings should be reviewed before changing dependencies.

**One-time bootstrap only:** if the official repository is genuinely empty and the team has agreed on the initializer, the following commands establish the initial manifest. They are not required for normal contributors cloning an initialized repository. Do not rerun them over an existing project.

```bat
npm init -y
npm pkg set name=tracksmith
npm pkg set type=module
npm pkg set private=true --json
npm config set save-exact true --location=project
npm config set engine-strict true --location=project
npm pkg set "engines.node=24.23.0"

npm install --save-exact three @dimforge/rapier3d-compat express ws dotenv idb zod chart.js stats.js
npm install -D --save-exact vite vitest eslint @eslint/js globals prettier @playwright/test supertest fake-indexeddb
npm install -D --save-exact @types/node@24 @types/three @types/express @types/ws @types/stats.js @types/supertest
```

The initializer must also create the entry points, configuration and npm scripts described below before pushing the setup. `npm init` alone does not create a working Vite application. The default `license` field from `npm init` should be reviewed with MDGSpace; it does not establish an approved project license.

### 4. VS Code workspace

Recommended extensions (run in CMD or install by ID through the Extensions panel):

```bat
code --install-extension esbenp.prettier-vscode
code --install-extension dbaeumer.vscode-eslint
code --install-extension usernamehw.errorlens
code --install-extension eamodio.gitlens
code --install-extension GitHub.vscode-pull-request-github
code --install-extension EditorConfig.EditorConfig
code --install-extension christian-kohler.path-intellisense
code --install-extension christian-kohler.npm-intellisense
code --install-extension vitest.explorer
code --install-extension ms-playwright.playwright
```

Role-specific extensions are optional:

```bat
code --install-extension cesium.gltf-vscode
code --install-extension humao.rest-client
```

The repository should keep shared settings in `.vscode/settings.json`, with UTF-8, LF line endings, two-space indentation, Prettier formatting and ESLint validation. Personal themes, terminal colours and machine-specific paths belong in VS Code User Settings, not committed workspace settings.

Project-level configuration lives at the repository root: `.npmrc`, `.editorconfig`, `.gitattributes`, `.gitignore`, `.prettierrc.json`, `eslint.config.js` and `vite.config.js`. Ignore `node_modules/`, `dist/`, test reports, coverage, logs and private `.env` files. Commit both `package.json` and `package-lock.json`.

### 5. Optional Playwright browser binaries

Playwright's npm package and its browser binaries are separate installations. For the initial desktop test suite:

```bat
npx playwright install chromium
```

For cross-browser testing later, on a supported OS:

```bat
npx playwright install
```

If downloading fails, core development, Vitest and manual Chrome testing can continue. Playwright can also be configured to use an existing Chrome installation with `use: { channel: 'chrome' }` in its test configuration. This is an alternative test target, not proof that the bundled Chromium, Firefox or WebKit tests have passed.

### 6. Run the application

After the initial `index.html`, `src/main.js` and npm scripts are committed:

```bat
npm run dev
```

Open <http://localhost:5173>. Stop a running development process with `Ctrl+C`.

The standalone frontend should support keyboard input without a backend. Once `server/index.js` is implemented, open a second terminal for the backend:

```bat
npm run server:dev
```

| Local service | Address | Purpose |
| --- | --- | --- |
| Vite development server | `http://localhost:5173` | Frontend development and hot reload. |
| Express server | `http://localhost:3000` | Backend and production static hosting. |
| Vite production preview | `http://localhost:4173` | Preview the compiled frontend, not a production WebSocket server. |
| API proxy | `/api` | Reserved frontend-to-backend HTTP prefix; endpoints to be implemented. |
| WebSocket proxy | `/ws` | Intended relay path; backend must explicitly handle this path. |

Vite's development proxy forwards `/api` and `/ws` to port 3000. No proxy is required for standalone game functions. In production, the intended design serves frontend and WebSocket traffic from the same origin. Once the phone page is added, configure Vite's multi-page build so both `index.html` and `phone.html` appear in `dist/`.

## Development commands

Run from the repository root. Commands for tests, server and phone features depend on the corresponding files being present. The following is the agreed script contract for the bootstrap; use `npm run` to see the scripts that actually exist.

| Command | Purpose |
| --- | --- |
| `npm ci` | Install exact locked dependencies. |
| `npm run dev` | Start Vite on port 5173. |
| `npm run build` | Generate the production frontend in `dist/`. |
| `npm run preview` | Preview the production build on port 4173. |
| `npm run server` | Start `server/index.js` once implemented. |
| `npm run server:dev` | Start the backend with Node's watch mode. |
| `npm test` | Run unit tests in `tests/unit/`. |
| `npm run test:watch` | Run unit tests in watch mode. |
| `npm run test:e2e` | Run configured Playwright tests. |
| `npm run lint` | Run ESLint. |
| `npm run format` | Format project files with Prettier; modifies files. |
| `npm ls --depth=0` | List installed direct dependencies. |
| `npm audit` | Report known dependency vulnerabilities. |

If scripts have not yet been added during bootstrap, the intended commands are:

```bat
npm pkg set "scripts.dev=vite --strictPort"
npm pkg set "scripts.build=vite build"
npm pkg set "scripts.preview=vite preview"
npm pkg set "scripts.test=vitest run tests/unit"
npm pkg set "scripts.test:watch=vitest tests/unit"
npm pkg set "scripts.test:e2e=playwright test"
npm pkg set "scripts.lint=eslint ."
npm pkg set "scripts.format=prettier --write ."
npm pkg set "scripts.server=node server/index.js"
npm pkg set "scripts.server:dev=node --watch server/index.js"
```

## Repository structure

The following is the target structure. Empty folders are not tracked by Git, and planned files will appear as their modules are implemented.

```text
TrackSmith/
├── .vscode/                 # Shared editor configuration
│   └── settings.json
├── src/
│   ├── main.js              # Browser entry point
│   ├── track/               # Editor, spline, road meshes, validation
│   ├── physics/             # Rapier world, vehicle and physics controls
│   ├── ui/                  # Menus, HUD, elevation and report interfaces
│   ├── game/                # Main loop and integration
│   ├── storage/             # IndexedDB, JSON import/export
│   ├── timing/              # Checkpoints, timing, ghost and telemetry
│   └── shared/              # Common data contracts and configuration
├── server/                  # Express hosting, WebSocket relay
│   └── index.js
├── public/
│   └── assets/
│       ├── models/          # GLB/glTF and low-poly assets
│       ├── textures/
│       └── audio/           # Optional sound assets
├── tests/
│   ├── unit/
│   └── e2e/
├── index.html               # Main game entry
├── phone.html               # Optional phone controller entry
├── vite.config.js
├── eslint.config.js
├── playwright.config.js     # When E2E tests are added
├── .editorconfig
├── .gitattributes
├── .gitignore
├── .npmrc
├── .prettierrc.json
├── package.json
├── package-lock.json
└── README.md
```

`src/shared/` should contain agreed interfaces, units and configurable defaults. Avoid duplicating track generation, physics and telemetry logic across modules.

## Track geometry and validation

### Geometry pipeline

1. Store an ordered collection of editable control points with `x`, `y`, `z`, road width and optional banking override.
2. Generate a smooth closed centreline using Three.js `CatmullRomCurve3`, sampled at approximately one-metre intervals along arc length.
3. Calculate local tangents, curvature, corner radius and gradient from neighbouring samples. Interpolate elevation and width smoothly.
4. Build a local forward/right/up frame for each sample, tilt it by the banking angle and create road edges, curbs and barriers.
5. Join the cross-sections into indexed triangles using `BufferGeometry`. Handle the closed-loop seam without gaps, inverted triangles or duplicate-distance samples.
6. Build Rapier trimesh colliders from matching vertex/index arrays, using the same transforms as the rendered geometry.
7. Generate scenery and pillars using a seed recorded in the track data so visual placement can be reproduced.

### Initial geometry parameters

| Parameter | Initial value / rule |
| --- | --- |
| Coordinate unit | Metre (m). |
| Route shape | Closed spline; ordered control points. |
| Control-point spacing | At least 5 m. |
| Centreline sampling | Approximately 1 m along arc length. |
| Road width | 6–14 m. |
| Banking | Curvature-based, clamped to ±15°; manual point overrides supported. |
| Barrier wall height | Approximately 1 m. |
| Checkpoints | At least three total; ordered along the route with start/finish first. |
| Gradient | Displayed in degrees and percent. |
| Corner radius | Estimated from nearby samples, in metres. |
| Scenery | Seeded, low-poly assets within the editor area. |

For a sample interval with vertical change `dy` and horizontal distance `dHorizontal`, the slope angle is `atan2(dy, dHorizontal)` and the signed percent gradient is `100 * dy / dHorizontal` where the horizontal distance is non-zero. Corner radius is the inverse of curvature (`r = 1 / kappa`) for non-zero curvature; treat straight sections as having effectively infinite radius.

### Validation rules

| Check | Intended result |
| --- | --- |
| Route size | Reject insufficient points, invalid spacing or unsuitable length. |
| Self-overlap | Reject overlapping road surfaces unless an intended bridge has sufficient vertical clearance. |
| Corner radius | Warn or reject corners below the configured radius limits. |
| Gradient | Warn or reject excessively steep sections. |
| Crest | Warn when the design-speed model indicates a risk of becoming airborne. |
| Checkpoints | Reject missing, invalid or out-of-order checkpoints. |
| Geometry integrity | Check finite coordinates, non-degenerate triangles and mesh/collider alignment. |

Errors block the Drive action; warnings allow driving. Highlight the problematic section and show a readable message, for example `Slope 21° in sector 4`. This is an example message, not a finalized threshold. Minimum track length, minimum corner radii, bridge clearance, slope limits and warning/error cut-offs must be finalized through playtesting and kept in a shared configuration rather than invented as fixed values here.

## Vehicle physics

The initial vehicle uses Rapier's raycast vehicle controller: a dynamic rigid-body chassis with four raycast suspension wheels. Three.js displays the chassis and wheels, while Rapier controls motion and collision.

### Starting vehicle configuration

These are proposal values and tuning targets, not measured game performance.

| Parameter | Initial value |
| --- | --- |
| Chassis mass | Approximately 900 kg. |
| Wheelbase | Approximately 2.6 m. |
| Centre of mass | Lowered relative to the visible chassis; final offset to be tuned. |
| Maximum engine force | Approximately 7,000 N. |
| Maximum model speed | Approximately 44 m/s (158.4 km/h). |
| Nominal acceleration target | Roughly 0–100 km/h in 5 s, subject to simulation testing. |
| Maximum braking deceleration | Approximately 9 m/s². |
| Maximum steering lock | 30°. |
| Steering speed scale | Approximately 20 m/s. |
| Downforce target | About 30% of vehicle weight at maximum model speed. |
| Grip and suspension | Configurable per axle; values determined by testing. |
| Physics update | Fixed 60 Hz (1/60 s per step). |
| Collision | Continuous collision detection on the car. |

### Handling model

```text
Engine force:      F = throttle * F_max * (1 - v / v_max)
Steering angle:    delta(v) = delta_max / (1 + (v / v_s)^2)
Aerodynamic drag:  F_drag = k_d * v^2
Downforce:         F_down = k_df * v^2
```

Clamp the engine model appropriately at and above its nominal maximum speed. Apply drag opposite to motion and downforce in the intended downward direction. Braking acts on the wheels in proportion to brake input. Wheel friction, suspension stiffness, damping, mass distribution and aerodynamic coefficients belong in a shared car setup configuration. Integrate using a fixed-step accumulator and keep rendering independent of physics timing.

### Respawn and fallback

Respawn at the last valid checkpoint, facing along the centreline, if the car:

- remains upside down for 2 seconds;
- remains stuck for 3 seconds with throttle applied; or
- falls 20 metres below the road.

A respawn marks the lap as assisted, making it ineligible to become a best valid lap. Define the stuck-speed threshold during implementation. If the raycast vehicle is still unstable on slopes or banks after the proposal's three-day Week II tuning window, switch to the sphere-based arcade controller. The alternative uses a rigid-body sphere and a visual car aligned with the road normal; timing, telemetry and track interfaces should remain compatible.

## Timing, telemetry and lap analysis

### Checkpoints and timing

Checkpoint gates span the road width and use the local track frame. A crossing counts only when the car passes through the gate in the forward direction (`velocity dot tangent > 0`) and gates are visited in order. Crossing start/finish alone must not count as a complete lap.

Time is derived from physics ticks (`t = n / 60`). Estimate the crossing instant within a tick using signed distances to the gate plane before and after the crossing:

```text
t_cross = t_prev + dt * d0 / (d0 - d1)
```

This permits millisecond-resolution recording without tying timing to rendering FPS. It is an interpolated estimate rather than a guarantee of physical millisecond accuracy. Checkpoint order validates a lap; ten equal-distance analysis sectors provide independent performance measurements.

### Ghost and telemetry

| Parameter | Intended value |
| --- | --- |
| Analysis sectors | 10 equal-distance sectors. |
| Ghost sample rate | 30 Hz (one sample every 1/30 s). |
| Example ghost size | About 2,700 samples for a 90-second lap. |
| Ghost sample | Position `x, y, z` and quaternion `qx, qy, qz, qw`. |
| Best lap eligibility | Valid, unassisted lap only. |
| Telemetry | Track distance, time, speed, throttle, brake, steer and lateral offset. |

The ghost is visual only; it must not collide with the player's car or affect physics. Use interpolation between recorded frames for smooth replay. Record per-lap telemetry in memory and save only the records needed for persistence.

### Estimated reference lap

Use a quasi-steady-state simulation over the track samples. For bank angle `theta`, corner radius `r`, friction coefficient `mu` (initially about 1.0) and gravitational acceleration `g`, the proposal uses:

```text
v_lim = min(v_max, sqrt(g * r * (tan(theta) + mu) / (1 - mu * tan(theta))))
```

A flat corner reduces to `sqrt(mu * g * r)`, subject to the model speed limit. Guard degenerate radii, invalid denominators and non-physical input values. Use forward acceleration and backward braking passes to impose speed constraints:

```text
v_next^2 <= v_prev^2 + 2 * a_acc * ds
v_prev^2 <= v_next^2 + 2 * a_brk * ds
segment time = 2 * ds / (v_k + v_k+1)
```

The proposal calls for two passes around the loop; verify convergence or handle non-convergence explicitly. Adjust effective acceleration/braking for grade using the signed gravity component `g * sin(phi)`, where `phi` is the slope angle. The result is an estimated par lap, not a guaranteed optimal or achievable world-record lap.

### Rule-based performance report

For sector `i`, the pace-adjusted time loss is:

```text
loss_i = t_player_i - t_ref_i * (T_player / T_ref)
```

Show the three largest positive losses and identify likely causes from geometry and telemetry, such as a tight corner, steep climb, crest, barrier contact or unnecessary braking on a straight. Example: `Sector 7, +0.4 s: tight left; minimum speed 9 m/s, estimated limit 12 m/s.` These are illustrative values. Reports use deterministic rules and tunable thresholds rather than an external AI API.

The optional practice-track generator will create seeded control-point data emphasizing the weakest feature and run it through the same validation pipeline.

## Data model

TrackSmith uses IndexedDB for local persistence and JSON for portable track and lap data. No external database is needed. The filenames below describe intended export conventions, not server-side storage paths.

| Entity | Storage | Fields |
| --- | --- | --- |
| Track | IndexedDB / `tracks/<id>.json` | `schema_version` (integer), `id` (UUID string), `name`, `author`, `created_at` (Unix seconds), `seed` (integer), `closed` (true), `control_points`, `checkpoints`, `meta`. |
| ControlPoint | Within Track | `x`, `y`, `z` (metres), `width` (metres, 6–14), `bank_deg` (number or null). |
| Checkpoint | Within Track | `s` (distance along route in metres), `kind` (`start_finish` or `check`). |
| Track metadata | Within Track, cached | `length_m`, `est_lap_s`, `max_slope_deg`, `min_radius_m`. Recompute when geometry changes. |
| LapRecord | IndexedDB / `laps/<track_id>.json` | `track_id`, `lap_ms`, `sector_ms` (10 integers), `valid` (boolean), `recorded_at`, `car_setup`, `ghost_file`. |
| Ghost | IndexedDB / `ghosts/<id>.json` | `dt` (1/30 s), `frames` (arrays of seven position/quaternion numbers). |
| Telemetry | Browser memory, per lap | `s`, `t`, `speed`, `throttle`, `brake`, `steer`, `lateral_offset`. |
| Room | Server memory | `code` (4 characters), `host_id`, `controller_id` (string or null), `last_active` (milliseconds). |

### Example track JSON

The following is an illustrative schema example, not a shipped or prevalidated circuit. `schema_version: 1` is a proposed initial version; checkpoint distances and cached geometry values must be derived and validated against the sampled centreline before driving.

```json
{
  "schema_version": 1,
  "id": "0ab2e1f1-2a3b-4c5d-8e6f-123456789abc",
  "name": "Example Loop",
  "author": "TrackSmith",
  "created_at": 1797465600,
  "seed": 42,
  "closed": true,
  "control_points": [
    { "x": 0, "y": 0, "z": 0, "width": 10, "bank_deg": null },
    { "x": 80, "y": 0, "z": 0, "width": 10, "bank_deg": null },
    { "x": 80, "y": 2, "z": 60, "width": 10, "bank_deg": null },
    { "x": 0, "y": 0, "z": 60, "width": 10, "bank_deg": null }
  ],
  "checkpoints": [
    { "s": 0, "kind": "start_finish" },
    { "s": 75, "kind": "check" },
    { "s": 150, "kind": "check" }
  ]
}
```

Imported data must be checked for schema version, finite numeric values, allowed dimensions, point count and ordering, checkpoint validity and geometry constraints. Do not trust cached metadata from imported files or evaluate imported strings as code. Define size limits for imports and telemetry before release. Records should be associated with the relevant track revision and car configuration so an old best lap is not compared against a materially changed circuit.

### Shared input contract

The keyboard and optional phone should produce the same normalized input representation. The following is the proposed shared interface:

```js
{
  steer: 0,    // -1 = left, 0 = neutral, +1 = right
  throttle: 0, // 0 to 1
  brake: 0     // 0 to 1
}
```

Clamp values to their permitted range, reject non-finite inputs and document which module owns input sampling, physics updates and telemetry. Shashwat and Suraj must agree on the generated centreline, mesh buffers, spawn pose and checkpoint interfaces; Suraj and Madhav must agree on vehicle input/state and timing events before integration.

## Phone controller and networking

> Stretch goal. Keyboard driving must remain fully functional without a phone, relay server or internet connection once the local game assets are loaded.

### Pairing flow

1. The desktop creates a room and displays a four-character pairing code and controller URL.
2. The phone opens the controller page over HTTPS and enters the code.
3. The user grants motion permission, holds the phone in landscape and calibrates the neutral position.
4. A turn-right calibration step corrects orientation/sign differences between devices.
5. Steering comes from phone motion; throttle and brake use touch controls.
6. The WebSocket relay forwards normalized input to the game. The desktop consumes it through the same interface as keyboard input.

### Initial controller and network parameters

| Parameter | Initial value |
| --- | --- |
| Room code | 4 characters. |
| Room membership | One game host and one optional controller. |
| Idle room expiration | 10 minutes. |
| Steering sensor | `DeviceMotionEvent.accelerationIncludingGravity`. |
| Steering angle | `atan2(ay, ax)` in the screen plane, relative to calibration. |
| Steering range | ±45° mapped to -1 through +1. |
| Steering dead zone | 3°. |
| Exponential smoothing | Alpha approximately 0.25. |
| Input transmission | 30 Hz. |
| Socket rate limit | 60 messages per second per socket. |
| Ping/pong interval | Every 2 seconds. |
| Stale input timeout | 300 ms. |
| Transport | WebSocket; WSS when served over HTTPS. |

Wrap the calibrated steering angle to ±180°, apply the dead zone, clamp the result and smooth it. Detect unsupported sensors and denied permissions. Touch steering is the fallback; the Screen Wake Lock API is best-effort and failure should not prevent play.

### Relay protocol

JSON text frames; final payload validation and error messages will be implemented in the server. The protocol uses a `type` discriminator as a proposed convention.

| Type | Payload fields | Direction / behaviour |
| --- | --- | --- |
| `join` | `role` (`host` or `controller`), `room`, `name` | Client → relay on pairing. |
| `input` | `seq`, `steer`, `throttle`, `brake` | Controller → relay → host, nominally 30 Hz; discard stale sequence numbers. |
| `state` | `controller_connected` | Relay → host when controller connection changes. |
| `ping`, `pong` | `ts` | Application-level round-trip latency checks every 2 s. |

Example controller message:

```json
{
  "type": "input",
  "seq": 101,
  "steer": -0.25,
  "throttle": 0.8,
  "brake": 0
}
```

If no valid input is received for 300 ms, throttle returns to zero and steering eases towards neutral. Clear stale control state on disconnect, including any brake input according to the chosen safe control policy. Use explicit room membership, input validation, message size limits, role checks, rate limits and room expiry. A four-character room code is a convenience pairing mechanism, not strong authentication for an unrestricted public service. Do not send credentials or personal information through the controller protocol.

### Local HTTPS testing

Motion sensor APIs require a secure context on supported mobile browsers. On iOS, request motion permission from a user gesture where the API requires it. A phone accessing plain HTTP on a laptop's private LAN address will generally not meet this requirement. HTTPS pages must use secure WebSocket connections (`wss://`) for remote relay traffic.

Cloudflared is optional and only needed when testing the phone controller over an HTTPS tunnel. Windows installation:

```bat
winget install --id Cloudflare.cloudflared -e
cloudflared --version
```

Alternatively, download the official Windows amd64 executable from the [Cloudflared releases](https://github.com/cloudflare/cloudflared/releases) page, place it in a dedicated folder such as `C:\cloudflared`, and add that folder to the user PATH. Restart the terminal and verify `where cloudflared`.

After both the production frontend build and Express static hosting are implemented, run:

```bat
npm run build
npm run server
```

In a separate terminal:

```bat
cloudflared tunnel --url http://localhost:3000
```

Open the resulting temporary HTTPS URL on the desktop and phone, using the controller page provided by the application. The server must actually serve both built pages and accept WebSocket upgrades on `/ws`; a tunnel does not implement these routes automatically. Only expose the intended test application, not secrets or unrelated local services. Stop the tunnel with `Ctrl+C` when testing ends. Quick Tunnels are temporary development facilities, not the permanent deployment URL.

## Team responsibilities and roadmap

### Ownership

| Member | Primary responsibility | Key hand-off |
| --- | --- | --- |
| Shashwat Sharma Phukan | Track editor, spline geometry, road meshes, elevation, banking, validation and scenery. | Road buffers, centreline samples, checkpoint placement and track configuration. |
| Suraj Kumar | Vehicle physics, Rapier world, handling, collisions, respawns and physical telemetry. | Normalized control interface, vehicle state, physics events and tuning configuration. |
| Madhav Gautam | Web application, menus/HUD, integration, storage, timing/report UI, backend, optional phone relay and deployment. | Shared app lifecycle, data contracts, persistence, reports, server and build integration. |

Reference-lap calculations, checkpoint timing and end-to-end debugging are shared tasks: track geometry supplies the model, physics supplies the driving measurements, and the web/game-systems module presents and persists the results. Ownership does not prevent team members reviewing or contributing to another module.

### Implementation dependency flow

```mermaid
flowchart TD
    A[Shared repository, tools and interfaces] --> B[Shashwat: basic road and collider]
    A --> C[Suraj: basic car on temporary flat ground]
    A --> D[Madhav: browser shell and game loop]
    B --> E[First integration: car drives on road]
    C --> E
    D --> E
    E --> F[Editor, elevation and validation]
    E --> G[Handling, suspension and respawns]
    E --> H[UI, storage and timing]
    F --> I[Integrate checkpoints and telemetry]
    G --> I
    H --> I
    I --> J[Reference lap, reports and ghost replay]
    J --> K[Testing, polish and deployment]
    G -. Optional phone input .-> L[Phone controller and relay]
    L -. If ready .-> K
```

The first three workstreams can proceed in parallel. The physics developer can use a temporary flat test ground; the web developer can use mock track and lap data. Do not wait until the final week to combine modules.

### Four-week milestones

| Week | Shashwat | Suraj | Madhav | Shared outcome |
| --- | --- | --- | --- | --- |
| I — Setup and prototype | Point editor, closed spline, basic road mesh and collision. | Basic raycast car, keyboard controls, handling and chase-camera integration. | Repository setup, interface contracts, browser shell, HUD and basic timing integration. | A car drives on a simple generated circuit. |
| II — Custom tracks | Elevation profile, gradient feedback, validation and track data hand-off. | Tune hills/banks, checkpoints, respawns and decide on fallback within the three-day tuning window. | Track library, JSON import/export, sector timing and ghost recording integration. | A user creates, validates and drives a custom track. |
| III — Driving and analysis | Banking, crest checks, barriers and seeded scenery. | Handling refinement, telemetry and reference-lap modelling with the team. | Ghost playback, sector report, integrated tests and optional relay work. | A complete time-trial and performance-feedback loop. |
| IV — Integration and polish | Track visuals and geometry fixes. | Physics stability, car visuals and performance fixes. | Menus, hosting, documentation and demo preparation. | Stable demo, external playtesting and release. |

Stretch goals begin only when the core workstream is stable. Keep tasks small, merge incrementally and use weekly build tags if permitted by the repository maintainers.

## Git and contribution workflow

The official repository belongs to the **MDGSpace-SoC-D-2026** organization. Team members contribute using their own authorized accounts. Repository settings, branch protection and permissions remain under the maintainers' control.

### Initial bootstrap commit

One designated contributor initializes the local clone. Before the first commit, verify the remote and confirm no other contributor has already pushed a branch:

```bat
git remote -v
git status
git ls-remote --heads origin
```

If the repository is genuinely empty, the initial files are ready and the maintainers permit it:

```bat
git add .
git diff --cached --stat
git status
git commit -m "chore: initialize TrackSmith development environment"
git branch -M main
git push -u origin main
```

If `main` already exists, inspect and follow its history instead. If the organization restricts the initial push, ask the maintainer to establish the base branch. Do not force-push or bypass branch rules. After the initial commit, other members clone the repository and run `npm ci`.

### Working branches

Suggested branch names for the initial workstreams:

| Branch | Owner |
| --- | --- |
| `feature/track` | Shashwat |
| `feature/physics` | Suraj |
| `feature/web` | Madhav |

For example, from the initialized repository:

```bat
git switch main
git pull --ff-only origin main
git switch -c feature/web
git push -u origin feature/web
```

Use your own workstream name or a shorter task-specific branch from current `main`. Do not recreate an existing branch; check it out or track it instead. Commit focused changes:

```bat
git status
git diff
git add src/ui
git commit -m "feat: implement initial game menu"
git push
```

To integrate changes from `main` into a clean feature branch:

```bat
git fetch origin
git merge origin/main
```

Resolve conflicts deliberately, rerun tests and push the updated feature branch. Open a pull request targeting `main`, request at least one reviewer and merge only after the required checks and maintainer rules are satisfied. Do not commit another member's incomplete changes or push directly to protected branches.

### Contribution rules

- Use a shared GitHub task board or issues if enabled by the organization.
- Keep `main` in a working state. Review the interface changes that affect other modules before merging.
- Use `npm ci` after pulling dependency changes. Install a new package only after team agreement; commit the manifest and lockfile together.
- Keep code, tests and configuration changes in version control. Do not commit `node_modules`, generated `dist`, personal editor settings, tokens, `.env` files or private user data.
- Use descriptive commits such as `feat: add elevation editor`, `fix: align road collider` or `test: verify lap counting`.
- Store small, appropriately licensed game assets in the repository. Discuss large binary assets and Git LFS with the maintainers before adding them. Record attribution where required.

## Testing and acceptance criteria

### Initial environment smoke tests

The bootstrap should include a minimal browser entry point that renders a rotating Three.js cube, initializes Rapier and reads/writes a test value using IndexedDB. This is a setup check, not the game itself. Add a unit test that creates geometry and verifies a Rapier body falls under gravity.

```bat
npm test
npm run lint
npm run build
```

These commands are meaningful only after their configuration, entry points and tests exist. A successful package import confirms installation but not complete feature correctness.

For backend import verification:

```bat
node --input-type=module -e "import express from 'express'; import {WebSocketServer} from 'ws'; console.log(typeof express, typeof WebSocketServer)"
```

Expected: `function function`. Actual HTTP and WebSocket tests must also be added.

### Test matrix

| Area | Required checks before demo |
| --- | --- |
| Geometry | Closed circular reference track, valid indices, no visible seam, matching road/collider transforms, hills and banking. |
| Validation | Tight turns, steep slopes, invalid spacing, self-overlap, bridge clearance, invalid checkpoints and malformed JSON. |
| Physics | Acceleration, braking, steering at different speeds, suspension, barrier contacts, hills, crests, respawn and assisted-lap marking. |
| Timing | Ordered forward gates, rejected reverse/skipped crossings, independent sector timing and correct best-lap eligibility. |
| Ghost | Sample recording, interpolation, valid-lap selection, replay without collisions. |
| Reference lap | Flat straight/corner cases, bank/grade behaviour, finite outputs and convergence checks. |
| Reports | Correct pace-adjusted sector losses and sensible messages based on telemetry. |
| Storage | Track save/load, JSON round trip, invalid imports, lap/ghost persistence and changed-track handling. |
| UI | Create → Build → Validate → Drive → Review → Save; responsive resizing and clear errors. |
| Server | HTTP serving, WebSocket message validation, pairing, disconnection, expiry and rate limiting (if relay implemented). |
| Phone | HTTPS, Android/iOS permissions, calibration, throttle/brake touch controls and stale-input fail-safe (stretch). |
| Performance | Aim for 60 FPS on a mid-range laptop; measure frame times and simulation stability. |

Use Vitest for game-logic tests, Supertest or Node's built-in test runner for backend tests, fake-indexeddb for storage logic, Playwright for browser flows and manual test drives for handling. The browser tests should run against explicitly configured browser targets; deferring a browser download is not equivalent to passing that target.

### Demo acceptance checklist

- [ ] A user can draw a closed track, modify elevation and build its 3D road.
- [ ] Invalid tracks produce readable errors; the Drive action is blocked only for errors.
- [ ] A car can complete valid timed laps with keyboard controls.
- [ ] Checkpoints, sector times, respawns and best-lap rules work correctly.
- [ ] The best valid lap can be replayed as a ghost.
- [ ] The report identifies the three largest positive pace-adjusted losses, where available.
- [ ] Tracks and lap data can be saved and loaded; JSON import/export is validated.
- [ ] A clean clone installs with `npm ci`; configured tests, lint and build pass.
- [ ] At least five external testers have tried the game; important issues are resolved or documented.
- [ ] Performance has been checked against the 60 FPS target on a mid-range laptop.
- [ ] A working deployment URL, short user guide and approximately two-minute demo video are available.

Phone steering and the practice-track coach are additional acceptance items only if completed; they must not block the core demo.

## Troubleshooting

| Symptom | Checks / action |
| --- | --- |
| `node`, `npm`, `git` or `code` not recognized | Verify installation, executable paths and PATH. Restart VS Code/CMD. |
| Node is an alpha or different version | Install the agreed stable version and verify with `node --version`. |
| PowerShell blocks `npm.ps1` | Use the CMD terminal profile; do not weaken system execution policy unnecessarily. |
| `ENOENT` for `package.json` | Run commands from the cloned repository root. |
| `EBADENGINE` | Check Node version and `engines.node`; use the team-approved version. |
| Missing npm modules / lockfile mismatch | Run `npm ci` from an initialized clone; investigate mismatches before changing the lockfile. |
| npm DNS or connection error | Check the network, VPN/proxy configuration and `npm ping`. Do not disable TLS certificate verification. |
| Playwright download `ECONNRESET` / `ENOTFOUND` | Cancel with `Ctrl+C`, check DNS and use a stable network; retry only the needed browser later. Core development can continue. |
| `cloudflared` not recognized | Verify the executable location, add its containing folder to PATH and reopen the terminal. Optional until phone testing. |
| Port 5173, 3000 or 4173 already in use | Stop the old process or coordinate a port change; do not accidentally test a different project. |
| `/api` or `/ws` connection fails | Check whether Express is running, paths match and the development proxy is configured. |
| WebGL initialization fails | Check `chrome://gpu`, graphics acceleration and official graphics drivers. |
| Rapier initialization fails | Check the compatibility package and await initialization before creating the physics world. |
| Phone motion is unavailable | Check HTTPS, browser support, permissions and calibration; use touch or keyboard fallback. |
| Git push rejected / permission denied | Verify account, remote and organization access; ask maintainers when branch rules restrict the push. |

For reproducible bug reports, include the OS, Node/npm versions, commit or branch, exact command, complete error and steps to reproduce. Remove secrets, tokens and private data from logs before sharing.

## Deployment

The intended delivery is a single HTTPS browser application hosted using a Node.js-compatible service that supports WebSocket upgrades if phone control is included. No deployment provider has been finalized in this README.

1. From a clean checkout, install locked dependencies using `npm ci` (including development dependencies for the build step).
2. Run the configured tests and lint checks.
3. Build using `npm run build`. Verify the generated assets in `dist/` and include both HTML entry points if the phone feature is implemented.
4. Configure Express to serve the built files and, if applicable, the relay on `/ws`. Use the host-provided port in production, with 3000 as the local default.
5. Start the production server using `npm run server`, once implemented. Ensure HTTPS and WSS work through the host's TLS configuration.
6. Verify a complete user flow on the deployed URL and check browser console/network errors, asset paths, mobile permissions and performance.
7. Document the release commit, demo link and known limitations. Keep secret configuration outside Git.

`npm run preview` is useful for local build verification but is not the intended full production server. Quick Tunnels are for temporary testing only. A frontend-only static deployment may support the core keyboard game, but cannot provide the Node.js WebSocket relay by itself.

## Team and references

| Contributor | Programme | Role |
| --- | --- | --- |
| Shashwat Sharma Phukan | Geophysical Technology, IIT Roorkee | Track development and geometry |
| Suraj Kumar | Chemical Sciences, IIT Roorkee | Vehicle physics and dynamics |
| Madhav Gautam | Geophysical Technology, IIT Roorkee | Web, integration and game systems |

Developed under **MDGSpace SoC-D 2026, IIT Roorkee**. Project specifications and four-week milestones are based on the team's TrackSmith proposal. Numerical parameters are initial design values and may change after integration and playtesting.

### Technical documentation

- [Node.js documentation](https://nodejs.org/docs/latest-v24.x/api/)
- [npm ci](https://docs.npmjs.com/cli/commands/npm-ci)
- [Three.js documentation](https://threejs.org/docs/)
- [Rapier JavaScript documentation](https://rapier.rs/docs/user_guides/javascript/getting_started_js/)
- [Vite](https://vite.dev/guide/) and [production builds](https://vite.dev/guide/build)
- [Express](https://expressjs.com/) and [ws](https://github.com/websockets/ws)
- [IndexedDB](https://developer.mozilla.org/en-US/docs/Web/API/IndexedDB_API) and [idb](https://github.com/jakearchibald/idb)
- [Zod](https://zod.dev/), [Chart.js](https://www.chartjs.org/docs/latest/) and [stats.js](https://github.com/mrdoob/stats.js)
- [Vitest](https://vitest.dev/), [Playwright browsers](https://playwright.dev/docs/browsers), [ESLint](https://eslint.org/docs/latest/) and [Prettier](https://prettier.io/docs/)
- [DeviceMotionEvent](https://developer.mozilla.org/en-US/docs/Web/API/DeviceMotionEvent), [Screen Wake Lock API](https://developer.mozilla.org/en-US/docs/Web/API/Screen_Wake_Lock_API) and [WebSocket API](https://developer.mozilla.org/en-US/docs/Web/API/WebSocket)
- [Cloudflare Quick Tunnels](https://developers.cloudflare.com/tunnel/get-started/quick-tunnels/)
- [GitHub collaboration documentation](https://docs.github.com/en/pull-requests)

### Licensing

Project licensing is subject to the official repository's approved license and MDGSpace guidance. Do not infer a license from an automatically generated npm field. Third-party dependencies and assets retain their respective licenses; verify redistribution rights and record necessary attribution before publishing assets.
