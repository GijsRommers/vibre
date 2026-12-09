# Build and install vibre

Install a .NET 10 SDK to build and test from source. `global.json` selects the SDK feature band.

```sh
make build
make test
```

On Linux and macOS, `make publish` stages a self-contained server under `artifacts/stage/<runtime>/server`. `make install` installs the complete server under `~/.local/lib/vibe-re/server` and links `vibe-re-server` into `~/.local/bin`. Installation stops the running server so it can be restarted with the new files.

On Windows, publish and run the complete server directory from PowerShell.

```powershell
dotnet publish VibeRe.Server -c Release -r win-x64 --self-contained -o artifacts/server
.\artifacts\server\vibe-re-server.exe
```

Published servers read `appsettings.json` from the directory containing the executable. Use `ASPNETCORE_CONTENTROOT` to point to a separate settings directory. Environment variables and command-line options can override JSON settings. `ASPNETCORE_URLS` sets the listener, and `ConnectionStrings__VibeRe` selects the SQLite database. Create the parent directory before using a custom database path.

For remote access, configure direct HTTPS or the Tailscale Serve setup described in the README. Keep the database outside the published directory during upgrades. Existing databases retain their device sessions and older provider records.

## Publish the desktop client

```sh
dotnet publish VibeRe.Desktop -c Release -r linux-x64 --self-contained -o artifacts/desktop
```

Use the runtime identifier for your platform. Keep the published desktop files and their bundled `server` directory together. The native clients store their server list in a local SQLite database. The desktop database defaults to `~/.vibe-re/client.db`, and the mobile database lives in the app's data directory.
