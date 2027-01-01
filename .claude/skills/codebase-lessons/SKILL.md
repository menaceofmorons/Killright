---
name: codebase-lessons
description: Curated, reusable lessons about this codebase (build quirks, conventions, gotchas) accumulated across work streams. Preloaded into package agents; read-only for them, curated by the Team Lead.
user-invocable: false
metadata:
  source: codebase-lessons template
---

## Codebase Lessons
**Rules for agents:**
- Apply these when relevant.
- Never edit this file; report new lessons in your handover's Lessons section.

**Rules for the Team Lead (curator):**
- One line per lesson, tagged with the source work stream.
- Keep only reusable, codebase-level lessons; remove superseded or duplicate lines.
- Keep the file under 80 lines.
- This file merges with `merge=union`, so dedupe at release.

### Build & Tooling
- In a worktree, a hook refuses Bash commands that use heredocs or `&&` chains, with or without `git`; run plain single commands and write files with the Write tool (WS-1.2, WS-1.6)
- Without a prior `dotnet restore KillRight/KillRight.sln`, `dotnet test --no-restore` can exit 0 with no output; check the test count, not the exit code (WS-1.2)
- `killright_engine` builds its lib as `cdylib` + `rlib`; the CLI bin links the lib through `rlib`, and CLI integration tests in `tests/` run it via `CARGO_BIN_EXE_killright_engine_cli` (WS-1.3)

### Conventions
- Release notes in `CHANGELOG.md` are short: one line per change, small changes folded into one line, a general Summary; the drafted and the approved 1.0.0-beta.2 entries are in `references/release-notes-examples.md` (T-REL 1.0.0-beta.2)

### Gotchas
- `KillRightDatabase.WriteGate` is static and shared by every instance, so parallel tests can hold it; tests that wait on it need a generous timeout (WS-1.2)
- zKillboard API calls (killmails, statistics, prices, posting, history dumps, R2Z2 feed): the official wiki https://github.com/zKillboard/zKillboard/wiki and its API sub-pages are the source; consult them before implementing or changing any zKill integration, never rely on assumptions (pre-framework)
- The engine dll location is resolved from `CARGO_TARGET_DIR`, falling back to `killright_engine/target` (`EngineTargetDir` in `Killright.UI.csproj`, same rule in `Build-Package.ps1`); never hard-code a cargo output path in a project, script or test (WS-1.1)
- `KillrightEngineRuntime` binds exports through `INativeLibrary.GetExport<T>`; test fakes must return delegates, not function pointers (`GetDelegateForFunctionPointer` hands back the original delegate type) (WS-1.3)
- `Killright.UI.csproj` copies the engine dll from the cargo output for the build configuration (`debug`/`release`); a missing dll fails the build with MSB3030, so build the engine in the matching profile (`--release` for Release) first, including in every fresh worktree before any `dotnet test` (WS-1.3, WS-BU01.3)
- xunit test classes that initialise the real engine share one `[Collection("RealEngine")]` or sit in a collection with `DisableParallelization = true`; the engine runtime is process-wide, so parallel classes fail intermittently (WS-1.4, WS-2.2)
- Group Detection skips pairs whose current identities share a corporation; seeded test pilots need distinct corporation ids (WS-1.4)
- A stub `HttpMessageHandler` that returns synchronously ignores a pre-cancelled token; cancellation tests need a handler that awaits the token (WS-1.5)
- `HttpListener` on `127.0.0.1` runs in tests without admin rights and gives a real HTTP round trip (e.g. decompression checks) (WS-1.5)
- ID-based rules on a pilot use `Pilot.CorporationId`; the `Corporation` object is present only when the name resolved (WS-1.5)
- Tests that call `AppearanceManager.ApplyTheme` or `ApplyNewPilotColor` mutate the shared `Application.Resources`; put them in a serialised collection (`DisableParallelization = true`) and restore merged dictionaries, or theme-brush tests fail intermittently (WS-1.7)
- A new UI test never asserts on `.xaml.cs` source text; put the logic in a testable class and assert its behaviour (WS-1.7)
- A modal startup dialog blocks process-exit integration tests; the test must find and dismiss it (user32 `EnumWindows`) before asserting exit (WS-1.7)
- An unshown WPF window can be laid out in tests by measuring and arranging its content; the custom `TabControl` template has no named content host, so find the row 1 `Border` of its `Grid` (WS-1.8)
- Test seed rows timestamped with SQL `unixepoch()` ignore `ApplicationClock`; take seed times from the application clock (WS-1.Integration)
- A WPF `UserControl` with a fixed Width still takes layout space when empty; collapse it rather than rely on centring (WS-BU01.1)
- In `Killright.UI`, `Style` resolves to the namespace `Killright.UI.Style`; use `System.Windows.Style` in code-behind (WS-BU01.1)
- `KillRightDatabase.Close()` and `SetAsideFiles()` call the process-wide `SqliteConnection.ClearAllPools()`; `Killright.Storage.Tests` therefore runs with assembly-level parallelisation disabled, keep it so (WS-BU01.3)
- `AppearanceManager.ApplyNewPilotColor` composes the tint over `GridRowColor`, which is null until `ApplyTheme` runs; a test that checks the composed colour must apply a theme first (WS-BU01.3)
- `SdeDatasetParser.ParseZip` throws `InvalidDataException` on a dataset with no published ships, so SDE fixtures need ship rows (category 6); to seed an unclassified table, insert with raw SQL into `main.sde_types (type_id, name)` (WS-BU02.1)
- `Strings.Get` returns the key itself when an entry is missing, so a mistyped key shows on screen and raises no error (WS-BU02.1)
- The app's data folder is fixed at `%LOCALAPPDATA%\KillRight`, so a plain run of any build touches it; start a Developer build through `Start-TestBuild.cmd` (`scripts/refresh-test-data.ps1`), and run card tests of an installed build in a second Windows user account (WS-BU02.1, WS-2.1)
- The shown version, the update-check running version and the User-Agent all come from `ClientIdentity.ReadVersion`; only `Packaging/Build-Package.ps1` passes `-p:Version`, so any other build reports `1.0.0` (WS-2.1)
- `Environment.GetFolderPath(LocalApplicationData)` ignores an overridden `LOCALAPPDATA`; to run the built app in a test without touching live data, set `USERPROFILE` on the child process and create `AppData/Local` under it first; Windows caches the path per process, so a UI test that needs its own profile runs through `IsolatedProfile` (WS-2.1, WS-2.3)
- NTFS updates a subfolder's write time in its parent's listing late, so a "folder unchanged" test compares file times only (WS-2.1)
- The scan itself is `Killright.Core/Scan/ScanPipeline`; `ScanCoordinator` only schedules and cancels, so its tests alone do not cover scan order (WS-2.2)
- `ScanTimings`' clock delegate runs as each timing row is recorded, so a test can cancel a scan exactly on a stage boundary (WS-2.2)
- `Killright.Storage` and `Killright.Integration` reference `Killright.Core`, never the reverse; a type Core needs from them moves to Core or Shared (WS-2.2)
- `.cs` files are `eol=lf`; a scripted edit that inserts `\r\n` leaves mixed line endings in the working copy (WS-2.2)
- `KillrightEngineRuntime.IsAvailable` stays true after `Dispose`; a later call returns the `missing_runtime` fallback, so assert disposal on the result of a call (WS-2.2)
- A collapsed `TabItem`'s XAML content is still constructed with its window, so hiding a tab does not stop its control's constructor work; create the content in code only when it is needed (WS-2.3)
- `Packaging/Build-Package.ps1` wipes `Packaging/out` first; to exercise an output check, place the test file in a copied input such as `Docs/images`, then remove it (WS-2.3)
- A call to an interface declared in the same assembly compiles to a method definition, not a member reference; a metadata-based "no calls" architecture test needs its positive control in another assembly (WS-2.3)
- A UI test that needs a constructed `MainWindow`, menu modal or Info Sheet uses `UiTestHost.Run` in the `SharedApplicationResources` collection; send shortcuts with `UiTestHost.Press`, and simulate a scan with `_scanPipeline.ApplyRows` and a `ScanContext` (WS-2.3)
- WPF `PreviewMouseRightButtonUp` and `PreviewMouseLeftButtonDown` are direct events; a test raises `PreviewMouseUpEvent` or `PreviewMouseDownEvent` instead (WS-2.3)
- Links inside `Docs/User-Guide.md` may target `## ` headings only; the anchor test fails a link to a `### ` heading (WS-2.4)
- Copying any line of 3 to 37 name-like characters starts a scan, so a capture or test step that needs the grid left alone has the text typed, not copied (WS-2.4)
- `Run.Text` binds two-way by default; binding it to a property with a private or no setter needs `Mode=OneWay` (WS-2.4)
- `UnobservedTaskFault_IsWrittenToTheRecorder` relies on the finalizer running within about a second, so it can fail once in a full UI run; rerun before reading it as a regression (WS-2.4)
