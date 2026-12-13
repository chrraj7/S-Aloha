import { useLayoutEffect } from 'react'

// Guard for unsaved input (F15 work, finding 39): before leaving a changed
// record — application link, "Go to" palette, sign-out, closing or
// reloading the tab —, the user confirms. Only one record is changed at a time.
let dirty = false
const QUESTION = 'Some changes are not saved. Leave the record without saving them?'

/** Can the page be left? Asks for confirmation if some input is not saved. */
export const confirmLeave = () => !dirty || window.confirm(QUESTION)

/** An internal link to another page, opened in this tab. */
function leaving(event) {
  if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return false
  const a = event.target instanceof Element ? event.target.closest('a[href]') : null
  if (!a || (a.target && a.target !== '_self') || a.hasAttribute('download')) return false
  const url = new URL(a.href, window.location.href)
  return url.origin === window.location.origin && url.pathname !== window.location.pathname
}

/**
 * Enables the guard as long as `active` is true. Set and lifted in the same render commit
 * (`useLayoutEffect`): the guard's state follows exactly what the screen announces.
 */
export function useUnsavedGuard(active) {
  useLayoutEffect(() => {
    if (!active) return undefined
    dirty = true
    // In capture on the document: before the router, which would navigate otherwise.
    const click = (e) => { if (leaving(e) && !confirmLeave()) { e.preventDefault(); e.stopPropagation() } }
    const unload = (e) => { e.preventDefault(); e.returnValue = '' }
    document.addEventListener('click', click, true)
    window.addEventListener('beforeunload', unload)
    return () => {
      dirty = false
      document.removeEventListener('click', click, true)
      window.removeEventListener('beforeunload', unload)
    }
  }, [active])
}
