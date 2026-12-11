// Sets the browser tab/window title. Does nothing if it is already correct,
// so the title is never cleared and re-set between navigations.
export function setTitle(title) {
    if (document.title !== title) {
        document.title = title;
    }
}
