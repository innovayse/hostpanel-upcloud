# Hostpanel UpCloud plugin

[Hostpanel](https://github.com/innovayse/hostpanel) |
[Documentation](https://hostpanel.innovayse.com/docs/)

A virtual server plugin for [Hostpanel](https://github.com/innovayse/hostpanel) that runs servers on UpCloud. It is owned
and published by Innovayse. It is an external plugin: a separate .NET class library that references only the published
`Hostpanel.Sdk` package and implements `IVirtualServerPlugin` and `IVirtualServerListPlugin`. It is not part of the host.

- Plugin id: `upcloud`, type `Provisioning`, capabilities `virtualServer`, `virtualServerList`, `virtualServerConsole`, `virtualServerLocations`,
  `virtualServerPowerOff` and `virtualServerSshKeyRequired`, server module
  `upcloud`, minimum host version 0.12.0, manifest version 2.
- SDK: `Hostpanel.Sdk` **3.19.0** from nuget.org, pinned in `Directory.Packages.props`.
- Target: `net8.0`.
- License: proprietary, all rights reserved by Innovayse (see `LICENSE`).

> **Tested against a real UpCloud account: no.** Every test runs against a fake written from the UpCloud API 1.3
> documentation (https://developers.upcloud.com/1.3/). See "Assumptions to verify against a real account" before the first
> release.

## What it does

One plugin instance serves every UpCloud account. The host sends the server record with each call and the plugin keeps no
state. The provisioning reference of a virtual server is its UpCloud UUID. A plan is an UpCloud plan name (for example
`1xCPU-2GB`), an image is the UUID of an UpCloud template storage.

| Host operation | UpCloud API 1.3 call | Notes |
|---|---|---|
| Plans | `GET /1.3/plan` | Each plan once. Plans without a disk (`storage_size` 0, such as the GPU plans) are left out, because a server is created by cloning a template to the plan's disk. |
| Images | `GET /1.3/storage/template` | The storages of type `template` that are `online`, each once, the UUID as the id. |
| Locations | `GET /1.3/zone` | Not a catalogue of the host (the plugin does not implement `IVirtualServerLocationPlugin`): the zone comes from the `zone` setting or the `zone` product option and is checked against this list before a create. |
| Create | `GET /1.3/server?label=hostpanel_service=<id>`, `GET /1.3/zone`, `GET /1.3/plan`, `GET /1.3/storage/template`, `POST /1.3/server` | Keyed on the label `hostpanel_service` = service id, checked by the plugin as well as by the filter. A server that carries it is the earlier attempt: `AlreadyApplied` with its reference, no password and `PasswordUnknown`. Otherwise the zone, plan and template are checked (`Other`, `PackageUnknown`, `ImageUnknown`), and the template is cloned to the plan's disk size and tier. `password_delivery` is `none`, so the generated root password comes back in the answer only. The create is not waited for: its answer is the only copy of the password, and the address is already in it. |
| Start | `POST /1.3/server/{uuid}/start` | A started server is `AlreadyApplied`; a suspended one is refused with `AccessDenied`. Waits until `started`. |
| Stop (power off) | `POST /1.3/server/{uuid}/stop` | A soft stop with a 60 second timeout, then waits up to 90 seconds for `stopped`; `Pending` when not yet. A stopped server is `AlreadyApplied`. |
| Reboot | `POST /1.3/server/{uuid}/restart` | A soft stop of 60 seconds with `timeout_action` `destroy`, so the restart always happens. A stopped server is refused (`Other`). |
| Suspend, unsuspend | plugin store, `stop` | Suspend sets the suspended mark, then stops the server. Start, reboot and plan change are refused with `AccessDenied` while the mark is set. Unsuspend clears the mark and does not start the server. |
| Terminate | `POST .../stop` (`hard`), `DELETE /1.3/server/{uuid}?storages=1&backups=delete` | UpCloud deletes only a stopped server and bills its storages until they are gone, so the power is cut first and the storages and their backups go with the server. A server the platform answers `SERVER_NOT_FOUND` for is `AlreadyApplied`. |
| Change plan | `GET /1.3/plan`, `PUT /1.3/server/{uuid}` | Changes cores and memory; the disk keeps its size. UpCloud lowers cores or memory of a stopped server only, so a smaller plan for a running server is refused (`Other`). Waits until the server shows the plan; `Pending` when not yet. |
| Usage | `GET /1.3/server/{uuid}` | Power state, memory and the size of the disks, in bytes. |
| Console | `GET /1.3/server/{uuid}`, `PUT /1.3/server/{uuid}` | The VNC remote access (`remote_access_host`, `_port`, `_password`) as the endpoint form of the SDK console, no expiry. When it is off, it is turned on with `remote_access_enabled` `yes` and a generated 8 character password; no stop is needed. A suspended server is refused with `AccessDenied`. |
| Rebuild | `GET /1.3/storage/template`, `POST .../stop` (`hard`), `POST /1.3/server/{uuid}/rebuild` | Needs `SshPublicKey` (otherwise `Other`) and a server with exactly one disk (otherwise `Other`: the plugin never guesses which disk to wipe). The image must be an online public template (`ImageUnknown`). A running server is stopped hard, then the rebuild is sent with `clone_source` = template, `detach_disk` = the disk, `delete_detached_disk` `yes` (a storage is billed until deleted), `password_delivery` `none` and `login_user` `root` with `create_password` `no` and `ssh_keys.ssh_key` = the key. Answers `Succeeded` with no generated password once the platform accepted it (`202`, server in `maintenance`, back to `stopped` when done; the plugin does not start it). `RootPassword` is not applied, see "Vendor limits". A suspended server is refused with `AccessDenied`. |
| Reset root password | none | `NotSupported` for a known server, see "Vendor limits". |
| List servers | `GET /1.3/server?limit=100&offset=n` | The cursor is the next offset. |
| Test connection | `GET /1.3/account` | Never throws for a platform that cannot be reached. UpCloud reports no version. |

All calls go through the host's `IPanelTransport`; the plugin never creates its own `HttpClient`.

### Fail closed

A refusal is decided from the HTTP status and the `error_code` of the error body only; `error_message` is never read.
Only these answers are outcomes: `404` with a code ending in `_NOT_FOUND`; `401` with a code, or `403` with a code ending in
`_FORBIDDEN` (`AccessDenied`); `403` with a code ending in `_LIMIT_REACHED` and `402 INSUFFICIENT_CREDITS`
(`LimitReached`). Everything else (409 `SERVER_STATE_ILLEGAL`, 429, 5xx, any other 4xx, a redirect, an answer that is not
UpCloud's JSON, an answer larger than 4 MiB or slower than 30 seconds, a platform that cannot be reached, a server in
`maintenance` or `error`) is thrown as an `UpCloudApiException`, so the host retries and the service stays pending; it is
never reported active.

## Credentials

The host server record supplies the **host name** `api.upcloud.com` (no other host is accepted), SSL on, the port empty or
443, and one of:

- **API token** (preferred): put it in the API token field. It is sent as `Authorization: Bearer`. UpCloud documents HTTP
  Basic as discouraged and to be disabled later.
- **API sub account**: put the sub account's user name in the user name field and its password in the password field. It is
  sent with HTTP Basic.

The host stores the token and the password encrypted; the plugin never logs them or puts them in an error or a result.

### A sub account limited to server management

In the UpCloud control panel, open People and add a sub account:

1. Allow API access (`allow_api`); do not allow control panel access unless someone needs it.
2. Give it no billing role.
3. Server access: all servers (`*`) with storage access **on** for those servers, because a create clones a template into a
   new storage and a terminate deletes the storages of the server. The plugin needs to create servers, so it cannot be
   limited to a list of existing server UUIDs.
4. Leave other storage access, networks and tags at their narrowest.
5. Restrict API access to the address of the Hostpanel server with an IP filter.

An API token can be created with the same narrow rights and an allowed IP range instead.

## Settings and product options

| Key | Where | Meaning |
|---|---|---|
| `zone` | plugin setting, required | The zone new servers are created in, for example `de-fra1`. |
| `zone` | product option | A zone for the servers of one product, in place of the setting. |

## Vendor limits

These are limits of the UpCloud API 1.3 as documented, not shortcuts of the plugin:

- **A rebuild is reached with an SSH key only.** `POST /1.3/server/{uuid}/rebuild` answers no root password
  (`password_delivery` is `none`, `email` or `sms`) and has no field for a chosen one, so the plugin asks for no password
  and authorizes `SshPublicKey` through `login_user.ssh_keys`. `GeneratedPassword` is `null`, and `RootPassword` of the
  request is not applied. The rebuild answers `VirtualServerRootPassword.SshKeyOnly` (SDK 3.19.0 / host 0.12.0), so the
  host keeps no root password for the server.
- **A rebuild is idempotent through the plugin store.** Before the call the plugin writes the mark
  `server:<uuid>:rebuilding` with the UUID of the disk it replaces. A repeated rebuild of that server throws while it is
  in `maintenance` (the host retries), answers `AlreadyApplied` and clears the mark once it is settled and the disk is
  gone, and sends the rebuild again only when the old disk is still attached (the earlier call never took effect). A
  clear refusal of the call clears the mark. A disk is therefore never wiped twice. A mark the plugin cannot read is
  thrown, never guessed at.
- **No root password reset.** No call sets the password of an existing server. It answers `NotSupported`.
- **Console is a VNC endpoint.** The console is a host, a port and a password (`remote_access_*`), not an address a browser
  opens, so it needs a host that shows the endpoint form of the SDK console. The password is 8 characters of a-z, A-Z and
  0-9, which is all the API allows; the platform shows no expiry.
- **No usage figures.** The API reports no processor load, memory or disk in use, or traffic used. `public_traffic_out` of a
  plan has no documented unit, so no traffic allowance is reported either.
- **A password only for native templates.** A cloud-init template is created with an SSH key and no password; without a
  key it is refused (`Other`).
- **No separate power off.** The SDK has one stop; it is a soft stop that UpCloud ends by itself after the timeout. A
  terminate uses a hard stop.

## Assumptions to verify against a real account

- `GET /1.3/server?label=hostpanel_service%3D42` filters by an exact key and value. The plugin checks the label itself too.
- A server's `core_number` and `memory_amount` arrive as text, and `storage_size` of a storage device as a number.
- `memory_amount` is MiB and `storage_size` GiB; the documentation gives no unit.
- The answer of a create from a native template carries `password` in the `server` object when `login_user`
  `create_password` is `yes` and `password_delivery` is `none`.
- A cloud-init template needs `metadata` `yes` and reads the key from `login_user.ssh_keys`.
- A soft stop ends in `stopped` within its timeout; a `stop` of a stopped server answers 409.
- `PUT /1.3/server/{uuid}` with only `plan` changes cores and memory and the server leaves `maintenance` with the plan.
- `DELETE /1.3/server/{uuid}?storages=1&backups=delete` answers 204 and removes the disks.
- A 401 body carries an `error_code` (the plugin needs one to call it a refusal).
- `GET /1.3/server` honours `limit` and `offset` and reports no total.

## Development

```bash
dotnet build -p:NuGetAudit=false
dotnet test --no-build
```

Read `rules/` before changing anything. Releases are described in `rules/plugin.md`.

## Marketplace listing

The cover and three screenshots are in `screenshots/` (1600 by 1000, WebP) and ship in the package; their editable SVG
sources are in `design/`.

## Brand assets

The plugin icon, the cover and the screenshots show the official UpCloud logo, unaltered, as UpCloud publishes it for the
press and partners on its own brand page (`https://upcloud.com/brand-assets/`, which leads to
`https://upcloud.com/media-center/`; the file is `https://upcloud.com/media/upcloud-logo-assets.zip`). The pictures use
`Upcloud_Logo-Purple.svg`. The icon (`assets/icon.svg`) is `Upcloud_Cloudmark-Purple.svg` with only `role="img"` and a
`<title>` added to the root. The design sources only set position and size of the logo, and the cover and the screenshots
are rendered from them at 1600 by 1000. `BrandAssetsTests` pins the path data and the colors. The UpCloud name and logo
belong to their owner and are used here only to identify the service this plugin connects to; they are not licensed under
this repository's license.
