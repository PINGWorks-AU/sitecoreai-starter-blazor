# User caches
[&lt; Docs index](index.md)

The **User caches** tool on the [Tools page](tools.md) shows every cache registered with `AddUserCache` — its state on this instance, its schedule and the webhooks that feed it — shows builds in progress, and lets you rebuild or clear it. For how user caches work, read [User caches](user-caches.md) first.

The tool is a master/detail view: the cache list on the left, the selected cache on the right. A **Refresh** button (top right) re-reads the state of every cache; it does not rebuild anything. When no caches are registered, the tool says so and points to `AddUserCache` and the `UserCaches` section.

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

The buttons depend on the cache kind. Each button's tooltip says what it does.

| Kind | Outline button | Danger button (behind a confirmation) |
| - | - | - |
| `Dataset` | **Online rebuild** — builds a new version from the source (reason `Manual`). The current version keeps serving until the new one is ready, so the cache does not go empty. Use it to pick up source changes now, without waiting for the schedule or a webhook. | **Clear and rebuild** — deletes every stored version and builds from nothing. The cache serves no data until the build finishes; with `ReadinessRequired`, the instance reports not ready until then. Use it when the stored data itself is the problem, such as a corrupt version or an item model that no longer matches the stored JSON. |
| `Lookup` that overrides `OnRebuildAsync` | **Rebuild** — runs the cache's `OnRebuildAsync`. | **Clear** — deletes memory and stored entries, then runs `OnClearedAsync`. Entries reload on demand. |
| `Lookup` that does not override `OnRebuildAsync` | Not shown: the default rebuild only clears, so it would duplicate **Clear**. | **Clear**, as above. |

The result appears above the detail fields: done (named for the action — Rebuilt, Cleared and rebuilt, or Cleared), failed (with details in the log), or skipped because another instance holds the build lease or the licence check failed.

The action buttons are hidden when `SitecoreSettings.Tools.CacheToolsReadOnly` is `true` — see [The Tools page](tools.md).

## Progress

While a cache is building or clearing, the detail panel shows a spinner and what is running, for example `Building: Manual · 12,345 items · 8s`:

- The reason: `Manual` for a Tools action, or `Startup`, `Schedule`, `MaxAge`, `CacheCleared`, `ChangeFeed` or `Retry` for builds the SDK started.
- `Dataset` caches: the items the new version has collected so far. The total is not known until the build finishes, so there is no percentage.
- The time since the build started.

The cache's row in the list shows **Building…** in place of its mode, and its action buttons are disabled until the build finishes. The tab updates every second while any cache is building, and once more when it finishes.

## Related

- [User caches](user-caches.md) — the model, settings and lifecycle.
- [Webhooks](webhooks.md) — the webhooks that feed user caches.
- [The Tools page](tools.md) — access control and the `Tools` settings.
- [Configuration settings](settings.md) — `SitecoreSettings.Tools` and `SyncSettings`.
