# Editing in Sitecore Pages
[&lt; Docs index](index.md)

One of the reasons to build on Sitecore rather than a plain CMS is the authoring experience: content editors arrange components on a page, edit field values in place, and preview the result, all inside Sitecore Pages. The Blazor SDK makes your Blazor components fully editable in Pages with almost no extra work on your part. This page explains what "editing mode" actually does so you understand the few things you do need to get right.

## Turning editing on

Editing is gated by configuration. Set the following in `SitecoreSettings` (see [Configuration settings](settings.md)):

- `EnableEditingMode: true`
- `EditingSecret` - the shared secret from your Sitecore environment's Developer Settings
- `EnvironmentHostName` - your authoring host, so the SDK can build callback and media URLs

With editing enabled, the SDK registers the editing endpoints, applies the editing CORS policy (so Sitecore Pages is allowed to frame and call your app), and writes the appropriate Content-Security-Policy headers. You typically enable editing in development and authoring environments and leave it off on public production delivery.

## How Pages talks to your app

Sitecore Pages renders your live application inside an iframe and drives it through two endpoints the SDK registers for you.

### The config (handshake) endpoint

Default path `/api/editing/config`. When Pages connects, it calls this endpoint (passing the editing `secret`, validated against `EditingSecret`) and the SDK returns:

- `components` - the list of component names your app knows about. The SDK discovers these by reflecting over every loaded assembly for public types that subclass `SitecoreComponent` (excluding the SDK's own namespace). This is how the Pages component gallery knows which renderings your head supports.
- `editMode` - `"metadata"` (see below).
- `packages` - any npm packages declared in `SitecoreSettings.EditingConfigPackages`.

The response is cached and varies by host, origin and secret.

### The render endpoint

Default path `/api/editing/render`. Pages calls this to render a specific item/version/language in editing context. The SDK validates the secret and the route, then redirects to the actual page URL carrying the editing query parameters, so the page renders through the normal routing pipeline with editing turned on.

### Media paths

Classic media paths - `/-/media/…`, `/~/media/…` and `/-/jssmedia/…`, common in content migrated from Sitecore XP, typed by hand, or built from an item path in cached data - answer on every host:

| Host | Response |
| - | - |
| Editing host (`EnableEditingMode = true` with an `EditingSecret`) | The image itself, served by the editing host from unpublished content. Visitors do not need a CM login. See [Unpublished images on an editing host](#unpublished-images-on-an-editing-host). |
| Editing host without an `EditingSecret` | `302` to the authoring host (`https://{EnvironmentHostName}/-/media/…`), which asks for a CM login. Not cached. |
| Delivery host | `302` to `{Media:EdgeMediaBaseUrl}/media/…`, the published Edge media URL. The path and query string (for example `h`, `w`) pass through unchanged. Cached for an hour. Returns `404` when `EdgeMediaBaseUrl` is not set. Unpublished media is not reachable: Edge returns `404`. |

Example: `https://www.example.com/-/media/Project/site/imgs/logo.png?w=420` redirects to `https://edge.sitecorecloud.io/<tenant>/media/Project/site/imgs/logo.png?w=420`.

ID-form paths (`/-/media/{guid}.ashx`) resolve on an editing host. On a delivery host they are not resolved: publishing rewrites them in rich text, and a hand-typed one returns `404` from Edge.

### Unpublished images on an editing host

The CM only serves unpublished media to a logged-in author, or to a request carrying a signature (`tt`, `ttc`) the CM issued for that one media item. A signature expires after `Media.UrlSignatureExpirationTimeout` on the CM, 10 minutes by default, and covers every size of that item.

For each classic media path request, the editing host:

1. Asks Preview GraphQL for the media item's URL, which the CM returns signed. The item is looked up by its path under `/sitecore/media library/`, then with dashes read as spaces, or by ID for ID-form paths.
1. Fetches the image from the CM with that signature and the request's own query string, so `w`, `h` and `hash` behave as they do on the CM: a size the CM signed with `hash` is resized by the CM, and resize parameters without a `hash` return the original.
1. Serves the image with `Cache-Control: private, no-cache`.

When the media item is not found, or the CM does not return an image, the request falls back to the `302` to the authoring host.

Set `Media:PreviewImageCacheTimeout` to keep fetched images on disk under `SyncSettings:DataPath/PreviewImages`, so each image and size is fetched from the CM once per timeout for every visitor. Cached images carry an `ETag`, so browsers revalidate with a `304`. Expired images are removed at startup and every 24 hours. With the default of zero, every request fetches the image from the CM. Inspect and remove cached images on the [Image cache](tools-image-cache.md) tab of the Tools page.

Editing hosts do not cache page layouts: preview Edge signs media URLs (`ttc`, `tt`) and the signature expires after a few minutes, so every page is fetched fresh. See [Caching and content sync](caching-sync.md).

### Hand-typed media URLs

A media path typed into a rich-text field or an external General Link is not a media item reference, so Sitecore does not publish the media with the page. While editing, the SDK lists any such URL on the page in a banner at the top of the window, so authors can replace each one with a media item reference before publishing. URLs Sitecore generated for a media item reference carry `ttc` and `tt` signing parameters and are not listed.

The banner renders through the `SitecoreEditingNotices` section outlet (see [Installation](installation.md)).

## Metadata editing mode

Older Sitecore headless editing injected editing "chrome" markup directly into the rendered HTML. SitecoreAI uses the newer **metadata editing mode** instead: your page renders as clean, production HTML, and the editor overlays its controls by reading metadata the SDK emits. The handshake reports `editMode: "metadata"` to tell Pages to use this approach.

The practical upshot is good news: the HTML your components produce in editing mode is essentially the same HTML they produce live. You don't write separate "edit" and "view" markup.

For metadata mode to work, the SDK emits a small block of editing state into the page - the canvas state (item id, version, site, language, device, page mode, variant) and a verification token - plus any client scripts Sitecore needs. This is rendered by the `SitecoreEditingScripts` component into the `SitecoreEditingScripts` section outlet, and only when the page is being rendered in editing context. Because the SDK handles this automatically inside its page renderer, all you have to do is make sure your `App.razor` includes the outlet:

```html
<SectionOutlet SectionName="SitecoreEditingScripts" />
```

See [Routing](routing.md) for the full document template.

## Field-level editing: the Sc components

In-place field editing is handled by the `Sc*` field components (`ScText`, `ScRichText`, `ScImage`, `ScLink`, and so on - see [Authoring-enabled components](authoring-enabled-components.md)). Each one renders editing chrome around its field when the page is in editing mode, so an author can click the field and edit it directly. This is driven by the shared `ScEditingChrome` component, which understands three kinds of editable region:

| Chrome type | Wraps |
| - | - |
| `Field` | An individual editable field (used by every `Sc*` field component). |
| `Rendering` | A component instance, so it can be selected, moved or deleted. |
| `Placeholder` | A placeholder, so components can be inserted into it. |

You get all of this for free by:

- Binding fields to `IField`-typed model properties (e.g. `RichTextField`, `ImageField`) rather than raw strings, and
- Rendering them through the `Sc*` components rather than emitting the value yourself.

If you render a field value directly (for example `@Model.Text?.Value`), it will display correctly but will **not** be editable in Pages. The Starter Kit's components often branch on `IsEditing` to show an editable `Sc*` component in the editor and a leaner output live - see `Title.razor` for an example.

## Empty placeholders and components

In editing mode, the placeholder component renders the empty-placeholder chrome so authors can drop components into a placeholder that has no content yet. If Pages references a component your head doesn't have a Blazor type for, the SDK renders a small placeholder marker (`SitecoreEmptyComponent`) naming the missing component, rather than failing - which makes it obvious in the editor that a component still needs building.

## A checklist for editable components

- Inherit from `SitecoreComponent<TModel>` (or `SitecoreTemplate<TModel>` for page templates).
- Type editable fields as Edge Content SDK field types (`RichTextField`, `ImageField`, `HyperlinkField`, …).
- Render fields with the matching `Sc*` component.
- Render child content areas with `<ScPlaceholder Name="…" />`.
- Make sure `App.razor` has the `SitecoreEditingScripts` outlet.
- Mark the component's root element with `data-componentid="@Id"`, not `id="@Id"`. The rendering chrome already uses the rendering ID as its `id` (see [Code analyzers](analyzers.md#pwsdk001)).

Do those six things and your component is fully authorable in Sitecore Pages.

## Next steps

Continue with [Working with GraphQL](graphql.md).
