/**
 * Checks if an element is an input, textarea, or contenteditable.
 * Useful for preventing keyboard shortcuts from triggering when typing.
 */
export function isEditableElement(target: EventTarget | null): boolean {
  if (!(target instanceof HTMLElement)) {
    return false;
  }

  return (
    target.tagName === 'INPUT' ||
    target.tagName === 'TEXTAREA' ||
    target.isContentEditable ||
    !!target.closest('[contenteditable="true"]')
  );
}
