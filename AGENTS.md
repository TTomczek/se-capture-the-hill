# Project guidance

## Player wiki

- Keep `docs/wiki/` accurate for implemented player-facing mechanics, commands, bonuses, events, LCD scripts, and operator setup.
- Update the relevant wiki pages in the same change when those behaviors or their configuration change. Keep the landing page links current, and distinguish inactive or unsupported effects from working behavior.

## Project constraints

- This is a Space Engineers mod. Keep mod code compatible with .NET Framework 4.8 and C# 6 unless the project targets are deliberately upgraded.
- Use the official Space Engineers API. Documentation for it is available here: https://keensoftwarehouse.github.io/SpaceEngineersModAPI/
- Keep server and client responsibilities explicit: the server owns authoritative gameplay state and validates client requests; client code handles player input and presentation.
- Organize additions around cohesive features and the existing domain structure. Add focused abstractions when they improve testability or separate changing behavior; avoid speculative frameworks and unnecessary indirection.
- Treat save data, configuration, and client/server messages as compatibility boundaries. Preserve existing formats where practical; introduce deliberate migrations or coordinated protocol changes when compatibility must change.

## Space Engineers API boundaries

- Keep direct Space Engineers API access, including `MyAPIGateway`, and raw game-owned objects in game-managed entry points such as `CaptureBaseGameLogic`, `CthServerSession`, and `CthClientSession`, or in focused adapters such as `GameApiGateway`, `GameDefinitionManager`, and classes under `mappings\models`.
- Classes under `mappings\models` are an approved adapter boundary: they may map or wrap game API types and retain API-backed callbacks. Services may consume their `Cth*` contracts, including API-facing members, but must not call `MyAPIGateway` directly or take raw game objects as dependencies.
- Allowed: a managed entry point or adapter reads game state and passes a `Cth*` model to a service. Disallowed: a service calls `MyAPIGateway` or accepts a raw game object to perform game API work.
- Apply this boundary to new code and to existing code changed as part of a related task.

## Logging and player communication

- Use the mod logging abstraction (`CthLogger`/`ICthLogger`) for actionable logs. Log meaningful lifecycle, command, gameplay, persistence, and messaging actions and outcomes.
- Choose levels consistently: `Debug` for routine or high-frequency diagnostics, `Info` for meaningful lifecycle/gameplay transitions, `Warning` for recoverable or unexpected conditions, and `Error` for failures.
- Include useful context and exception details when handling failures. Do not silently swallow errors or report success after a failed operation. Avoid repetitive per-tick `Info` logs.
- Notify players about relevant gameplay events through the appropriate player, faction, or public audience. Keep internal diagnostics in logs, not player-facing messages; use the existing typed client/server messaging path and keep both sides coordinated.

## Session lifecycle and performance

- Pair every event subscription, secure-message registration, and other session-owned resource with cleanup during unload. Make initialization and cleanup safe when setup is partial or repeated.
- Keep simulation update paths inexpensive. Schedule expensive scans, persistence, and other infrequent work deliberately; avoid unnecessary repeated allocations and verbose high-frequency logging.

## Tests and validation

- Every new feature and behavior change must have unit tests for its behaviors, including important boundary and failure cases. Do not leave empty, placeholder, or pending tests in place of coverage.
- Use MSTest and the existing Moq-based patterns. Keep Space Engineers API access at testable boundaries; isolate or wrap game API dependencies where practical, and document any behavior that truly requires an in-game check.
- Give each test a descriptive behavior-focused name, such as `CaptureBase_WhenContested_DoesNotChangeOwner`. Add a concise comment describing the tested scenario and expected behavior, and use clear Arrange/Act/Assert sections where they help readability.
- Tests run with method-level parallelization. Tests that change shared static state, including `MyAPIGateway` services or `CthLogger.CthLoggerInstance`, must restore that state and prevent concurrent interference; serialize such tests when they cannot be safely isolated.
- Run the relevant tests and build the solution when feasible (`dotnet test CaptureTheHill.sln` and `dotnet build CaptureTheHill.sln`). If required Space Engineers/MDK tooling or a game runtime is unavailable, state that validation limitation explicitly.