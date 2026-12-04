# User caches
[&lt; Docs index](index.md)

Sites often keep data of their own that is derived from Sitecore: an index of articles for a listing page, a lookup of product details, a list of authors. A **user cache** holds that data for you and keeps it current. The SDK stores it in memory and on disk, rebuilds it on a schedule, applies changes from [webhooks](webhooks.md) as they arrive, shares it between instances, and shows it on the [User caches tool](tools-user-caches.md). Your code supplies only how to build the data and how to apply a change.

There are two kinds:

| Kind | Class | Holds | Filled by |
| - | - | - | - |
| `Dataset` | `DatasetCache<TItem>` | A complete set of items, versioned and swapped whole | `BuildAsync`, then edited by `OnChangeAsync` |
| `Lookup` | `LookupCache<TValue>` | Key-value entries, possibly partial | `OnMissAsync` on demand, plus `Set` |

## Registering a cache

Register each cache by name in `Program.cs`, and configure it under the `UserCaches` section with the same name:

```csharp
builder.Services.AddUserCache<ArticleIndex>( "Articles" );
```

```json
{
  "UserCaches": {
    "Articles": {
      "Kind": "Dataset",
      "Rebuild": "0 0 3 * * *",
      "Webhooks": [ "Articles" ]
    }
  }
}
```

- Names may contain letters, digits, `-` and `_`, and are matched case-insensitively. Each name and each cache class can be registered once.
- The cache is a singleton. Inject it by its class (`ArticleIndex`) wherever you read it. Its constructor takes dependencies from the container, so depend on singletons (or `IServiceScopeFactory`).
- The host fails at startup when a registered cache has no `UserCaches` section, a section has no registered cache, `Kind` is missing or does not match the class, or a webhook in `Webhooks` is not a defined change webhook.

## Settings

Every property of a `UserCaches:<name>` section.

| Property | Type | Default | Description |
| - | - | - | - |
| `Kind` | enum | _required_ | `Dataset` or `Lookup`. Must match the registered class. |
| `CachingMode` | enum | `MemoryAndDisk` | `MemoryAndDisk`, `MemoryOnly` or `Disabled`. See [Caching modes](#caching-modes). |
| `Rebuild` | string? | `null` | When to rebuild, as a **six-field** cron expression with seconds first: `"0 0 * * * *"` is hourly, `"0 0 3 * * *"` is 03:00 daily. A five-field expression fails startup. Unset, blank or `"0"`: no timed rebuild (the default). |
| `RebuildTimeZone` | string | `"UTC"` | IANA or Windows time zone ID for `Rebuild`. An unknown ID fails startup. |
| `MaxAge` | TimeSpan? | `null` | `Dataset`: a stored version older than this is served at startup while a new one builds in the background. |
| `Webhooks` | List&lt;string&gt; | `[]` | Names of the change webhooks that feed this cache. |
| `ReadinessRequired` | bool | `false` | `Dataset`: the [readiness probe](health.md) reports not ready until a version exists. |
| `RetrySeconds` | int | `30` | `Dataset`: seconds between retries of a failed build while no version exists. |
| `RetryCount` | int | `0` | `Dataset`: how many times a failed build is retried, `RetrySeconds` apart, while no version exists. `0` means no retries. |
| `Priority` | CacheItemPriority | `Normal` | `Lookup`: memory cache priority of entries. |
| `MemoryCacheTimeout` | TimeSpan? | `SyncSettings.MemoryCacheTimeout` | `Lookup`: lifetime of memory entries. |
| `StorageCacheTimeout` | TimeSpan? | `SyncSettings.StorageCacheTimeout` | `Lookup`: lifetime of stored entries. |
| `StoreCompressed` | bool? | `SyncSettings.StoreCompressed` | Compress stored files. |

## Dataset caches

A `DatasetCache<TItem>` holds one complete version of your data at a time. Each build or batch of edits produces a new, immutable version that replaces the current one in a single step, so readers do not see a half-built set.

```csharp
public abstract class DatasetCache<TItem> : UserCache where TItem : class
{
	public DatasetSnapshot<TItem> Current { get; }
	public event Action<DatasetSnapshot<TItem>>? SnapshotChanged;
	public Task<DatasetSnapshot<TItem>> GetAsync( CancellationToken ct );

	protected abstract string KeyOf( TItem item );
	protected abstract Task BuildAsync( DatasetBuilder<TItem> builder, BuildReason reason, CancellationToken ct );
	protected virtual Task OnChangeAsync( ChangeSet changes, DatasetEditor<TItem> editor, CancellationToken ct );
	protected virtual CacheClearDecision OnCacheCleared( CacheClearSource source );
}
```

| Member | Purpose |
| - | - |
| `KeyOf` | The unique key of an item. Keys are compared ordinally. |
| `BuildAsync` | Builds a complete version: call `builder.Add( item )` for every item. An item whose key was already added replaces the earlier one. `reason` says why the build runs. |
| `OnChangeAsync` | Applies a webhook `ChangeSet` through `editor.Upsert( item )`, `editor.Delete( key )`, or `editor.RequestRebuildAsync( reason )` to ask for a full build once the change is handled. All edits from one `ChangeSet` produce one new version. Default: requests a rebuild when the set is overflowed or has no items, and otherwise does nothing. |
| `OnCacheCleared` | What an SDK cache clear means for this cache. See [User caches and SDK cache clears](#user-caches-and-sdk-cache-clears). |
| `Current` | The active `DatasetSnapshot<TItem>`: `Version`, `BuiltAt`, `Items`, `TryGet( key, out item )`. `Version` is `0` and `Items` is empty until the first version exists. |
| `GetAsync` | Returns `Current`, waiting for the first version when none exists yet. |
| `SnapshotChanged` | Raised after a new version becomes current. Handlers run while builds and edits are held, so they must not wait on the cache. |

`BuildReason` is one of `Startup`, `Schedule`, `MaxAge`, `Manual` (the Tools page), `CacheCleared`, `ChangeFeed` (requested from `OnChangeAsync`) or `Retry`.

## Lookup caches

A `LookupCache<TValue>` holds entries by key, filled on demand. It may hold only part of the possible keys.

```csharp
public abstract class LookupCache<TValue> : UserCache where TValue : class
{
	public Task<TValue?> GetAsync( string key, CancellationToken ct );
	public void Set( string key, TValue value );
	public void Remove( string key );

	protected abstract Task<TValue?> OnMissAsync( string key, CancellationToken ct );
	protected virtual Task OnChangeAsync( ChangeSet changes, CancellationToken ct );
	protected virtual Task OnRebuildAsync( BuildReason reason, CancellationToken ct );
	protected virtual Task OnClearedAsync( BuildReason reason, CancellationToken ct );
	protected virtual CacheClearDecision OnCacheCleared( CacheClearSource source );
}
```

| Member | Purpose |
| - | - |
| `GetAsync` | Returns the value from memory, then disk, then `OnMissAsync`. A non-null result is stored. Concurrent misses for one key share one `OnMissAsync` call. |
| `Set`, `Remove` | Store or remove an entry in memory and on disk. |
| `OnMissAsync` | Loads the value for a key that is not cached. Return `null` when there is none; `null` is not stored. |
| `OnChangeAsync` | Applies a webhook `ChangeSet`. Default: removes the keys `Id.ToString( "N" )` and `Id.ToString( "D" )` for each changed item, so key your entries by item ID in one of those formats or override this. |
| `OnRebuildAsync` | Runs on the `Rebuild` schedule, a `Rebuild` decision on an SDK cache clear, and the Tools **Rebuild** action. Override it for rebuild work such as pre-warming or re-seeding; the Tools page shows **Rebuild** only when it is overridden. Default: deletes memory and stored entries, then runs `OnClearedAsync`. |
| `OnClearedAsync` | Runs after memory and stored entries are deleted, whichever path deleted them: the Tools **Clear** action, a `Clear` decision on an SDK cache clear, or the default `OnRebuildAsync`. Override it to drop state derived from the entries, such as in-memory projections. An exception is logged and shown as a failed build; the entries stay deleted. Default: does nothing. |

## Caching modes

| Mode | Dataset | Lookup |
| - | - | - |
| `MemoryAndDisk` | Each version is held in memory and written to disk. A restarted instance loads the stored version at startup and serves it at once. | Entries are held in memory and on disk. |
| `MemoryOnly` | Versions are held in memory only; every start runs a full build. | Entries are held in memory only. |
| `Disabled` | Every `GetAsync` runs a full build. For diagnosis and development only; a warning is logged at startup. | Every `GetAsync` calls `OnMissAsync`; `Set` and `Remove` do nothing. |

Stored data lives under `{SyncSettings.DataPath}/user/{name}/`, or under `{SyncSettings.CrossInstance.SharedPath}/user/{name}/` when [multi-instance coordination](#scale-out) is on. Items and values are stored as JSON with `JsonSerializerOptions.Sitecore`, so `TItem` and `TValue` must serialise and deserialise without loss: public settable properties or records with a matching constructor, and no members that only make sense in memory.

## Lifecycle

- **Startup.** A `Dataset` loads its stored version when one exists. It then builds in the background when there is no version, or when the stored version is older than `MaxAge`. Readers calling `GetAsync` wait for the first version; `Current` is empty until then. With `ReadinessRequired`, the readiness probe reports not ready until a version exists, so a container platform keeps the instance out of rotation.
- **Schedule.** `Rebuild` runs a full build (`Dataset`) or `OnRebuildAsync` (`Lookup`) at each occurrence.
- **Changes.** Each `ChangeSet` from a webhook named in `Webhooks` goes to `OnChangeAsync`. Changes arriving during a build are applied once the build finishes.
- **Build failures.** A failed build is logged and shown on the Tools page. When a version exists, it stays current. When none exists, the build is retried up to `RetryCount` times, `RetrySeconds` apart; the default `0` means no retries, and the next Startup, Tools, cache-clear or scheduled build starts a fresh count. While a peer instance holds the build lease, an instance with no version checks again every `RetrySeconds` whatever `RetryCount` is, because it waits for the peer's version and runs no build of its own.
- **Licence.** User caches do not start when the licence check fails.

## User caches and SDK cache clears

User caches are separate from the SDK's page cache. An SDK cache clear (from the publish webhook, the cache-reset endpoint, the Tools page or another instance) does not delete anything under `user/`. Instead each user cache decides what the clear means through `OnCacheCleared( CacheClearSource source )`:

| Return | Effect |
| - | - |
| `Ignore` | Nothing happens. |
| `Rebuild` | A `Dataset` builds a new version, serving the current one meanwhile. A `Lookup` runs `OnRebuildAsync`. |
| `Clear` | The contents are deleted. A `Dataset` then builds a new version from nothing. A `Lookup` then runs `OnClearedAsync`. |

The default rebuilds on a clear from the Tools page (`CacheClearSource.Tools`), and on a webhook clear (`CacheClearSource.Webhook`) when the cache has no `Webhooks` of its own. It ignores everything else, including clears from other instances and the cache-reset API. A cache fed by its own webhooks is kept current by them, so the publish clear is not needed.

## Scale-out

User caches share their data between instances when `SyncSettings.CrossInstance` is configured with a `SharedPath` and a non-zero `PollInterval` (see [Caching and content sync](caching-sync.md#multi-instance-cache-coordination)):

- Stored data lives on the shared path, so every instance reads the same versions and entries.
- A `Dataset` in `MemoryAndDisk` mode takes a **lease** file in the cache's folder for each build or edit. One instance builds or edits at a time; the others skip the build and load the new version on their next poll. The lease expires 10 minutes after it was last renewed, and the holder renews it while it works.
- A scheduled build is skipped when another instance already built a version after that occurrence.
- A change that cannot get the lease within two minutes is held and retried, then applied on top of whatever version is current.
- [Change sets are forwarded](webhooks.md#scale-out) to every instance. A shared `Dataset` reloads the version the receiving instance made; a `Lookup` applies the change on each instance.
- `CrossInstance.InstanceId` must be unique per instance. The Tools page shows it as the lease owner.

Things to plan for:

- **Builders must time out.** A build that hangs keeps renewing the lease, so no other instance builds that cache until the holder stops. Pass the `CancellationToken` on and put time limits on every external call in `BuildAsync`.
- **Pending changes are lost on shutdown.** Changes still in a webhook's debounce window when the host stops are not delivered. Set a `Rebuild` schedule for caches fed by webhooks so a missed change is picked up.
- Without a shared path, a webhook reaches one instance only, and a warning is logged at startup for each cache fed by webhooks: the other instances catch up on their `Rebuild` schedule.

## Worked example: an article index fed by an `ItemEvent` webhook

An index of article summaries, built in full nightly and kept current from CM item events between builds.

```json
{
  "Webhooks": {
    "Articles": {
      "Type": "ItemEvent",
      "Events": [ "ItemSaved", "ItemDeleting", "ItemMoved" ],
      "Root": "<articles folder item id>",
      "Templates": [ "<article template id>" ],
      "ClientId": "<automation client id>",
      "ClientSecret": "<automation client secret>"
    }
  },
  "UserCaches": {
    "Articles": {
      "Kind": "Dataset",
      "Rebuild": "0 0 3 * * *",
      "Webhooks": [ "Articles" ],
      "ReadinessRequired": true
    }
  }
}
```

```csharp
builder.Services.AddUserCache<ArticleIndex>( "Articles" );
```

```csharp
public sealed record ArticleSummary( Guid Id, string Title, string Url, DateTime Published );

public sealed class ArticleIndex( IArticleSource articles ) : DatasetCache<ArticleSummary>
{
	protected override string KeyOf( ArticleSummary item )
		=> item.Id.ToString( "N" );

	protected override async Task BuildAsync( DatasetBuilder<ArticleSummary> builder, BuildReason reason, CancellationToken ct )
	{
		await foreach ( var article in articles.LoadAllAsync( ct ) )
			builder.Add( article );
	}

	protected override async Task OnChangeAsync( ChangeSet changes, DatasetEditor<ArticleSummary> editor, CancellationToken ct )
	{
		if ( changes.Overflowed )
		{
			await editor.RequestRebuildAsync( BuildReason.ChangeFeed );
			return;
		}

		foreach ( var change in changes.Items.Where( c => c.Id is not null ) )
		{
			var key = change.Id!.Value.ToString( "N" );

			if ( change.Operation is ChangeOperation.Delete )
			{
				editor.Delete( key );
				continue;
			}

			var article = await articles.LoadAsync( change.Id.Value, ct );
			if ( article is null )
				editor.Delete( key );
			else
				editor.Upsert( article );
		}
	}
}
```

`IArticleSource` stands for your own data access, for example GraphQL queries against Experience Edge or the authoring API. Reading the index:

```csharp
public sealed class LatestArticles( ArticleIndex index )
{
	public async Task<IReadOnlyList<ArticleSummary>> TopAsync( int count, CancellationToken ct )
	{
		var snapshot = await index.GetAsync( ct );
		return [ .. snapshot.Items.OrderByDescending( a => a.Published ).Take( count ) ];
	}
}
```

Notes on the example:

- `ItemDeleting` is used instead of `ItemDeleted` because the webhook has a `Root` (see [Item and publish events](webhooks.md#item-and-publish-events)).
- An `ItemEvent` webhook reports CM changes as they are saved, before they are published. Load the changed item from a source that reflects what you want in the index: the authoring API for unpublished content, Edge once it is published. For an index of published content only, feed the cache from an `EdgePublish` webhook instead.
- The nightly `Rebuild` catches anything the webhook missed, such as changes pending when an instance stopped.

## Related

- [Webhooks](webhooks.md) - declaring the webhooks that feed user caches, and the `ChangeSet` they deliver.
- [User caches tool](tools-user-caches.md) - inspect, rebuild and clear caches.
- [Caching and content sync](caching-sync.md) - the SDK's page cache and multi-instance coordination.
- [Health and readiness](health.md) - the readiness probe used by `ReadinessRequired`.
- [Configuration settings](settings.md) - `SyncSettings` defaults used by user caches.
