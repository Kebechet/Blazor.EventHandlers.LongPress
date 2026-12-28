[!["Buy Me A Coffee"](https://www.buymeacoffee.com/assets/img/custom_images/orange_img.png)](https://www.buymeacoffee.com/kebechet)

# Blazor.EventHandlers.LongPress
[![NuGet Version](https://img.shields.io/nuget/v/Kebechet.Blazor.EventHandlers.LongPress)](https://www.nuget.org/packages/Kebechet.Blazor.EventHandlers.LongPress/)
[![NuGet Downloads](https://img.shields.io/nuget/dt/Kebechet.Blazor.EventHandlers.LongPress)](https://www.nuget.org/packages/Kebechet.Blazor.EventHandlers.LongPress/)
[![Twitter](https://img.shields.io/twitter/url/https/twitter.com/samuel_sidor.svg?style=social&label=Follow%20samuel_sidor)](https://x.com/samuel_sidor)

> 💼 **Need a developer for a Blazor or .NET MAUI Blazor Hybrid app?** I wrote this package and contribute to .NET MAUI. [Contact me →](https://www.linkedin.com/in/samuel-sidor/)

This package contains `@onlongpress` event handler built from [John Doherty's](https://github.com/john-doherty) JS [long-press](https://github.com/john-doherty/long-press-event) 

**Motivation:** For similar functionality you can also use `oncontextmenu` what is built-in event. But it doesnt work on iOS devices. [Source](https://caniuse.com/mdn-api_element_contextmenu_event)

- Before using the JS, I renamed triggered event name from `long-press` to `longpress` to be able to use it in Blazor.
- I have also changed default show time from `1500ms` to `400ms` Based on [android longpress implementation](https://android.googlesource.com/platform/frameworks/base/+/master/core/java/android/view/ViewConfiguration.java#:~:text=public%20static%20final%20int%20DEFAULT_LONG_PRESS_TIMEOUT).
  - iOS has [500ms](https://developer.apple.com/documentation/uikit/touches_presses_and_gestures/handling_uikit_gestures/handling_long-press_gestures) 
- In case you would like to specify your custom time, you can do so by adding tag attribute with your custom time like: 
``` 
<div @onlongpress="LongPressHandler" data-long-press-delay="100"> 
```

**TIP:** For better usage experience put: `@using Blazor.EventHandlers.LongPress` into `_Imports.razor` file.

**TIP2** For combination with `@onlongpress` consider also use of [@onshortclick](https://github.com/Kebechet/Blazor.EventHandlers.ShortClick)
- ⚠️ Both packages default to 400ms, but each reads its own attribute: `data-long-press-delay` here, `data-shortclick-long-press-ms` in ShortClick. Change one and change the other with it, or a press between the two limits is both a click and a long press, or neither.
  - `data-long-press-delay` is read from the pressed element and its ancestors up to `<body>`, never from `<html>`. Where ShortClick's attribute sits on `<html>`, put this one on `<body>`.

## ⚠️ Patched until upstream ships the fix
The upstream script starts its timer when its `pointerdown` handler runs, checks it once per animation frame, and cancels it on `pointerup`. A press held for the delay but released before the timer catches up therefore raises nothing: up to about 35ms past the delay on an idle phone, and much more when the main thread is busy at the touch. Paired with ShortClick, which treats such a press as not a tap, neither a click nor a long press happens.

This package ships the script built from [upstream PR 57](https://github.com/john-doherty/long-press-event/pull/57), which raises the long press on release when the events' own timestamps say it was held for the delay. A long press raised that way still swallows the following click when its handler calls `preventDefault`.
- The patch goes away with the upstream release that contains it.
- `Hold_PastTheDelayWhileTheMainThreadWasBusyAtTheTouch_RaisesLongPressOnRelease` in `tests/Blazor.EventHandlers.LongPress.Browser.Tests` fails if an update of the script drops it.

## Text fields keep their native menu (since 2.5.2.3)
On a touch device the upstream script prevents every `contextmenu` event, so that the browser's own menu does not open over a long press. Android shows the Paste, Copy and Select all menu of a text field as the default action of that same event, so from 2.5.2 to 2.5.2.2 that menu never opened in any text field of the page. iOS raises no `contextmenu`, so it was not affected.

The package's JS initializer now ignores the script's `preventDefault` for a text field: a text `<input>`, a `<textarea>` or editable content. Everything else still has its `contextmenu` prevented.
- Your own `@oncontextmenu` on a text field still runs, and `@oncontextmenu:preventDefault` still hides the native menu. Only a `preventDefault` from a capture listener on the `document` itself has no effect there.
- `LongPressInATextField_OnATouchDevice_KeepsTheNativeMenu` in `tests/Blazor.EventHandlers.LongPress.Browser.Tests` fails if this breaks.

## ⚠️ Auto-initializers
- In previous MAUI versions [JS initializers were not working](https://github.com/dotnet/maui/issues/15201). So if you dont see text "Registering LongPress.js" in your JS console then you have to register this event handler manually in your `index.html`. At the end after blazor script put this:
```
<script defer src="_content/Kebechet.Blazor.EventHandlers.LongPress/long-press-event.min.js"></script>
<script async>
	window.onload = function () {
		console.log("Registering LongPress.js");

		Blazor.registerCustomEventType('longpress', {
			createEventArgs: event => {
				return {
					bubbles: event.bubbles,
					cancelable: event.cancelable,
					screenX: event.detail.screenX,
					screenY: event.detail.screenY,
					clientX: event.detail.clientX,
					clientY: event.detail.clientY,
					offsetX: event.detail.offsetX,
					offsetY: event.detail.offsetY,
					pageX: event.detail.pageX,
					pageY: event.detail.pageY,
					sourceElement: event.srcElement.localName,
					targetElement: event.target.localName,
					timeStamp: event.timeStamp,
					type: event.type,
				};
			}
		});
	};
</script>
```
- and then it should work as expected, except that text fields have no native menu on Android: only the initializer brings it back

## Used resources
- MSDN 
  - [docs](https://docs.microsoft.com/en-us/aspnet/core/blazor/components/event-handling?view=aspnetcore-7.0)
  - [docs](https://learn.microsoft.com/en-us/mobile-blazor-bindings/walkthroughs/hybrid-hello-world#wwwroot-static-web-assets-folder) 
- ASP.NET Core [repo](https://github.com/dotnet/aspnetcore/tree/main/src/Components/Web/src/Web)
- Fluent UI Blazor [repo](https://github.com/microsoft/fluentui-blazor/blob/1aa0e2fdd144c3b243b387d90d5a6499995436df/src/Microsoft.Fast.Components.FluentUI/wwwroot/Microsoft.Fast.Components.FluentUI.lib.module.js)

# License
This repository is licensed with the [MIT](LICENSE.txt) license.
