# Changelog

All notable changes to this plugin are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the plugin follows
[Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.0.0] - Unreleased

### Added

- UpCloud virtual servers on Hostpanel SDK 3.19.0 (`IVirtualServerPlugin`, `IVirtualServerListPlugin`): create from a plan and a public template keyed on the `hostpanel_service` label, start, soft stop, restart, suspend and unsuspend (a mark in the plugin store), terminate (hard stop, then delete with storages and backups), plan change, usage, the plan and template catalogue, a zone check, the server listing and the connection test.
- Locations (`virtualServerLocations`): the zones of the account, and `VirtualServerCreateContext.LocationId` as the zone of a create. Power off (`virtualServerPowerOff`): a hard stop, idempotent. `virtualServerSshKeyRequired`: a create with an SSH key sets `create_password` `no` and answers `SshKeyOnly`, so the server has no root password; a retry of it answers `AlreadyApplied` with `SshKeyOnly`. A scheduled terminate is not offered: UpCloud has no call that deletes a server later.
- The body of an answer is never printed with its `UpCloudReply`, because it carries generated and VNC passwords.
- Authentication with an UpCloud API token (bearer) or an API sub account user name and password (HTTP Basic), sent only to `api.upcloud.com` on port 443.
- Console (`virtualServerConsole`): the VNC remote access of the server (`remote_access_*`), answered in the endpoint form of `VirtualServerConsole` (host, port and password, no address). When the access is off it is turned on with `PUT /1.3/server/{uuid}` and a generated 8 character password (a-z, A-Z, 0-9, cryptographic RNG), without stopping the server; when it is on, the password the platform reports is used. A suspended server is refused with `AccessDenied`; the password is never logged. Uses `VirtualServerConsole.FromEndpoint`, so the plugin is built on SDK 3.19.0 / host 0.12.0.
- Rebuild with `POST /1.3/server/{uuid}/rebuild`: needs `VirtualServerRebuildContext.SshPublicKey` (installed through `login_user.ssh_keys`, `create_password` `no`), an online public template and a server with exactly one disk; a running server is stopped hard first, the replaced disk is deleted (`delete_detached_disk` `yes`), and the answer carries no generated password. A `rebuilding` mark in the plugin store holds the UUID of the replaced disk, so a repeated rebuild never wipes twice: it throws while the server is in maintenance, answers `AlreadyApplied` once the disk is gone, and resends only when the old disk is still attached. The rebuild result sets `SshKeyOnly`, so the host keeps no root password.
- Root password reset answers `NotSupported` because the API has no call for it.
