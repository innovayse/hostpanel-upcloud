# The plugin

> **Required:** every member documented, every block braced, every change tested.
> [documentation.md](documentation.md) · [code-style.md](code-style.md) · [testing.md](testing.md)

This repository holds one Hostpanel provisioning plugin for UpCloud virtual servers, published by Innovayse. The plugin
contract is the `Hostpanel.Sdk` NuGet package, pinned to one released version in `Directory.Packages.props`. Move the pin
deliberately, with a `CHANGELOG.md` entry.

## Layout

```
src/Innovayse.Hostpanel.Plugins.UpCloud/
  plugin.json                  the manifest the host reads
  Domain/                      pure rules and value types: names, zones, plans, labels, state words, error classification, results
    Enums/                     the enums, with explicit values
    Exceptions/                the one exception for an answer that leaves the outcome unknown
  Application/                 the entry point (UpCloudProvisioningProvider) and the behaviour it orchestrates
    Interfaces/                ports: the calls the plugin makes to the platform, as IUpCloudApi
  Infrastructure/              everything that touches the outside world
    Configuration/             the endpoint and credentials, paths, query words, operation labels, polling and read limits
    Dtos/                      the platform's JSON shapes (the Wire records), mapped to Domain types before they leave
    Storage/                   the suspended and rebuilding marks of a server in the host's plugin store
tests/Innovayse.Hostpanel.Plugins.UpCloud.Tests/   mirrors src/, plus Architecture/ and Support/
```

Dependencies point inward only: Infrastructure may use Application and Domain, Application may use Domain, Domain uses
nothing of ours. The entry point is the one Application class allowed to build the Infrastructure client, because the host
creates the plugin and the plugin has to compose itself. `Architecture/LayerDependencyTests` enforces this.

## The manifest (`plugin.json`)

- `id` is `upcloud`: lower case, never changed after release.
- `author` is `Innovayse`. `type` is `Provisioning`. `capabilities` lists `virtualServer`, `virtualServerList` and `virtualServerConsole`,
  the interfaces the provider implements; a capability is declared only when it is implemented, and snapshots, backups
  and firewall are not (a regression test says so). `minHostVersion` is 0.12.0, the first host that ships SDK
  3.19.0 (SDK 3.19.0 / host 0.12.0), which shows the endpoint form of the console. `serverModules` lists `upcloud`.
- `entryPoint` is the full name of the provider class and must be updated if the class moves.
- `version` equals `<Version>` in the project file and the release tag, without the `v`.

## What a plugin may and may not do

- **Never carry the host's assemblies.** The SDK is referenced with `ExcludeAssets="runtime"`. The package holds exactly
  the plugin assembly, `plugin.json`, `CHANGELOG.md`, `assets/icon.svg` (the icon the manifest names) and the
  `screenshots/` images before signing.
- **Reach the platform only through `IPanelTransport`.** The plugin never creates its own `HttpClient`.
- **Credentials go only to the API's own host and port**, `api.upcloud.com` on 443, over HTTPS. A server record that names
  another host or port, or is saved without SSL, gets no endpoint. An answer that finally came from another address, and a
  redirect, are thrown.
- **Credentials are the server record's secrets**, which the host stores encrypted: an API token (bearer, preferred) or an
  API sub account user name and password (HTTP Basic). They are never logged, never put in an address, an exception
  message or a result.
- **A transport fault is wrapped, never passed on.** Every unknown outcome is an `UpCloudApiException` with a kind
  (`RateLimited`, `ServerError`, `Unreachable`, `TimedOut`, `Unsettled`, `Unexpected`) and no inner exception.
- **A refusal is decided from the HTTP status and the `error_code` of the error body only**, never from
  `error_message`, which is not even read. A body without a well formed code is not UpCloud's and is thrown.
- **JSON is read exactly**: plain `JsonSerializerOptions`, member names pinned by `JsonPropertyName`. The counts UpCloud
  sends as text (`core_number`, `memory_amount` of a server) are read as text and parsed in `UpCloudWireMapper` only.
- **Time is the injected `TimeProvider`**: the deadline of a call, the pause between two reads and the total time of a wait
  (90 seconds, reads included).
- **The root password is returned once.** UpCloud returns it only in the answer of the create, so a create is never waited
  for and a repeated create answers `AlreadyApplied` with `PasswordUnknown` set.
- **Refusals, missing servers and unsupported operations are outcomes**, never exceptions. Throw only when the result is
  unknown, so the host retries and the service stays pending.
- **Every operation is idempotent**, as the SDK contract states. A create is keyed on the `hostpanel_service` label, which is
  written once at creation.
- **UpCloud bills a server and its storages until they are deleted**, so terminate stops the server and deletes it with
  `storages=1` and `backups=delete`, and a missing server is recognised only from the platform's own `404` with a code
  ending in `_NOT_FOUND`.
- **No external product names, internal system names or real server data** in code, comments, fixtures or documentation.

## Signing and release

An uploaded package carries a detached Ed25519 signature, `plugin.sig`, at its root, made by the release workflow in the
protected `release` environment. The private key never enters this repository.

1. Bump `<Version>` in the project file, `version` in `plugin.json`, and add a `CHANGELOG.md` section headed `## [X.Y.Z]`
   with at least 10 characters of notes.
2. Merge to `main`; `ci.yml` must be green.
3. Push the tag `vX.Y.Z`. `release.yml` verifies the versions, builds and tests, then stops at the `release` environment,
   signs the package and uploads it to the plugin marketplace.
