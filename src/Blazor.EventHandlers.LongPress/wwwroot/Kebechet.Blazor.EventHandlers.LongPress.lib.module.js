export function beforeWebStart(options, extensions) {
    beforeStart(options, extensions);
}

export function afterWebStarted(blazor) {
    afterStarted(blazor)
}

export function beforeStart(options, extensions) {
    window.addEventListener('contextmenu', ignorePreventDefaultInTextField, true);
    document.documentElement.addEventListener('contextmenu', restorePreventDefault, true);

    console.log("Injecting long-press-event.min.js");

	var element = document.createElement('script');
    element.src = "_content/Kebechet.Blazor.EventHandlers.LongPress/long-press-event.min.js";
	element.async = true;
	document.body.appendChild(element);
}

export function afterStarted(blazor) {
    console.log("Registering long-press-event.min.js");

	blazor.registerCustomEventType('longpress', {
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
}

// The <input> types that edit text. The others are activated, dragged or open a picker.
const TEXT_INPUT_TYPES = new Set(['text', 'search', 'email', 'url', 'tel', 'password', 'number']);

/*
 * Android shows the Paste, Copy and Select all menu of a text field as the default action of the field's contextmenu
 * event. On a touch device long-press-event.min.js prevents every contextmenu, text fields included, from a capture
 * listener on the document, so that menu never opened.
 *
 * A captured event goes window, document, <html>. So preventDefault does nothing from here until restorePreventDefault,
 * which is only while the document's capture listeners run. The event itself still reaches every listener, and the page's
 * own @oncontextmenu:preventDefault works, because Blazor listens on the document in the bubble phase.
 */
function ignorePreventDefaultInTextField(event) {
    if (isTextField(event.composedPath()[0])) {
        event.preventDefault = () => { };
    }
}

function restorePreventDefault(event) {
    // Removes the event's own no-op, which uncovers the browser's method again
    delete event.preventDefault;
}

function isTextField(element) {
    if (element.isContentEditable || element.localName === 'textarea') {
        return true;
    }

    return element.localName === 'input' && TEXT_INPUT_TYPES.has(element.type);
}
