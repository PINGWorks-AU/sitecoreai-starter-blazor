# Image cache
[&lt; Docs index](index.md)

The **Image cache** tool on the [Tools page](tools.md) shows the images an editing host has fetched from the CM and kept on disk, and lets you remove them. For how the editing host serves unpublished images, read [Unpublished images on an editing host](editing.md#unpublished-images-on-an-editing-host) first.

The tab appears on editing hosts only (`EnableEditingMode` with an `EditingSecret`). When `SitecoreSettings:Media:PreviewImageCacheTimeout` is zero, the disk cache is off and the tab says so.

A **Refresh** button (top right) re-reads the cache. **Clear** deletes every cached image after a confirmation; each image is fetched from the CM again the next time it is requested.

## Summary

| Field | Meaning |
| - | - |
| **Images** | Cached images on disk, counting each media item once. |
| **Size** | Total bytes on disk, across every cached size of every image. |
| **Kept for** | `PreviewImageCacheTimeout`. |
| **Folder** | The cache folder, `SyncSettings:DataPath/PreviewImages`. |
| **Last expiry sweep** | When this instance last removed expired images, and how many files and bytes it removed. The sweep runs at startup and every 24 hours. |

## Image list

The list on the left has one row per media item. A media item can be cached at several sizes (one per `w` / `h` / `hash` combination the CM signed); the row covers all of them.

| Column | Meaning |
| - | - |
| **Route** | The media path, e.g. `/-/media/Project/site/logo.png`. |
| **Data** | Total bytes across every cached size. Hover for the number of sizes. |
| **Expiry** | When the first of its cached sizes expires. Hover for the UTC time. |

- Click a column heading to sort by it; click again to reverse the order.
- **Search** matches the route, ignoring case. The list shows the first 200 matches in the current sort order; the count shows every match.
- With a search entered, **Remove N matching** deletes every size of every match after a confirmation, for example every image under one media folder.

## Selecting images

- **Click** a row to select that image alone.
- **Ctrl+click** (**Cmd+click** on macOS) adds a row to the selection, or removes it.
- **Shift+click** selects every row between the last row clicked and this one.

With one image selected, the panel on the right shows its data, number of cached sizes, when it was last stored, when it first expires (UTC), and a preview.

With several selected, the panel shows how many are selected, their total data and number of cached sizes, and a tile for each image.

**Remove** deletes every cached size of the selected images. Removing more than one asks for confirmation. Removing an image does not change the CM: the next request fetches it again with a fresh signature.

The remove and clear actions are hidden when `SitecoreSettings.Tools.CacheToolsReadOnly` is `true` — see [The Tools page](tools.md).

## Related

- [Editing in Sitecore Pages](editing.md#media-paths) — how classic media paths are served on each host.
- [Configuration settings](settings.md) — `SitecoreSettings.Media`.
- [The Tools page](tools.md) — access control and the `Tools` settings.
