# Configuration settings
[&lt; Docs index](index.md)

Five configuration sections drive the Blazor SDK: `SitecoreSettings`, `SyncSettings`, `Webhooks`, `UserCaches` and `ComponentResolverSettings`. They are bound to strongly-typed options classes during `AddSitecoreBlazorSDK( builder.Configuration )` and consumed throughout the SDK via `IOptions<T>`. Everything described below can be supplied through `appsettings.json`, environment variables, User Secrets, or any other configuration provider you have wired into the host.

The Starter Kit ships with a working `appsettings.json` and `appsettings.Development.json`. Use them as your starting point; the tables below explain each setting in detail.

## SitecoreSettings

This section configures how your application talks to Sitecore Experience Edge, how it handshakes with the Pages editor, and how request languages are resolved.

| Property | Type | Default | Description |
| - | - | - | - |
| `SiteName` | string | _required_ | The site name from `Sitecore Deploy -> Projects -> Environments -> Sites -> Name`. |
| `EdgeContextId` | string | _required_ | The Edge context identifier from `Sitecore Deploy -> Projects -> [Environment] -> Developer Settings`. Treat as a secret. |
| `EditingSecret` | string | _required_ | Shared secret used to validate authoring callbacks from `Sitecore Deploy -> Projects -> [Environment] -> Developer Settings`. Treat as a secret. |
| `EnableEditingMode` | bool | `false` | When `true`, the SDK exposes the editing endpoints and CORS policy required by the Pages editor. Turn this on for environments that Pages will call into (typically dev and authoring). |
| `EnvironmentHostName` | string? | `null` | The authoring environment hostname (e.g. `xmc-example-dev.sitecorecloud.io`). Required when editing is enabled so the SDK can build absolute callback URLs. |
| `DefaultLanguage` | string | `"en"` | Two-letter or culture code used when no other language can be resolved for a request. Always implicitly allowed. |
| `AllowedLanguages` | List&lt;string&gt; | `[]` | Additional language or culture codes that the site should accept. Pre-loaded at startup. See [Multi-language support](multi-language.md). Values are case-sensitive and passed verbatim to Sitecore Edge. |
| `AllowPageIdLookup` | bool | `false` | Allows pages to be requested by item id (`/?pageId={guid}`) on public hosts. Editing hosts (`EnableEditingMode = true`) always allow it. See [Pages, Templates and Components](components.md). |
| `DefaultPageTemplate` | string | `"Page"` | Name of the Sitecore template used by default when no matching template-mapped Blazor component is found. |
| `AuthoringHosts` | IReadOnlyList&lt;string&gt; | `[]` | Additional hosts that should be permitted by CORS, typically the public hostnames you use to author the site. |
| `EditingOrigins` | List&lt;string&gt; | Sitecore Pages, Design Library | Origins allowed by the editing CORS policy. The defaults cover Sitecore Pages and Design Library; add to this list only if you have custom authoring tooling. |
| `ForwardedAllowedHosts` | List&lt;string&gt; | `[]` | Host names accepted from the `X-Forwarded-Host` header, e.g. `[ "www.example.com" ]`. When empty, any forwarded host is accepted. See [Hosting behind a proxy](hosting.md). |
| `EditingCorsPolicyName` | string | `"AllowSitecoreEditing"` | Name of the CORS policy registered when editing is enabled. Rarely changed. |
| `EditingConfigPackages` | IReadOnlyDictionary&lt;string,string&gt; | Content SDK defaults | Optional list of npm packages and versions returned in the editing handshake payload. The defaults advertise Content SDK compatibility so Design Studio recognises the head. Override to track a specific Content SDK version. |
| `DesignStudio` | DesignStudioSettings | _see below_ | Settings for Design Studio code-extraction and upload support. |
| `UseJssMediaUrls` | bool | `false` | When `true`, media URLs use the `jssmedia` segment in place of `media`. |
| `Media` | SitecoreMediaSettings | _see below_ | Settings for classic media paths (`/-/media/…`). |
| `WebhookPath` | string | `"/api/webhooks/publish"` | Path of the `Publish` webhook (the one `SyncSettings.ChangeFeed` defines). Named webhooks under [`Webhooks`](#webhooks) use `/api/webhooks/{name}` unless they set `Path`. |
| `EditingPath` | string | `"/api/editing/config"` | Path for the editing handshake endpoint. Mirrors the `ServerSideRenderingEngineConfigUrl` value on the Default Rendering Host item. |
| `RenderingPath` | string | `"/api/editing/render"` | Path for the editing render callback. |
| `GetTrackingTokenPath` | string | `"/api/token"` | Path for the analytics tracking token endpoint. |
| `ReadinessPath` | string | `"/api/health/ready"` | Path for the readiness probe endpoint. See [Health and readiness](health.md). |
| `CacheResetPath` | string | `"/api/cache-reset"` | Path for the remote cache-reset endpoint. |
| `CacheResetApiKey` | string? | `null` | API key required in the `x-apikey` header for calls to the cache-reset endpoint. When `null` the endpoint accepts every caller, so set it wherever the endpoint is reachable. |
| `AuthorizationPolicyFieldName` | string | `"_AccessPolicy"` | Route-level field the SDK reads a page's authorization policy name from. Set to an empty string to disable [page-level security](page-security.md). |
| `AuthorizationPolicyFailedRedirect` | string | `"/status-403"` | Where a visitor who fails a page's policy is redirected. Falls back to `/` if left blank. See [page-level security](page-security.md). |
| `PathAccessControl` | IReadOnlyList&lt;PathAccessRule&gt; | `[]` | IP allow-listing per URL path prefix. Empty by default; add a rule restricting `/.tools` to loopback at a minimum. |
| `Tools` | ToolsSettings | _see below_ | Settings for the built-in Tools page at `/.tools`. |
| `Analytics` | SitecoreAnalyticsSettings | _see below_ | Nested settings for tracking and consent cookies. |

### SitecoreSettings.Analytics

| Property | Type | Default | Description |
| - | - | - | - |
| `Enabled` | bool | `true` | Master switch for analytics. When `false`, no events are recorded. |
| `EnableEventsCookie` | string | `"pw#eventConsent"` | Cookie checked for event-tracking consent. Events are only recorded when this cookie has the value `1`. |
| `EnableProfileCookie` | string | `"pw#profileConsent"` | Cookie checked for guest-profile consent. |
| `EventsCookie` | CookieSettings | `Name = "sc_cid"` | Settings for the event-tracking cookie itself (`Name`, `Domain`, `Path`, `ExpiryDays`). |
| `ProfileCookie` | CookieSettings | `Name = "sc_cid_personalize"` | Settings for the guest-profile cookie. |
| `ServiceEndpoint` | string? | `null` | Override URL for the analytics ingestion endpoint. Leave `null` to use the default. |

### SitecoreSettings.Media

Classic media paths (`/-/media/…`, `/~/media/…`, `/-/jssmedia/…`) answer on every host. See [Media paths](editing.md#media-paths).

| Property | Type | Default | Description |
| - | - | - | - |
| `EdgeMediaBaseUrl` | string? | `null` | The published media base for your tenant, e.g. `https://edge.sitecorecloud.io/<tenant>`, without a trailing `/media`. Take it from any published media URL: it is everything before `/media/`. Required on delivery hosts (`EnableEditingMode = false`); without it, classic media paths return `404` there and a warning is logged at startup. Must be an absolute `https` URL, or startup fails. Not used on editing hosts. |
| `PreviewImageCacheTimeout` | TimeSpan | `00:00:00` | Editing hosts only (`EnableEditingMode` with an `EditingSecret`). How long images the editing host fetches from the CM stay in the disk cache under `SyncSettings:DataPath/PreviewImages`, e.g. `7.00:00:00`. Expired images are removed at startup and every 24 hours. Zero turns the disk cache off, and every request fetches the image from the CM. Not used on delivery hosts. See [Unpublished images on an editing host](editing.md#unpublished-images-on-an-editing-host). |

### SitecoreSettings.DesignStudio

Controls the Design Studio code-extraction upload feature. See [Design Studio support](design-studio.md).

| Property | Type | Default | Description |
| - | - | - | - |
| `Origin` | string | `"https://designlibrary.sitecorecloud.io/"` | Origin restriction when using Design Studio. |
| `EnableUpload` | bool | `false` | When `true`, generated component artifacts are uploaded to Sitecore at startup (changed files only). |
| `ClientId` | string? | `null` | External editing host client id. Store in User Secrets / Key Vault. |
| `ClientSecret` | string? | `null` | External editing host client secret. Store in User Secrets / Key Vault. |
| `OrganizationId` | string? | `null` | Sitecore organization id (e.g. `org_xxx`). Required for the client-credentials token. |
| `TenantId` | string? | `null` | Sitecore tenant id. Required for the client-credentials token. |
| `Authority` | string | `"https://auth.sitecorecloud.io"` | OAuth authority. |
| `Audience` | string | `"https://api.sitecorecloud.io"` | OAuth audience. |
| `EdgeUrl` | string | `"https://edge-platform.sitecorecloud.io"` | Edge platform base URL hosting the mesh endpoint. |
| `RenderingHost` | string? | `null` | Optional rendering host name attached as a label on uploaded files. |
| `ArtifactsPath` | string | `"wwwroot/App_Data/.sitecore"` | Directory holding the generated artifacts, relative to the content root. |

### SitecoreSettings.PathAccessControl

Each entry restricts a URL path prefix to a set of client IPs. The most-specific (longest) matching prefix wins.

| Property | Type | Default | Description |
| - | - | - | - |
| `PathPrefix` | string | _required_ | URL path the rule guards (e.g. `/.tools`). Case-insensitive, segment-aware. |
| `AllowedIPs` | IReadOnlyList&lt;string&gt; | `[]` | Permitted IPv4/IPv6 addresses or CIDR ranges. An empty list denies all. |
| `DeniedStatusCode` | int | `404` | Status returned to disallowed callers. |

Empty by default. At a minimum, add a rule restricting `/.tools` to loopback: `[ { "PathPrefix": "/.tools", "AllowedIPs": [ "127.0.0.1", "::1" ] } ]`.

### SitecoreSettings.Tools

Settings for the built-in Tools page at `/.tools`.

| Property | Type | Default | Description |
| - | - | - | - |
| `TrackCacheStatistics` | bool | `true` | Record a lightweight key + timestamp index so the Cache tool can list in-memory items. Set `false` on memory-sensitive hosts to switch it off. |
| `CacheToolsReadOnly` | bool | `false` | Make the Tools page view-only: hide and disable every write action across all tabs - the Cache tab's **Delete** / **Clear** / **Clear log**, the Page URLs **Reload from Sitecore**, the Webhooks **Re-register** / **Delete**, the User caches rebuild / clear, the Image cache **Remove** / **Clear**, and the Edge settings **Save** / **Clear tenant cache**. |

## SyncSettings

The SDK keeps an in-process and on-disk cache of layout responses fetched from Sitecore Experience Edge so that the site stays fast under load and continues to serve content if Edge is briefly unavailable. `SyncSettings` controls this cache and the publishing webhooks that keep it fresh.

| Property | Type | Default | Description |
| - | - | - | - |
| `CachingMode` | enum | `MemoryAndDisk` | One of `MemoryAndDisk`, `MemoryOnly`, or `Disabled`. Set to `Disabled` to bypass caching entirely during development. Caching is always disabled during editing. |
| `DataPath` | string | _required_ | Folder used for on-disk cache files. Relative paths resolve against the content root. The Starter Kit uses `./App_Data`. |
| `StoreCompressed` | bool | `false` | When `true`, cached layout responses are compressed on disk. Recommended for production. |
| `MemoryCacheTimeout` | TimeSpan | `01:00:00` | Lifetime for in-memory cache entries. |
| `StorageCacheTimeout` | TimeSpan | `1.00:00:00` | Lifetime for on-disk cache entries. |
| `PreloadPaths` | IReadOnlyList&lt;string&gt; | `[ "/" ]` | URL paths to fetch and cache at startup so the first user request is already warm. |
| `MaxConcurrentLayoutRequests` | int | `8` | Most layout requests sent to Experience Edge at once for pages not in the cache. |
| `LayoutRequestQueueTimeout` | TimeSpan | `00:00:10` | How long an uncached page waits for a layout request slot before it is served as not found. |
| `ChangeFeed` | ChangeFeedSettings? | `null` | Nested settings that wire the SDK into Sitecore Edge's publishing webhook for automatic cache invalidation. Omit to disable. |
| `Webhooks` | IReadOnlyList&lt;string&gt;? | `null` | Names of the [webhooks](webhooks.md) that clear the layout and route caches. `null` means the webhook named `Publish`. |
| `CrossInstance` | CrossInstanceSettings? | `null` | Nested settings that coordinate cache clears across multiple instances through a shared volume. Omit for a single instance. See [Caching & content sync](caching-sync.md#multi-instance-cache-coordination). |

### SyncSettings.CrossInstance

Coordinates cache clears across load-balanced instances through a signal file on a shared volume. Opt-in: omit the section, or set `PollInterval` to zero, to leave each instance independent. See [Caching and content sync](caching-sync.md#multi-instance-cache-coordination) for how it works.

| Property | Type | Default | Description |
| - | - | - | - |
| `SharedPath` | string | _required_ | Directory on a volume shared by every instance (e.g. a mounted Azure Files share) that holds the cache-clear signal file. |
| `PollInterval` | TimeSpan | `00:00:10` | How often each instance checks the signal file for a newer cache-clear token. Set to `00:00:00` to turn coordination off without removing the section. |
| `InstanceId` | string? | machine name | Must be unique per instance. Identifies the originating instance in the signal file, the cache-clear log and forwarded webhook change sets. |
| `SignalFileName` | string | `"cache-signal.json"` | Name of the signal file within `SharedPath`. Give each app its own name when several apps share one storage account. |

### SyncSettings.ChangeFeed

| Property | Type | Default | Description |
| - | - | - | - |
| `ClientId` | string | _required_ | Edge API (administration) client identifier. Treat as a secret. |
| `ClientSecret` | string | _required_ | Edge API (administration) client secret. Treat as a secret. |
| `WebhookReceiverBase` | Uri | _required_ | The publicly-reachable base URL of this application. The SDK appends `WebhookPath` to this when registering the `Publish` webhook with Edge. |
| `AutoCreateEdgeWebhook` | bool | `false` | Maps to `Webhooks:Publish:AutoRegister`. When `true`, the SDK uses the supplied credentials to register the `Publish` webhook with Sitecore Edge on startup, and needs an absolute `WebhookReceiverBase`. Set to `false` if you manage webhook registration outside the application. _Note:_ turning this off does not stop the credentials being used - they still power the Edge Webhooks sub-tab and the Edge settings tool whenever they're supplied. |
| `WebhookApiKey` | string? | `null` | Shared secret that incoming publish webhook calls must present in the `x-apikey` header. When blank and `AutoCreateEdgeWebhook` is `true`, the key is derived from `ClientSecret` and the webhook label, so every machine in a cluster computes the same key, and the webhook is registered with it. |
| `UniqueId` | string? | machine name | Label of the `Publish` webhook. Give every machine in a cluster the same value, and give each cluster (for example staging and production) its own value. When it is blank the machine name is used: each machine registers its own Edge webhook and deletes the others at the same URL, so only the last machine to start holds the webhook and its API key, and calls the load balancer sends to the other machines are rejected. With the same value, every machine in the cluster shares one webhook and one key. Named webhooks are labelled `{application name}:{name}` (see [Webhooks](webhooks.md#labels-and-clusters)). |
| `CacheClearDebounceSecs` | int | `30` | Window during which repeated publish notifications are coalesced into a single cache clear. |

> [!NOTE]
> The `ChangeFeed` credentials (`ClientId` / `ClientSecret`) double as the **Edge administration credentials** for the Tools page. When they're set, the Edge Webhooks sub-tab and the Edge settings tool are available; when they're absent, those tabs show a "credentials required" state. This is independent of `AutoCreateEdgeWebhook`.

## Webhooks

Named webhooks are declared under a top-level `Webhooks` section, keyed by name. A name may contain letters, digits, `-` and `_` and is case-insensitive. See [Webhooks](webhooks.md) for what each type does and how it registers.

```json
{
  "Webhooks": {
    "Content": {
      "Type": "ItemEvent",
      "Events": [ "ItemSaved", "ItemDeleting", "ItemMoved" ],
      "Root": "{GUID}",
      "ClientId": "...",
      "ClientSecret": "..."
    }
  }
}
```

| Property | Type | Default | Description |
| - | - | - | - |
| `Type` | enum | _required_ | `EdgePublish`, `ItemEvent`, `SubmitAction` or `ValidationAction`. |
| `Events` | List&lt;enum&gt; | `[]` | `EdgePublish`: exactly one of `OnEnd` or `OnUpdate`. `ItemEvent`: one or more item and publish events (`ItemAdded`, `ItemSaved`, `ItemDeleting`, `ItemMoved`, `PublishEnd` and so on). Not used by `SubmitAction` or `ValidationAction`. |
| `AutoRegister` | bool | `true` | When `true`, the SDK registers the webhook with Sitecore on startup (and from the Tools page **Re-register**). When `false`, the host only receives calls and you create the registration yourself. |
| `ClientId` / `ClientSecret` | string? | `null` | Credentials used to register. `EdgePublish` needs Edge administration credentials; the CM types need an environment Automation client. Required when `AutoRegister` is `true`. Treat as secrets. |
| `ReceiverBase` | Uri? | `SyncSettings.ChangeFeed.WebhookReceiverBase` | Publicly reachable base URL of this host. Must be absolute and is required (here or through `ChangeFeed`) when `AutoRegister` is `true`. |
| `Path` | string | `/api/webhooks/{name}` | Route this host maps for the webhook. Must be unique across enabled webhooks. |
| `ApiKey` | string? | derived | Shared secret sent in the `x-apikey` header. When unset and `AutoRegister` is `true`, derived from `ClientSecret` and `Label`, so every machine in a cluster computes the same key. Required when `AutoRegister` is `false`. |
| `Label` | string | `{UniqueId}:{name}` | Identifies the registration. `{UniqueId}` is the host's application name (`IHostEnvironment.ApplicationName`). Set it per webhook when two clusters running the same app (for example staging and production) register against the same Edge tenant or CM. |
| `Root` | Guid? | `null` | `ItemEvent`: only items at or below this item. |
| `Templates` | List&lt;Guid&gt; | `[]` | `ItemEvent`: only items of these templates. |
| `Target` | Guid? | `null` | `SubmitAction`: the item under which the Submit Action is created. Required when `AutoRegister` is `true`. |
| `Command` | Guid? | `null` | `ValidationAction`: the workflow command the validation applies to. Required when `AutoRegister` is `true`. |
| `TimeoutMs` | int | `2500` | `ValidationAction`: how long validators have to answer. Must be greater than 0 and shorter than the time the CM waits. |
| `OnTimeout` | enum | `FailClosed` | `ValidationAction`: `FailClosed` blocks the command when validators time out; `FailOpen` lets it proceed. |
| `DebounceSecs` | int | `30` | Change webhooks: quiet period before collected changes are dispatched. Must be 0 or more. |
| `MaxItemsPerBatch` | int | `2000` | Change webhooks: pending items that trigger an immediate dispatch. Must be 1 or more. |
| `Enabled` | bool | `true` | Set `false` to switch the webhook off without removing its configuration. |

Startup fails with a configuration error when a webhook is invalid, for example an `EdgePublish` webhook without exactly one event, `AutoRegister` without credentials or a receiver base, `AutoRegister: false` without an `ApiKey`, or two enabled webhooks sharing a path.

A `SyncSettings.ChangeFeed` section defines a webhook named `Publish` when no `Webhooks:Publish` entry exists. `SyncSettings.Webhooks` chooses which webhooks clear the layout and route caches.

## UserCaches

[User caches](user-caches.md) are declared under a top-level `UserCaches` section, keyed by the name passed to `AddUserCache<T>( name )`. A registered cache with no section, or a section with no registered cache, fails startup.

| Property | Type | Default | Description |
| - | - | - | - |
| `Kind` | enum | _required_ | `Dataset` or `Lookup`. Must match the type registered for the name. |
| `CachingMode` | enum | `MemoryAndDisk` | `MemoryAndDisk`, `MemoryOnly` or `Disabled`. |
| `Rebuild` | string? | `null` | Six-field cron expression, seconds first: `"0 0 * * * *"` is hourly. A five-field expression fails startup. Unset, blank or `"0"` means no timed rebuild, which is the default. |
| `RebuildTimeZone` | string | `UTC` | IANA or Windows time zone ID that `Rebuild` is evaluated in. |
| `MaxAge` | TimeSpan? | `null` | `Dataset`: a stored version older than this is rebuilt in the background at startup while it is served. |
| `Webhooks` | List&lt;string&gt; | `[]` | Names of the change webhooks that feed this cache. |
| `ReadinessRequired` | bool | `false` | `Dataset`: the [readiness probe](health.md) waits until a version exists. |
| `RetrySeconds` | int | `30` | Seconds between retries of a failed build while no version exists. |
| `RetryCount` | int | `0` | How many times a failed build is retried, `RetrySeconds` apart, while no version exists. `0` means no retries. |
| `Priority` | enum | `Normal` | `Lookup`: memory cache priority. |
| `MemoryCacheTimeout` | TimeSpan? | `SyncSettings.MemoryCacheTimeout` | `Lookup`: memory entry lifetime. |
| `StorageCacheTimeout` | TimeSpan? | `SyncSettings.StorageCacheTimeout` | `Lookup`: stored entry lifetime. |
| `StoreCompressed` | bool? | `SyncSettings.StoreCompressed` | Compress stored files. |

## ComponentResolverSettings

Controls how the SDK discovers Blazor components mapped to Sitecore templates and renderings.

| Property | Type | Default | Description |
| - | - | - | - |
| `SearchNamespaces` | IReadOnlyList&lt;string&gt; | `[ "*" ]` | List of namespaces searched when resolving a Sitecore component or template by name. `"*"` searches every namespace in every loaded assembly. Restrict this list if you want to limit where the resolver looks. |

## Where to put each value

A simple convention works well:

- `appsettings.json` - non-secret configuration that is the same across all environments, plus environment-specific overrides such as `EnvironmentHostName` and `SiteName`.
- `appsettings.Development.json` - developer-only overrides such as detailed errors or pointing `CachingMode` at `Disabled`.
- User Secrets (in development) and environment variables (in deployed environments) - everything sensitive: `EditingSecret`, `EdgeContextId`, `ChangeFeed.ClientId`, `ChangeFeed.ClientSecret`, `CacheResetApiKey`, `WebhookApiKey`, and `Webhooks:<name>:ClientId` / `ClientSecret` / `ApiKey`. Webhooks of the CM types (`ItemEvent`, `SubmitAction`, `ValidationAction`) need an environment Automation client, not Edge administration credentials.

## Next steps

Continue with [Routing](routing.md).
