# vibre

vibre includes a .NET server, an Avalonia desktop client, and a .NET MAUI client for Android and iOS. The clients save server addresses and use the public readiness endpoint to check the selected server.

## Run locally

```sh
dotnet run --project VibeRe.Server
curl --fail http://localhost:5067/.well-known/vibe-re/server
```

The readiness response identifies protocol version `3` and transport `http`. The server binds to `http://localhost:5067` by default. See [Build and install vibre](docs/installation.md) for a standalone installation.

## Native clients

```sh
dotnet run --project VibeRe.Desktop
```

In **Manage servers**, add or edit a server address. The desktop client can start a local server. On a phone, use a reachable HTTPS address such as the server's Tailscale Serve address.

Build the MAUI client with an Android SDK and the `maui-android` workload. For the iOS target, use macOS with Xcode and the `maui` workload.

```sh
dotnet build VibeRe.Mobile -f net10.0-android
dotnet build VibeRe.Mobile -f net10.0-ios
```

## Device access

Direct loopback requests have administrator access by default. Set `Server__AccessToken` to require an administrator bearer token. Device approval, listing, and revocation also require a direct loopback connection.

Remote clients use HTTPS. Obtain an antiforgery token and its cookie from `GET /api/access/csrf`, then send both with each state-changing request. Send the token in the `X-CSRF-TOKEN` header. Start pairing with `POST /api/access/pairings`, approve the returned code locally with `POST /api/access/pairings/approve`, then redeem the pairing ID and secret on the original device. `POST /api/access/pairings/redeem` sets a host-only HttpOnly cookie. Native clients use `/api/access/pairings/redeem-native` to obtain a bearer token. Pairing codes expire after five minutes. Approved device sessions expire after 30 days or on revocation.

Clients can check their session with `GET /api/access/status` and revoke it with `POST /api/access/disconnect`. The database defaults to `~/.vibe-re/vibe-re.db`. Set `ConnectionStrings__VibeRe` to use a different SQLite database.

### Tailscale Serve

Configure the server with the exact HTTPS tailnet origin and a loopback listener. Run Tailscale Serve separately on the same machine.

```sh
Server__TailscaleOrigin=https://my-pc.example-tailnet.ts.net \
  ASPNETCORE_URLS=http://127.0.0.1:5067 dotnet run --project VibeRe.Server --no-launch-profile

tailscale serve --bg http://127.0.0.1:5067
```

Pair remote devices through the HTTPS address. Approve them through the server’s direct loopback address. vibre checks the configured origin and accepts Serve headers from loopback only.

## Validation

```sh
dotnet build vibe-re.sln -c Release
dotnet test vibe-re.sln -c Release
```
