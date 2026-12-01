# Webhooks
[&lt; Docs index](index.md)

Sitecore can call your application when something happens: Experience Edge when a publish lands, and the Content Management (CM) instance when an item is saved, moved or deleted, or when an author runs a workflow command. The Blazor SDK receives all of these through **named webhooks**. You declare each webhook once in configuration, the SDK registers it with Sitecore and maps its route, and your code connects to it by name.

This page covers the model, the settings, registration, the change data your code receives, and workflow validation. For the publish webhook that keeps the SDK's own cache fresh, see [Caching and content sync](caching-sync.md). For caches of your own that webhooks keep up to date, see [User caches](user-caches.md).

## The model

Webhooks are declared under the top-level `Webhooks` configuration section, keyed by name. A name may contain letters, digits, `-` and `_`, and is matched case-insensitively.

```json
{
  "Webhooks": {
    "Articles": {
      "Type": "ItemEvent",
      "Events": [ "ItemSaved", "ItemDeleting", "ItemMoved" ],
      "Root": "c316a716-9691-4f68-8d44-3041815b3076",
      "ClientId": "<automation client id>",
      "ClientSecret": "<automation client secret>"
    }
  }
}
```

Each webhook has one of four types:

| Type | Sent by | Your code receives |
| - | - | - |
| `EdgePublish` | Experience Edge, when published content is available | A `ChangeSet` of the entities Edge updated |
| `ItemEvent` | The CM, on item and publish events | A `ChangeSet` of the items that changed |
| `SubmitAction` | The CM, when an author runs a workflow command | A `ChangeSet` with the item that was submitted |
| `ValidationAction` | The CM, before a workflow command completes | A `WorkflowActionRequest` to approve or reject |

The first three are **change webhooks**: the SDK accepts the call, gathers changes over a short window, and hands them to every consumer of that webhook. `ValidationAction` is answered synchronously: your validators decide whether the workflow command may proceed.

Consumers connect by name: `AddWebhookSubscriber<T>( "Articles" )`, `AddWorkflowValidator<T>( "Approvals" )`, a user cache's `Webhooks` setting, or `SyncSettings.Webhooks` for the SDK's own page cache.

## Settings

Every property of a `Webhooks:<name>` section. Values marked as secrets belong in User Secrets or environment variables, as described in [Configuration settings](settings.md#where-to-put-each-value).

| Property | Type | Default | Description |
| - | - | - | - |
| `Type` | enum | `EdgePublish` | `EdgePublish`, `ItemEvent`, `SubmitAction` or `ValidationAction`. |
| `Events` | List&lt;enum&gt; | `[]` | `EdgePublish`: exactly one of `OnEnd` or `OnUpdate`. `ItemEvent`: one or more item or publish events (see [Item and publish events](#item-and-publish-events)). Not used by the workflow types. |
| `AutoRegister` | bool | `true` | When `true`, the SDK creates or updates the registration in Sitecore at startup. When `false`, the webhook is receive-only and you create the registration yourself. |
| `ClientId` | string? | `null` | Client used for registration. `EdgePublish`: an Edge administration client. CM types: an environment Automation client. Treat as a secret. |
| `ClientSecret` | string? | `null` | Secret for `ClientId`. Treat as a secret. |
| `ReceiverBase` | Uri? | `SyncSettings.ChangeFeed.WebhookReceiverBase` | Public base URL of this host; Sitecore calls `ReceiverBase` + `Path`. Must be absolute. `Path` is resolved against it, so a `Path` starting with `/` replaces any path on `ReceiverBase`. |
| `Path` | string? | `/api/webhooks/{name}` | Route this host maps for the webhook. Two enabled webhooks cannot share a path. |
| `ApiKey` | string? | derived | Shared secret Sitecore sends in the `x-apikey` header. When unset and `AutoRegister` is `true`, it is derived from `ClientSecret` and `Label`, so every machine in a cluster computes the same key. Required when `AutoRegister` is `false`. Treat as a secret. |
| `Label` | string? | `{UniqueId}:{name}` | Identifies the registration in Sitecore. `UniqueId` is the host's application name. See [Labels and clusters](#labels-and-clusters). |
| `Root` | Guid? | `null` | `ItemEvent`: only items at or below this item fire. |
| `Templates` | List&lt;Guid&gt; | `[]` | `ItemEvent`: only items based on one of these templates fire. |
| `Target` | Guid? | `null` | `SubmitAction`: the workflow state or command item the submit action is created under. |
| `Command` | Guid? | `null` | `ValidationAction`: the workflow command item the validation action is created under. |
| `TimeoutMs` | int | `2500` | `ValidationAction`: time the validators have to answer. Must be greater than 0 and shorter than the CM's own wait (see [Time limits](#time-limits)). |
| `OnTimeout` | enum | `FailClosed` | `ValidationAction`: the answer when validators do not finish in time, fail, or cannot run. `FailClosed` blocks the command; `FailOpen` lets it proceed. |
| `DebounceSecs` | int | `30` | Change types: seconds of quiet before a gathered `ChangeSet` is dispatched. Cannot be negative. |
| `MaxItemsPerBatch` | int | `2000` | Change types: most items a `ChangeSet` carries before it is marked overflowed. At least 1. |
| `Enabled` | bool | `true` | When `false`, the webhook is not mapped or registered, and its credentials, `ReceiverBase` and `ApiKey` are not checked at startup. |

### Which settings each type uses

| Setting | `EdgePublish` | `ItemEvent` | `SubmitAction` | `ValidationAction` |
| - | - | - | - | - |
| `Events` | required (one) | required | - | - |
| `Root`, `Templates` | - | optional | - | - |
| `Target` | - | - | required with `AutoRegister` | - |
| `Command` | - | - | - | required with `AutoRegister` |
| `TimeoutMs`, `OnTimeout` | - | - | - | used |
| `DebounceSecs`, `MaxItemsPerBatch` | used | used | used | - |
| `ClientId`, `ClientSecret`, `ReceiverBase` | required with `AutoRegister` | required with `AutoRegister` | required with `AutoRegister` | required with `AutoRegister` |
| `ApiKey` | required without `AutoRegister` | required without `AutoRegister` | required without `AutoRegister` | required without `AutoRegister` |

Configuration errors stop the host at startup with every problem listed together. An `ItemEvent` webhook with neither `Root` nor `Templates` starts, with a warning that it fires for every item in the CM.

## Credentials

Edge and the CM use different clients:

- **`EdgePublish`** - an Edge administration client: the same kind of client as `SyncSettings.ChangeFeed.ClientId` / `ClientSecret`.
- **`ItemEvent`, `SubmitAction`, `ValidationAction`** - an **environment Automation client**, created in the Sitecore Deploy portal under **Credentials -> Environment -> Automation**. The SDK registers CM webhooks through the authoring Content Items API, which only an environment Automation client can reach. Edge administration credentials do not reach the CM.

Each webhook carries its own `ClientId` / `ClientSecret`. Several CM webhooks typically share one Automation client.

## Registration

With `AutoRegister: true` (the default), the SDK registers every enabled webhook once at startup, in the background. A registration failure is logged and shown on the [Webhooks tool](tools-webhooks.md); the host still starts and still receives calls. The Tools page can **Re-register** a webhook at any time.

Registration is **find-then-update** for every type:

1. The SDK looks for an existing registration with the webhook's label.
2. If none exists, it creates one.
3. If one exists, it compares it with the configuration and changes only the fields that differ. An unchanged registration is left untouched.
4. Duplicates with the same label are removed, keeping one. Several machines starting at once settle on the same registration.

Registrations that no configured webhook claims are left in place. The Tools page lists those carrying this host's `UniqueId` under **Unmatched registrations**, where you can delete them.

### Edge (`EdgePublish`)

The SDK manages one Edge webhook per label through the Edge Admin API:

- The hook is labelled with `Label` (default `{UniqueId}:{name}`), points at `ReceiverBase` + `Path`, and sends the `x-apikey` header. `Events` sets its execution mode (`OnEnd` or `OnUpdate`).
- Of several hooks with the same label, the earliest created is kept and the others are deleted.
- Hooks on the same URL with a different label are deleted, so only this webhook calls that route.
- When the kept hook points at a different URL, it is moved to the configured URL and a warning is logged: a deployment still at the old URL stops receiving it.

### CM (`ItemEvent`, `SubmitAction`, `ValidationAction`)

The SDK manages two items per webhook through the Content Items API:

| Item | Template | Location |
| - | - | - |
| The webhook item | `Webhook Event Handler` (`ItemEvent`), `Webhook Submit Action` (`SubmitAction`), `Webhook Validation Action` (`ValidationAction`) | `/sitecore/system/Webhooks` (`ItemEvent`), under the `Target` item (`SubmitAction`), under the `Command` item (`ValidationAction`) |
| An API key authorization item named `{item}-auth` | `ApiKey` | `/sitecore/system/Settings/Webhooks/Authorizations` |

- The item name is the label with every character outside `A-Z a-z 0-9 space _ -` replaced by `-`, so `MyApp:Articles` becomes `MyApp-Articles`.
- The webhook item's **Description** holds the label, **Url** holds `ReceiverBase` + `Path`, **Serialization Type** is JSON, **Authorization** points at the `-auth` item, and **Enabled** is set.
- The `-auth` item holds Key `x-apikey`, Value = `ApiKey`, Add to `Header`.
- For `ItemEvent`, **Events** holds the configured events and **Rule** is built from `Root` and `Templates`: "item is `Root` or one of its descendants" AND "item template is one of `Templates`" (either part is left out when not configured). A Rule edited by hand is reset when its conditions differ from the configuration.
- Of several items with the same name, the lowest item ID is kept and the others are moved to the recycle bin.
- A `Target` or `Command` item that does not exist fails the registration with a "not found" reason.

### Labels and clusters

The default label is `{UniqueId}:{name}`, where `UniqueId` is the host's application name (`IHostEnvironment.ApplicationName`, normally the entry assembly name). Every machine in a cluster computes the same label, so they share one registration and one derived `ApiKey`.

Two clusters running the same application that register against the same Edge tenant or CM environment (for example staging and production) compute the same label and would take over each other's registration. Give each cluster its own `Label` per webhook in that case. The Tools page lists a registration as unmatched only when its label starts with `{UniqueId}:`.

## Receive-only webhooks

Set `AutoRegister: false` when you manage the registration yourself, for example through serialized items or infrastructure-as-code. The SDK maps the route and checks calls, but does not contact Sitecore. `ApiKey` is required.

For a CM webhook, create by hand:

1. An authorization item from the `ApiKey` template under `/sitecore/system/Settings/Webhooks/Authorizations`, with Key `x-apikey`, Value = the webhook's `ApiKey`, Add to `Header`.
2. The webhook item (event handler, submit action or validation action) with **Url** = your public base URL + `Path`, **Serialization Type** JSON, and **Authorization** pointing at the item from step 1.

For an Edge webhook, create the hook through the Edge Admin API with the same URL and an `x-apikey` header. The [Webhooks tool](tools-webhooks.md) shows the URL the SDK expects for each receive-only webhook.

## Receiving calls

Every enabled webhook is mapped as `POST {Path}`. Each call is handled in this order:

| Check | Result |
| - | - |
| Unknown or disabled webhook name | `404` |
| Missing or wrong `x-apikey` header (compared in constant time) | `401` |
| Licence check fails | Change types: `202` and nothing is dispatched. `ValidationAction`: answered with the `OnTimeout` outcome. |
| Change type (`EdgePublish`, `ItemEvent`, `SubmitAction`) | `202` at once. The body is added to the webhook's change window and dispatched after the debounce. A body that cannot be read is logged and dropped. |
| `ValidationAction` | `200` with `{ "IsValid": bool, "Message": string }` once the validators answer, or the XML form when the request is XML. |

## Item and publish events

`ItemEvent` webhooks take any of these events. The CM event name is what arrives in `ChangedEntity.EventName`.

| `Events` value | CM event | `ChangeOperation` |
| - | - | - |
| `ItemAdded` | `item:added` | `Add` |
| `ItemVersionAdded` | `item:versionAdded` | `Add` |
| `ItemCloneAdded` | `item:cloneAdded` | `Add` |
| `ItemCopied` | `item:copied` | `Copy` |
| `ItemDeleting` | `item:deleting` | `Delete` |
| `ItemDeleted` | `item:deleted` | `Delete` |
| `ItemMoved` | `item:moved` | `Move` |
| `ItemRenamed` | `item:renamed` | `Rename` |
| `ItemSaved` | `item:saved` | `Update` |
| `ItemVersionRemoved` | `item:versionRemoved` | `Update` |
| `ItemLocked` | `item:locked` | `Update` |
| `ItemUnlocked` | `item:unlocked` | `Update` |
| `ItemSortOrderChanged` | `item:sortOrderChanged` | `Update` |
| `ItemTemplateChanged` | `item:templateChanged` | `Update` |
| `PublishBegin` | `publish:begin` | `Update` |
| `PublishEnd` | `publish:end` | `Update` |
| `PublishFail` | `publish:fail` | `Update` |
| `PublishStatusUpdated` | `publish:statusUpdated` | `Update` |

How the CM behaves, and what it means for your code:

- **`item:saved` fires often.** It can fire several times for one action in the editor, and it follows every move, rename, add and copy. Within a change window the SDK keeps the structural operation: an `Update` does not replace a pending `Add`, `Copy`, `Move` or `Rename` for the same item, and a move keeps its `OldParentId`.
- **Use `ItemDeleting` with a `Root`.** The Rule is evaluated after a deleted item has left the tree, so with a `Root` the CM does not send `item:deleted`. Subscribe to `ItemDeleting` instead; it arrives as `ChangeOperation.Delete`.
- **`item:copied` describes the new copy.** `Id`, `ParentId` and `TemplateId` are those of the copy, not the source.
- **`publish:end` fires before Edge has the content.** Querying Edge from a CM `publish:end` handler can return the old content. Keep publish-driven cache work on `EdgePublish` webhooks.
- **Payload shape.** IDs are lower-case GUIDs without braces. The `Item` object carries the item's full shared, unversioned and versioned field values; saves add a `Changes` object listing the changed fields and properties. The original payloads are in `ChangeSet.RawPayloads`.

## Change sets

Change webhooks deliver a `ChangeSet` to every consumer:

```csharp
public sealed record ChangeSet(
	string Webhook,
	WebhookType Type,
	string? InvocationId,
	bool Overflowed,
	bool Forwarded,
	IReadOnlyList<ChangedEntity> Items,
	IReadOnlyList<JsonElement> RawPayloads );

public sealed record ChangedEntity(
	Guid? Id,
	string Identifier,
	EntityKind Kind,
	ChangeOperation Operation,
	string? Language,
	string EventName,
	Guid? ParentId,
	Guid? OldParentId,
	Guid? TemplateId );
```

| Member | Meaning |
| - | - |
| `Webhook`, `Type` | The webhook that received the calls. |
| `InvocationId` | Edge `OnUpdate`: the `invocation_id` shared by the requests of one publish. `null` otherwise. |
| `Overflowed` | More than `MaxItemsPerBatch` distinct items arrived in the window. `Items` is then empty: treat the set as "everything may have changed". |
| `Forwarded` | The set was received by another instance and forwarded to this one (see [Scale-out](#scale-out)). |
| `Items` | The changed entities, one per item, language and kind. |
| `RawPayloads` | Every request body received in the window, unmodified. |
| `Id` | The item ID when one can be read. Edge `SiteInfo` and `DictionaryEntry` entities have none. |
| `Identifier` | The raw identifier: an Edge entity identifier (`<guid>`, `<guid>-layout`, a site name) or the CM item ID. |
| `Kind` | `Item`, `MediaItem`, `Layout`, `Template`, `TemplateField`, `SiteInfo`, `Dictionary` (Edge); `Item` (CM events); `WorkflowItem` (submit actions). |
| `Operation` | `Update`, `Delete`, `Add`, `Copy`, `Move`, `Rename`, `WorkflowSubmit`. Edge sends only `Update` and `Delete`. |
| `Language` | The item language, when the payload carries one. |
| `EventName` | `OnUpdate`, the CM event name, or `workflow:submit`. |
| `ParentId`, `OldParentId`, `TemplateId` | CM events: the item's parent, its parent before a move, and its template. |

An Edge `OnEnd` webhook delivers a `ChangeSet` with no items: it means "a publish finished". An `OnUpdate` request with an empty update list is accepted and not dispatched.

### The change window

Calls to a change webhook gather in a window before they are dispatched:

- The window closes after `DebounceSecs` without a new call.
- Under steady traffic it closes at the latest `10 × DebounceSecs` after it opened, so changes are not held back indefinitely.
- It closes at once when more than `MaxItemsPerBatch` items are pending. If more than `MaxItemsPerBatch` remain after collapsing, the set is marked `Overflowed` and carries no items.
- Edge `OnUpdate` requests that share an `invocation_id` join the same window.

When the window closes, items are collapsed per item, language and kind:

- The latest operation wins, except that an `Update` does not replace a pending `Add`, `Copy`, `Move` or `Rename`.
- A later operation keeps an earlier `OldParentId`.
- An `Add` or `Copy` followed by a `Delete` in the same window cancels out: neither is delivered.

Changes still in a window when the host shuts down are not delivered. A consumer that needs them after a restart rebuilds from source (a [user cache](user-caches.md) does this on its `Rebuild` schedule).

## Consumers

Register consumers in `Program.cs` after `AddSitecoreBlazorSDK`:

```csharp
builder.Services
	.AddWebhookSubscriber<ArticleSearchIndexer>( "Articles" )
	.AddWorkflowValidator<RequireSummaryValidator>( "Approvals" );
```

- **`IWebhookSubscriber`** - `Task OnChangeAsync( ChangeSet changes, CancellationToken cancellationToken )`. Called once per `ChangeSet` of a change webhook. Several subscribers on one webhook run concurrently; a subscriber that throws is logged and does not affect the others.
- **`IWorkflowValidator`** - `Task<WorkflowValidationResult> ValidateAsync( WorkflowActionRequest request, CancellationToken cancellationToken )`. Called for each call to a `ValidationAction` webhook.

Consumers are registered as singletons, keyed by webhook name. The host fails at startup when a consumer names a webhook that is not defined, a validator names a change webhook, or a subscriber or user cache names a `ValidationAction` webhook.

```csharp
public sealed class ArticleSearchIndexer( IArticleIndex index ) : IWebhookSubscriber
{
	public async Task OnChangeAsync( ChangeSet changes, CancellationToken cancellationToken )
	{
		if ( changes.Overflowed )
		{
			await index.ReindexAllAsync( cancellationToken );
			return;
		}

		foreach ( var item in changes.Items.Where( i => i.Id is not null ) )
		{
			if ( item.Operation is ChangeOperation.Delete )
				await index.RemoveAsync( item.Id!.Value, cancellationToken );
			else
				await index.ReindexAsync( item.Id!.Value, cancellationToken );
		}
	}
}
```

`IArticleIndex` stands for your own code.

## Workflow validation

A `ValidationAction` webhook lets your code block a workflow command, for example "Approve" while a required field is empty.

1. An author runs a workflow command in Sitecore.
2. The CM POSTs the item and the workflow details to the validation action under that command.
3. The SDK runs every validator registered for the webhook, concurrently, and answers `{ "IsValid": bool, "Message": string }`.
4. When `IsValid` is `false`, the CM blocks the command, the item keeps its workflow state, and the author sees `Message`. Otherwise the command proceeds.

All validators must pass. When several fail, their messages are joined, one per line. A webhook with no validators answers `IsValid: true`.

### Time limits

- The CM waits for the answer for `Sitecore.HttpClientTimeout`: 3 seconds by default, at most 10 seconds. No answer in time fails the command.
- `TimeoutMs` (default 2500) must be shorter, so the SDK always answers before the CM gives up.
- When validators do not finish within `TimeoutMs`, throw, or cannot run (an unreadable request, a failed licence check), `OnTimeout` decides the answer: `FailClosed` answers `IsValid: false` with a message saying the check could not run; `FailOpen` answers `IsValid: true`.
- Validators receive a `CancellationToken` cancelled at `TimeoutMs`. Pass it to every call that can take time, and keep validators to local or fast lookups.
- A validator paused at a debugger breakpoint always times out. Debug with `OnTimeout: FailOpen`, or debug the validator's logic outside the webhook.

### The request

`WorkflowActionRequest` carries what the CM sends:

| Property | Type | Description |
| - | - | - |
| `ActionId` | string? | ID of the validation or submit action item. |
| `ActionName` | string? | Name of the action item. |
| `Comments` | IReadOnlyList&lt;WorkflowComment&gt; | The author's comments, as `WorkflowComment( Key, Value )`. |
| `DataItem` | JsonElement | The item, as raw JSON: `Id`, `Name`, `TemplateId`, `TemplateName`, `ParentId`, `Language`, `Version`, and the field arrays `SharedFields`, `UnversionedFields`, `VersionedFields` (each entry `{ Id, Value }`). |
| `Message` | string? | The message field of the call. |
| `NextState` | WorkflowStateInfo? | The state the command moves to: `StateId`, `DisplayName`, `FinalState`, `Icon`. |
| `PreviousState` | WorkflowStateInfo? | The current state, in the same shape. |
| `UserName` | string? | The author running the command, e.g. `sitecore\author`. |
| `WorkflowName` | string? | The workflow's name. |
| `WebhookItemId` | string? | ID of the webhook item that made the call. |
| `WebhookItemName` | string? | Name of the webhook item. |

### Worked example

Block approval of any item whose Summary field is empty.

```json
{
  "Webhooks": {
    "Approvals": {
      "Type": "ValidationAction",
      "Command": "<approve command item id>",
      "TimeoutMs": 2000,
      "OnTimeout": "FailClosed",
      "ClientId": "<automation client id>",
      "ClientSecret": "<automation client secret>"
    }
  }
}
```

```csharp
builder.Services.AddWorkflowValidator<RequireSummaryValidator>( "Approvals" );
```

```csharp
public sealed class RequireSummaryValidator : IWorkflowValidator
{
	private static readonly Guid SummaryFieldId = new( "9b3ad213-40a0-46ba-b421-5ec294338a91" );
	private static readonly string[] FieldArrays = [ "SharedFields", "UnversionedFields", "VersionedFields" ];

	public Task<WorkflowValidationResult> ValidateAsync( WorkflowActionRequest request, CancellationToken cancellationToken )
	{
		var summary = FieldValue( request.DataItem, SummaryFieldId );

		var result = string.IsNullOrWhiteSpace( summary )
			? new WorkflowValidationResult( false, "Add a summary before approving this item." )
			: new WorkflowValidationResult( true, null );

		return Task.FromResult( result );
	}

	private static string? FieldValue( JsonElement item, Guid fieldId )
	{
		foreach ( var arrayName in FieldArrays )
		{
			if ( !item.TryGetProperty( arrayName, out var fields ) || fields.ValueKind is not JsonValueKind.Array )
				continue;

			foreach ( var field in fields.EnumerateArray() )
			{
				if ( Guid.TryParse( field.GetProperty( "Id" ).GetString(), out var id ) && id == fieldId )
					return field.GetProperty( "Value" ).GetString();
			}
		}

		return null;
	}
}
```

Set `SummaryFieldId` to the ID of your own Summary field. With `AutoRegister: true` the SDK creates the validation action under the Approve command at startup. Run the command on an item with an empty Summary: the command is blocked and the author sees the message.

### Submit actions

A `SubmitAction` webhook receives the same payload when a workflow command runs, without the ability to block it. The CM does not wait for an answer. The SDK accepts the call, debounces it like any change webhook, and delivers a `ChangeSet` whose item has `Kind` `WorkflowItem`, `Operation` `WorkflowSubmit` and the item's ID. The full request is in `RawPayloads`. Consume it with an `IWebhookSubscriber`.

## Scale-out

Behind a load balancer each webhook call reaches one instance.

- **Validation** is answered by the instance that receives the call. Every instance runs the same validators.
- **Change sets** reach other instances through [multi-instance coordination](caching-sync.md#multi-instance-cache-coordination). When `SyncSettings.CrossInstance.SharedPath` is set, the receiving instance writes each `ChangeSet` it dispatches to `{SharedPath}/webhooks/{name}/`. Every other instance picks it up on its next poll and dispatches it to its own consumers with `Forwarded = true`. Forwarded files are kept for one day.
- **`CrossInstance.InstanceId`** must be unique per instance. Forwarded files are named with it, and an instance skips files carrying its own ID.
- **Registration** runs on every machine at startup. Machines in a cluster share one label, so they converge on one registration.
- The SDK's page cache skips forwarded sets: the receiving instance's cache clear already reaches the other instances through the cache signal.

Without a shared path, only the receiving instance sees a change set. Subscribers that keep per-instance state then need another way to catch up, such as a [user cache](user-caches.md) `Rebuild` schedule.

## Webhook-only host

The webhook layer runs without the rest of the SDK, for example in an Azure Functions isolated worker or a small ASP.NET Core service that only processes changes. `AddSitecoreBlazorSDK` / `UseSitecoreBlazorSDK` include it; a webhook-only host calls the webhook layer directly:

```csharp
var builder = WebApplication.CreateBuilder( args );

builder.Services.AddSitecoreWebhooks( builder.Configuration )
	.AddWebhookSubscriber<ArticleSearchIndexer>( "Articles" );

var app = builder.Build();
app.MapSitecoreWebhooks();
app.Run();
```

`AddSitecoreWebhooks( config )` reads the `SitecoreSettings`, `SyncSettings`, `Webhooks` and `UserCaches` sections and registers the licence check, registration, change forwarding and [user caches](user-caches.md). `MapSitecoreWebhooks()` maps `POST {Path}` for every enabled webhook.

A host that routes requests itself calls `WebhookEndpoint.HandleAsync( HttpContext, name )` from its own handler. In an Azure Functions isolated worker with ASP.NET Core integration:

```csharp
public sealed class WebhookFunction
{
	[Function( "Webhook" )]
	public Task Run( [HttpTrigger( AuthorizationLevel.Anonymous, "post", Route = "webhooks/{name}" )] HttpRequest request, string name )
		=> WebhookEndpoint.HandleAsync( request.HttpContext, name );
}
```

The route `webhooks/{name}` under the Functions `api` prefix matches the default `Path` of `/api/webhooks/{name}`. The trigger is anonymous because the SDK checks `x-apikey` itself.

A webhook-only host needs:

- `SitecoreSettings:EdgeContextId` - the host does not start without it.
- The licence file (`BlazorSDK.lic`) in the content root, as for a full host (see [Installation](installation.md)).

## The `Publish` webhook from `SyncSettings.ChangeFeed`

When `SyncSettings.ChangeFeed` is configured and no webhook named `Publish` is declared under `Webhooks`, the SDK defines a webhook named `Publish` from the `ChangeFeed` settings. It is the webhook that clears the SDK's page cache by default (`SyncSettings.Webhooks` unset).

| `Publish` setting | Comes from |
| - | - |
| `Type` | `EdgePublish` |
| `Events` | `[ "OnEnd" ]` |
| `AutoRegister` | `ChangeFeed.AutoCreateEdgeWebhook`, when `ChangeFeed.ClientId` is set |
| `ClientId`, `ClientSecret` | `ChangeFeed.ClientId`, `ChangeFeed.ClientSecret` |
| `ReceiverBase` | `ChangeFeed.WebhookReceiverBase` (must be absolute when auto-registering) |
| `Path` | `SitecoreSettings.WebhookPath` (default `/api/webhooks/publish`) |
| `ApiKey` | `ChangeFeed.WebhookApiKey` |
| `Label` | `ChangeFeed.UniqueId`, or the machine name when unset |
| `DebounceSecs` | `ChangeFeed.CacheClearDebounceSecs` |
| `MaxItemsPerBatch` | `2000` |

Differences from a declared webhook:

- Without `WebhookApiKey`, an auto-registered `Publish` webhook derives its key from `ClientSecret` and the label, so every machine with the same `UniqueId` computes the same key. A `Publish` webhook that is not auto-registered and has no key accepts calls without an `x-apikey` header; the Tools page shows it as **Receive only (no key)**.
- Its window closes `DebounceSecs` after the first notification, rather than after `DebounceSecs` of quiet.
- When the label is the machine name, a warning is logged at registration. Give every machine in a cluster the same `ChangeFeed.UniqueId`, and give each cluster (for example staging and production) its own value. When it is blank the machine name is used: each machine registers its own Edge webhook and deletes the others at the same URL, so only the last machine to start holds the webhook and its API key, and calls the load balancer sends to the other machines are rejected. With the same value, every machine in the cluster shares one webhook and one key.

To configure the publish webhook with the full set of settings, declare a webhook named `Publish` under `Webhooks`; the `ChangeFeed` mapping then does not apply.

## Related

- [Caching and content sync](caching-sync.md) - how the SDK's page cache uses the `Publish` webhook.
- [User caches](user-caches.md) - caches of your own data, fed by webhooks.
- [Webhooks tool](tools-webhooks.md) - registration state, calls, consumers and unmatched registrations.
- [Configuration settings](settings.md) - `SyncSettings`, `SyncSettings.CrossInstance` and `SyncSettings.ChangeFeed`.
