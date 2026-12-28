export function beforeWebStart(options, extensions) {
    beforeStart(options, extensions);
}

export function afterWebStarted(blazor) {
    afterStarted(blazor)
}

export function beforeStart(options, extensions) {
    window.addEventListener('contextmenu', keepNativeMenuOfTextField, true);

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

// The <input> types a press activates or drags. Every other type edits text.
const NON_TEXT_INPUT_TYPES = new Set(['button', 'submit', 'reset', 'image', 'checkbox', 'radio', 'file', 'color', 'range']);

/*
 * Android shows the Paste, Copy and Select all menu of a text field as the default action of the field's contextmenu
 * event. On a touch device long-press-event.min.js prevents every contextmenu, text fields included, from a capture
 * listener on the document, so that menu never opened. The window comes before the document in the capture phase, so
 * stopping the event here keeps it from that listener and leaves its default action alone.
 *
 * Without touch the script does not prevent the event, it only ends the press in progress, so it still gets it there.
 */
function keepNativeMenuOfTextField(event) {
    const isTouch = 'ontouchstart' in window;

    if (isTouch && isTextField(event.composedPath()[0])) {
        event.stopPropagation();
    }
}

function isTextField(element) {
    if (element.isContentEditable || element.localName === 'textarea') {
        return true;
    }

    return element.localName === 'input' && !NON_TEXT_INPUT_TYPES.has(element.type);
}
