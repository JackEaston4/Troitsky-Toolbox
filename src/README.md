# Troitsky Toolbox Source Code

Proof of Concept for the riskiest feature in the Development Plan: storing an uploaded STEP
bridge model, showing it in 3D in the browser, and extracting basic measurements from it
(SRS S.5 Phase 1: NFR-WS-1, NFR-MA-1, FR-MA-1, FR-MA-2, FR-MA-3, plus FR-KR-1/2 and FR-MA-4
(partial) storage pulled forward from Rev0).

## Run it

Requires the .NET 10 SDK.

Optional: copy some `.stp`/`.step` files into `src/sample_step_files/` so the model list isn't
empty on start. The folder comes with the repo, but its contents are gitignored, so sample
files stay on your machine.

```sh
cd src
dotnet run --project TroitskyToolbox.Web --launch-profile http
```

Open <http://localhost:5285>. The left pane (**Models**) lists everything already stored;
click **Upload File** to add a `.stp`/`.step` file, or click an existing row to view it.

## Where files are stored

Storage is **in memory only** for the POC (persistence is out of scope). Uploads are validated,
then kept in the running app as one `StoredModel` record each (file bytes, file name, SHA-256,
upload time, and the parsed `StepInspection` metadata). Nothing is written to disk, so
uploaded models are gone when the app stops.

On every start, every `.stp`/`.step` file in `sample_step_files/` that isn't already stored
(by SHA-256) is synced into storage automatically, so sample files show up without a manual
upload. The **refresh** icon button next to Upload in the explorer header reruns the same sync
on demand. **To reset the library**, restart the app. Everything in `sample_step_files/` except
`.gitkeep` is gitignored, so each machine needs its own sample files.

## Folders

| Path | Contents |
|---|---|
| [TroitskyToolbox.slnx](TroitskyToolbox.slnx) | Solution file: `ModelAnalysis`, `Storage`, `Web` |
| [TroitskyToolbox.ModelAnalysis/](TroitskyToolbox.ModelAnalysis/) | Server-side STEP module, no web or storage dependencies. `StepParser.cs` reads ISO 10303-21 files. `StepTypes.cs` defines `StepInspection`/`StepError`. `IModelImport`/`ModelImport.cs` (**M7**): extension, size-limit and timeout checks and the member-facing rejection message. `IStepParser`/`StepParserService.cs` (**M18**): header check, parse, geometry check, and metadata (product name, units, density, face/solid counts). `StepUnits.cs` resolves units and stored material density. |
| [TroitskyToolbox.Storage/](TroitskyToolbox.Storage/) | In-memory model library (**M8**). `IModelLibrary`/`ModelLibrary.cs`: list, get, upload (validate through M7, skip duplicates by SHA-256) and `RefreshAsync`, which imports the sample folder at startup and on demand. `StoredModel.cs`: one stored model, including its file bytes. `UploadResult.cs`: an upload's outcome (`Success`/`Failure`). `RefreshResult.cs`/`RefreshFailure.cs`: the sample import's totals and failed files. |
| [TroitskyToolbox.Web/](TroitskyToolbox.Web/) | Blazor Web App (interactive server) (**M2**) |
| `TroitskyToolbox.Web/Endpoints/ModelEndpoints.cs` | `POST /api/models`, `GET /api/models`, `GET /api/models/{id}/content` |
| `TroitskyToolbox.Web/Components/Pages/ModelViewer.razor` | The page at `/`; holds only the selected model id and the latest viewer result |
| `TroitskyToolbox.Web/Components/ModelExplorer.razor` | VS Code–style flat file list + upload + refresh (**M8**, **#353**) |
| `TroitskyToolbox.Web/Components/Viewer3D.razor` | 3D viewer pane: header, axis/Iso toolbar, display toggles, status line (**M20**, **#351**) |
| `TroitskyToolbox.Web/Components/ModelSummaryPanel.razor` | Trimmed metrics panel: dimensions, volume, surface area, editable density and mass (**#352**) |
| `TroitskyToolbox.Web/wwwroot/js/stepViewer.js` | Tessellates with occt-import-js, renders with three.js; `loadModel`/`clear`/`snapView`/`setView`/`dispose` (**M20**) |
| `TroitskyToolbox.Web/wwwroot/js/stepMeasure.js` | Mesh measurements: bounding box, volume, surface area, centroid, closed check |
| `TroitskyToolbox.Web/wwwroot/js/modelUpload.js` | XHR upload with progress, used by `ModelExplorer.razor` (**#353**) |
| `TroitskyToolbox.Web/wwwroot/lib/` | Vendored, pinned libraries: occt-import-js 0.0.23 (LGPL-2.1) and three.js 0.170.0 (MIT) |
| [sample_step_files/](sample_step_files/) | Drop sample models here (contents gitignored; only `.gitkeep` is committed). Synced into storage on every start and via the explorer's refresh button |

## HTTP API

| Call | Purpose | Status codes |
|---|---|---|
| `POST /api/models?name=<file name>` (raw body) | Upload, validate and store | 201 Created (new) / 200 OK (duplicate by SHA-256) / 415 wrong extension / 413 too large / 408 timeout / 400 not STEP, malformed or no geometry |
| `GET /api/models` | List stored models (id, file name, size, upload time); also used for `curl` debugging | 200 |
| `GET /api/models/{id}/content[?download=1]` | Bytes for the browser viewer; `?download=1` adds `Content-Disposition: attachment` with the original file name | 200 / 404 unknown id |

## How a model is uploaded and loaded

1. The browser streams the chosen file to `POST /api/models?name=...` with `modelUpload.js`
   (XHR, for upload progress). The server reads it into memory, validates it through
   `IModelImport`/`IStepParser` **before** storing it, and adds it to the library only if it
   passes. A file whose SHA-256 already matches a stored model is reported as already stored
   rather than stored twice. Rejected files get a message explaining why.
2. `ModelExplorer` reloads the list from `IModelLibrary` (called directly — the page is
   interactive-server, so only file bytes cross HTTP, never the Blazor circuit) and selects the
   new file.
3. `Viewer3D` loads the model's bytes from `GET /api/models/{id}/content` and tessellates them
   with occt-import-js (Open CASCADE compiled to WebAssembly) in the browser. The output is in
   millimetres.
4. `stepMeasure.js` measures the mesh (dimensions, volume, surface area, closed check), and
   `stepViewer.js` shows it with three.js: orbit controls, a bounding box, a grid with a
   labelled cell size, and a labelled bottom-left X/Y/Z axis indicator.

Measurements come from the mesh because the curved faces of real models (cylinders, cones,
B-splines) can't be measured from B-rep vertices alone. On `chassis.stp`, refining the
tessellation changes the volume by 0.04 %.

## Settings

In the `ModelAnalysis` section of `appsettings.json`:

| Setting | Default | Purpose |
|---|---|---|
| `MaxUploadBytes` | 50 MB (52428800) | Upload size cap, enforced by Kestrel and again by `ModelImport` |
| `TimeoutSeconds` | 120 | Processing timeout before a 408 (SR-MA-3's `MA_TIMEOUT`) |
| `SampleFolder` | `../sample_step_files` | Imported into the library on every start and by the refresh button |

## Viewer controls

The toolbar overlaid on the 3D view has six axis-snap buttons (**+X −X +Y −Y +Z −Z**) plus
**Iso**. Each button names the direction **the camera looks in** — "+Z" moves the camera to
the −Z side, looking along +Z — and animates the camera over about 300 ms to frame the model
from that direction. Screen "up" is +Y for the X/Z views (matching the grid's XZ plane) and
switches to +Z for the ±Y views, so the orbit controls don't flip when the camera looks exactly
along their up axis. Icon toggles next to the axis grid turn the bounding box, edges and grid
on or off. A labelled X/Y/Z triad in the viewer's bottom-left corner rotates with the camera so
the current orientation is always clear.

## Proof of Concept findings

- **IxMilia.Step (SRS P.5) is not published on NuGet.org**, so it can't be added as a normal
  package. The server uses a small in-house Part 21 reader instead (`StepParser.cs`), which is
  enough for validation and metadata. Geometry is handled by Open CASCADE through
  occt-import-js.
- `chassis.stp` (Inventor 2026, 135 KB, 92 faces) loads in 1.83 s on the first load of a session
  (including the occt WASM kernel) and 0.32 s after that, well under the 30 s MAX_MODEL_LOAD_TIME
  (local run, 24 Nov 2026). `stepViewer.js` reports the kernel wait separately (`kernelMs`) so it
  isn't hidden inside the per-model total. Its dimensions measure 60.00 × 22.00 × 215.00 mm, matching
  the model's envelope, within the 0.5 mm DIMENSION_TOLERANCE.
- **50 MB upload limit**: `IModelImport`/`StepParserService` reads the whole file into a
  `byte[]` and then a `string` to parse it; a 25 MB file measured about 0.95 s and **~860 MB**
  of server RAM doing that. The browser-side occt-import-js WASM module has its own ~2 GiB
  memory cap. Both point the same way: 50 MB is a safe POC ceiling, not a scalable one. The
  upgrade path is a streaming/SAX-style STEP parser on the server and/or converting to a mesh
  server-side instead of re-parsing the whole file in the browser.
- **Deliberate deviations from MG/MIS, for the POC only:**
  - No persistence (M16): models are kept in memory, not in SQL Server (SRS P.5), and are lost
    on restart. Storage sits behind `IModelLibrary`, so a database-backed version can replace
    `ModelLibrary` later.
  - Measurements (dimensions, volume, surface area) are computed in the browser from the
    tessellated mesh, not extracted server-side by M7/M18 as the MG describes.
  - No Broker (M3), no Search (M17), no Authorization (M4)/login/roles/teams: uploads are not
    scoped to a team or user (FR-MA-4 is only partially implemented; FR-AC-6 team isolation is
    out of scope for the POC).
