# Webhooks
[&lt; Docs index](index.md)

The **Webhooks** tool on the [Tools page](tools.md) shows every [webhook](webhooks.md) your host is configured to receive, whether its registration with Sitecore succeeded, how often it is being called and what consumes it. It also lists the registrations Sitecore holds for this host that no configuration claims, and the webhooks registered with Sitecore Experience Edge.

The tab has three sub-tabs:

| Sub-tab | What it shows |
| - | - |
| **All Webhooks** | Every webhook configured under `Webhooks` (plus the `Publish` webhook that `SyncSettings.ChangeFeed` defines), with its registration state, call statistics and consumers. |
| **Unmatched registrations** | Edge hooks and Content Management (CM) items labelled for this host that no configured webhook claims. |
| **Edge Webhooks** | Every webhook registered for the Edge environment, with its detail and recent runs. |

## Credentials required

- **All Webhooks** and **Unmatched registrations** use the credentials each webhook is configured with. `EdgePublish` webhooks use Edge **administration credentials** (`ClientId` / `ClientSecret` on the webhook; for the `Publish` webhook, `SyncSettings.ChangeFeed.ClientId` / `ClientSecret`). `ItemEvent`, `SubmitAction` and `ValidationAction` webhooks use an **environment Automation client**; Edge administration credentials do not reach the CM.
- **Edge Webhooks** uses Edge **administration credentials** — the `ClientId` and `ClientSecret` of any `EdgePublish` webhook under `Webhooks`, or `SyncSettings.ChangeFeed.ClientId` / `ClientSecret` for the `Publish` webhook (set via [User Secrets](settings.md)). When several `EdgePublish` webhooks carry credentials, the first one configured is used, through the Experience Edge **Admin SDK**. When none are configured, that sub-tab shows a **403 “Credentials required”** state instead of the list.

Set credentials through [User Secrets](settings.md). See [Webhooks](webhooks.md) for how each type registers.

## All Webhooks

One row per configured webhook. Selecting a row shows its detail on the right.

| Column / field | Meaning |
| - | - |
| **Type** and **Events** | The webhook type and the events it listens for. |
| **Route** | The path this host maps for the webhook (`Path`, default `/api/webhooks/{name}`). |
| **Registration** | The state badge, described below. |
| **Registered URL** / **Expected URL** | The URL Sitecore is told to call. Webhooks with `AutoRegister: true` show **Registered URL**. Receive-only webhooks show **Expected URL**: the tool builds it from configuration and does not read it from the CM, so it is the URL you should have entered there, not proof of what is there. |
| **Last call** and **Calls (24 h)** | When the receiver last handled a call and the status it answered, and the number of calls in the last 24 hours. |
| **Consumers** | What acts on the webhook: **SDK cache** (webhooks listed in `SyncSettings.Webhooks`), `IWebhookSubscriber` subscribers, [user caches](user-caches.md) that name the webhook, or `IWorkflowValidator` validators for a validation action. A webhook nothing consumes is flagged. |
| **Validation results** | `ValidationAction` webhooks only: counts of validations that passed, failed and timed out, and the last message returned. |

### Registration state

| Badge | Meaning |
| - | - |
| **Registered here** | The registration was created, updated or found already correct on startup (or on the last **Re-register**). |
| **Receive only** | `AutoRegister` is `false`. This host answers calls but registers nothing; you maintain the Edge hook or CM item yourself. |
| **Receive only (no key)** | The `Publish` webhook defined through `SyncSettings.ChangeFeed` has no `WebhookApiKey` and is not auto-registering, so incoming calls are not authenticated. |
| **Failed** | Registration was attempted and failed. The reason appears in a **Registration** callout; the host still started. |
| **Missing credentials** | The webhook has no API key and none can be derived. |
| **Pending**, **Skipped**, **Disabled** | Registration has not run yet, was skipped, or the webhook has `Enabled: false`. |

For webhooks with `AutoRegister: true`, **Re-register** repeats the registration for that webhook. It changes only the fields that differ and reports the outcome in the detail pane.

## Unmatched registrations

Lists registrations in Sitecore whose label starts with this host's identifier (`{UniqueId}:`, the host's application name) but that no configured webhook claims. Typical causes are a webhook removed from configuration or one that has been renamed. The SDK leaves these alone. Each row shows the label, type and id, and a **Delete** button (behind a confirmation) removes the registration. **Refresh** reloads the list.

## Edge Webhooks

Lists every webhook registered for the Edge environment, whichever host created it.

### The webhook list (left)

Every webhook is listed with its **label** and **callback URL**. The `Publish` webhook for the current host is tagged with a **“This machine”** badge — the one whose label equals this host's identifier (`SyncSettings.ChangeFeed.UniqueId`, falling back to the machine name), so you can tell your own environment's webhook apart from those belonging to other developers or clusters. Named webhooks are labelled `{UniqueId}:{name}` and are identified on the **All Webhooks** sub-tab instead.

Each row has a **Delete** button (behind a confirmation) that removes the webhook via the Admin SDK — Sitecore then stops posting notifications to it.

### Webhook detail (right)

Selecting a webhook fetches its full record and shows it on the right. This pane is **always read-only**, regardless of the read-only setting:

- **Id**, **Label**, **Tenant**, **URL**, **Method**, **Execution mode**, **Created by** and **Created**.
- **Headers** sent with each call — secret-looking values such as an `x-apikey` are partially masked.
- **Body** / body-include payload, when the webhook defines one.
- **Recent runs** — the last execution results Sitecore recorded, each marked **OK** or **Failed** with its timestamp and any error message. A quick way to confirm Edge is actually reaching your host (handy when a Dev Tunnel URL has gone stale).

## Access

The Webhooks tool is part of the Tools page and inherits its protection. `/.tools` is usually limited to loopback by `PathAccessControl`, so a request that arrives through a tunnel returns 404; keep `/.tools` restricted to trusted IPs via [IP and path access control](ip-path-security.md).

Set `SitecoreSettings.Tools.CacheToolsReadOnly` to `true` to hide **Re-register** and every **Delete** action and make the tool view-only. See [The Tools page](tools.md).

## Related

- [Webhooks](webhooks.md) — configuring, registering and receiving webhooks.
- [Caching and content sync](caching-sync.md) — how the publish webhook keeps the cache fresh.
- [The Tools page](tools.md) — the container and how `/.tools` is secured.
- [Configuration settings](settings.md) — the `Webhooks` and `SyncSettings.ChangeFeed` settings.
