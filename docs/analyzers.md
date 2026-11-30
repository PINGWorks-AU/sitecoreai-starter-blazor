# Code analyzers
[&lt; Docs index](index.md)

The SDK package includes Roslyn analyzers that flag Razor and C# patterns that build cleanly but break in Sitecore Pages. They run automatically in every project that references the SDK, and their warnings show in build output and the IDE error list. There is nothing to install or configure.

| Rule | Severity | Flags |
| - | - | - |
| [PWSDK001](#pwsdk001) | Warning | `id="@Id"` on a component's markup |

Each warning links back to its section on this page.

## PWSDK001

**Component Id used as an element id**

In editing mode, Sitecore wraps each component in `<code>` chrome markers whose `id` is the rendering ID, which is the value of `SitecoreComponent.Id` (`@Id`). Using `id="@Id"` on your own markup creates a duplicate ID, so `getElementById` finds the marker instead of your element. Scripts that look up the component this way, such as a [ComponentScript](component-script.md) module that receives `@Id` as its `Arg`, do nothing in Pages and work everywhere else.

### What it flags

Any element attribute named `id` (in any case) whose whole value is the `Id` property of `SitecoreComponent`:

```razor
<div id="@Id">
<div id="@(Id)">
<div ID=@Id>
```

A value that only contains `Id`, such as `id="carousel-@Id"`, does not collide and is not flagged.

### How to fix it

Mark the element with a data attribute instead, and select it by that attribute:

```razor
<div data-componentid="@Id" class="carousel">
    @* ... *@
</div>
<ComponentScript Src="./UI/Components/Carousel.razor.js" Arg="@Id" />
```

```js
export function onUpdate(id) {
    const root = document.querySelector(`[data-componentid="${CSS.escape(id)}"]`);
    // ...
}
```

### Limits

The rule follows the `Id` property only where it is written directly as the attribute value. It does not see:

- `Id` copied into another variable or passed to a child component that renders it as an `id`
- attributes applied through `@attributes` splatting
- script that builds the rendering ID itself and calls `getElementById`

### Suppressing it

For a whole project, add the rule to `NoWarn` in the `.csproj`:

```xml
<PropertyGroup>
    <NoWarn>$(NoWarn);PWSDK001</NoWarn>
</PropertyGroup>
```

For specific markup, wrap it in pragmas inside Razor code blocks:

```razor
@{
#pragma warning disable PWSDK001
}
<div id="@Id">...</div>
@{
#pragma warning restore PWSDK001
}
```

`.editorconfig` severity settings do not currently apply to `.razor` files, because the warning is raised on the C# that Razor generates.
