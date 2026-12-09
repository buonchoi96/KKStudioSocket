
# KKStudioSocket Project Information

- `README.md` contains English documentation for users, `README.ja.md` contains Japanese documentation for users. When updating either file, simultaneously update both language versions.
- Developer information should be documented in `CONTRIBUTING.md`.
- Model design and API specifications are documented in `MODELS.md`.
- After making code changes, run builds to ensure there are no issues.
- Write code comments in English.
- Write commit messages in the format: {emoji English commit message}.
- Always append commit message: "Co-authored-by: Codex <codex@openai.com>"
- At the end of each goal turn, stage tracked and non-ignored untracked project changes, review for secrets/private artifacts, commit, and push the latest patch to the fork origin/main. Never force-push; preserve the checkpoint and report any push failure.

## Build Instructions

### Building from WSL (Recommended)

Since Claude is running from WSL, remember that you need to use powershell.exe for various build commands.

```bash
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" [target] [configuration]
```

### Build Targets
- `build` (default) - Build with specified configuration
- `rebuild` - Clean + restore + build
- `all` - Build both Debug and Release
- `clean` - Clean build artifacts
- `restore` - Restore NuGet packages
- `deploy` - Auto-deploy to game directory
- `help` - Show help

### Configurations
- `Release` (default) - Release build
- `Debug` - Debug build

### Usage Examples
```bash
# Basic Release build
powershell.exe -ExecutionPolicy Bypass -File "build.ps1"

# Debug build
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" build Debug

# Full rebuild
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" rebuild

# Auto-deploy to game directory
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" deploy
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" deploy Release kk
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" deploy Release kks
```

### Deploy Command Details
- Auto-detect game installation directory from registry
- Deploy DLL to `[GameDirectory]\BepInEx\plugins\`
- Automatically backup existing files as `.backup`
- Error handling (game not found, BepInEx not installed, etc.)

## Project Structure
- `src/KKStudioSocket.Core/` - Shared code (shared project)
- `src/KKStudioSocket.KK/` - KK-specific project (.NET Framework 3.5)
- `src/KKStudioSocket.KKS/` - KKS-specific project (.NET Framework 4.6)
- `bin/` - Build output directory

## Build Artifacts
- `KK_KKStudioSocket.dll` - For Koikatsu (KK) (~57KB)
- `KKS_KKStudioSocket.dll` - For Koikatsu Sunshine (KKS) (~57KB)

## Development Environment
- Visual Studio 2019/2022
- BepInEx dependency packages (auto-retrieved from custom NuGet feed)

## Dependencies

### Framework
- **BepInEx** 5.4.22 - MOD framework
- **IllusionModdingAPI**
  - KKAPI 1.38.0 (for KK)
  - KKSAPI 1.38.0 (for KKS)
- **Harmony** 2.9.0 - Runtime patching

### External Libraries
- **WebSocketSharp** 1.0.3-rc11
  - WebSocket communication implementation
  - .NET Framework 3.5/4.6 compatible
  - Server functionality, client connection management
- **Newtonsoft.Json** 13.0.3
  - JSON serialization/deserialization
  - Command processing, response generation
  - .NET Framework 3.5/4.6 compatible

## Features

### WebSocket Server
- Port: 8765 (default, configurable)
- Endpoint: `/ws`
- Connection URL: `ws://127.0.0.1:8765/ws`
- Client connection/disconnection logging
- Error handling

### Command Processing
- **Ping-Pong Communication** - Connection verification
- **Transform Operations** - Studio item control
- Command type detection system
- Safe processing on main thread

## Testing

### Build Testing
```bash
# Package restore and build
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" restore
powershell.exe -ExecutionPolicy Bypass -File "build.ps1" build Release
```

### Agent E2E
- Single-agent workflow only: one agent owns research, implementation, build/deploy, runtime verification, documentation and checkpoint reporting. Do not spawn sub-agents, delegate tasks to other agent sessions, or run concurrent agent sessions for this workspace.
- Run E2E runners sequentially. Verify the previous runner and its child processes are terminal and cleanup is complete before starting another runner or changing the shared runtime. If a previously launched external runner is still active, do not interrupt it or start another; report the blocker and verify completion before proceeding. No cross-session scheduling is required.
- At the start of each turn, run `git status --short` and read the latest verified checkpoint and relevant historical reports in `docs/agent-reports/`. Maintain a concise progress report with changed files, test results, evidence and blockers; preserve existing work and evidence.
- Build and deploy the latest DLL to the target game (KK or KKS) before runtime testing.
- Launch the target Studio executable and wait until loading completes and the WebSocket server responds to a ping.
- Prefer Python-based WebSocket tests using `notebooks/` as references. Use `@Windows-MCP` for UI-dependent operations, visual verification, and fallback.
- Use bounded timeouts and retries. On failure, inspect WebSocket responses and BepInEx logs, fix the root cause, and rerun affected tests.
- Verify actual runtime behavior against expected results. A successful build or API response alone does not constitute an E2E pass.
- Reuse Studio across E2E tests while deployed binaries and startup configuration remain unchanged; reset and verify test-owned state between tests. Restart only for startup changes, failed isolation, unhealthy runtime, or restart-persistence tests. Close only agent-owned processes when the E2E session ends or recovery fails.

## Troubleshooting

### Build Errors
- **WebSocketSharp not found**: Restore NuGet packages with `restore` command
- **Newtonsoft.Json error**: Version 13.0.3 required
- **.NET Framework version error**: Check difference between KK(3.5) and KKS(4.6)

### Runtime Errors
- **Port in use**: Change port number or terminate other applications
- **JSON parsing error**: Verify command format
- **BepInEx logs**: Check `LogOutput.log` for error details
