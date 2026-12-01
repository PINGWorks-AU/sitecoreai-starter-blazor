# User caches
[&lt; Docs index](index.md)

The **User caches** tool on the [Tools page](tools.md) shows every cache registered with `AddUserCache` — its state on this instance, its schedule and the webhooks that feed it — and lets you rebuild it, clear it and browse its items. For how user caches work, read [User caches](user-caches.md) first.

The tool is a master/detail view: the cache list on the left, the selected cache on the right. A **Refresh** button (top right) re-reads the state of every cache. When no caches are registered, the tool says so and points to `AddUserCache` and the `UserCaches` section.

## Cache list

One row per registered cache, ordered by name. Each row shows:

- **Name** and a **kind** badge — `Dataset` or `Lookup`.
- **Mode** — the cache's `CachingMode`.
- **Items** and **stored size** — see the detail fields below.

## Detail

Selecting a cache shows its state on this instance:

| Field | Meaning |
| - | - |
| **Kind** | `Dataset` or `Lookup`. |
| **Mode** | `MemoryAndDisk`, `MemoryOnly` or `Disabled`. |
| **Version** | `Dataset`: the current version number, or **None** until the first version exists. `Lookup` caches have no versions. |
| **Items** | `Dataset`: items in the current version. `Lookup`: stored (disk) entries; a `MemoryOnly` lookup reports 0. |
| **Stored size** | Bytes on disk: the current version for a `Dataset`, all stored entries for a `Lookup`. |
| **Last build** | The reason (`Startup`, `Schedule`, `MaxAge`, `Manual`, `CacheCleared`, `ChangeFeed`, `Retry`), how long it took, whether it succeeded (with the error when it failed), and when it ran. |
| **Last change batch** | When the last webhook `ChangeSet` was applied. |
| **Rebuild schedule** | The `Rebuild` cron expression and its time zone, or **None**. |
| **Next build** | The next scheduled build, or **None scheduled**. |
| **Webhooks** | The webhooks named in the cache's `Webhooks` setting. |
| **Lease owner** | `Dataset` caches shared between instances: the `InstanceId` currently holding the build lease, or **None**. |

Times are shown in UTC.

## Actions

- **Rebuild now** — a `Dataset` builds a new version (reason `Manual`) and serves the current one meanwhile. A `Lookup` runs `OnRebuildAsync`, which clears its entries by default.
- **Clear** — behind a confirmation, deletes the cache's memory and stored entries. A `Dataset` then builds a new version.

The result appears above the detail fields: done, failed (with details in the log), or skipped because another instance holds the build lease or the licence check failed.

Both actions are hidden when `SitecoreSettings.Tools.CacheToolsReadOnly` is `true` — see [The Tools page](tools.md).

## Items

Below the detail fields, the **Items** section lists the cache's contents on this instance, ordered by key:

- **Search** matches item keys and item JSON, ignoring case.
- The list shows the first 200 matches.
- Selecting an item shows its JSON in a viewer with collapsible nodes. Items are serialised when listed, the same way they are stored.

For a `Lookup` cache, memory entries are listed by key. Stored entries that are not in memory are listed by file name, which is a hash of the key; search still matches their JSON. Browsing does not extend entry lifetimes.

## Related

- [User caches](user-caches.md) — the model, settings and lifecycle.
- [Webhooks](webhooks.md) — the webhooks that feed user caches.
- [The Tools page](tools.md) — access control and the `Tools` settings.
- [Configuration settings](settings.md) — `SitecoreSettings.Tools` and `SyncSettings`.
