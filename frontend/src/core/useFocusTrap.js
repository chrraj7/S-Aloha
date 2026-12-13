import { useEffect } from 'react'

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), '
  + 'textarea:not([disabled]), summary, [tabindex]:not([tabindex="-1"])'

// Open dialogs, from the oldest to the most recent: only the last one, the one on top, holds the focus.
const open = []

/** Is this dialog the one on top? */
export const isTopBox = ref => open.length === 0 || open[open.length - 1] === ref

/**
 * Does this Escape press close this dialog? Yes if it is the one on top and the key has not already been used:
 * the palette, which handles it in its field, closes before the event reaches the dialog it covered.
 */
export const closesBox = (e, ref) => e.key === 'Escape' && !e.defaultPrevented && isTopBox(ref)

/**
 * Keeps the keyboard focus inside a modal dialog: Tab and Shift+Tab loop within it, and a
 * tab press coming from elsewhere brings it back. Without this, `aria-modal` announces a modal while the
 * keyboard acts on the veiled page behind. `ref`: the dialog's element.
 *
 * Two dialogs on top of each other (the palette open during a step dialog, a confirmation over a
 * dialog): only the top dialog's trap acts; when it closes, the one below takes over again.
 */
export default function useFocusTrap(ref) {
  useEffect(() => {
    open.push(ref)
    const onKey = e => {
      const box = ref.current
      if (e.key !== 'Tab' || !box || open[open.length - 1] !== ref) return
      const items = [...box.querySelectorAll(FOCUSABLE)]
      if (items.length === 0) { e.preventDefault(); return }
      const first = items[0], last = items[items.length - 1], active = document.activeElement
      if (!box.contains(active)) { e.preventDefault(); (e.shiftKey ? last : first).focus() }
      else if (e.shiftKey && active === first) { e.preventDefault(); last.focus() }
      else if (!e.shiftKey && active === last) { e.preventDefault(); first.focus() }
    }
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('keydown', onKey)
      const i = open.lastIndexOf(ref)
      if (i >= 0) open.splice(i, 1)
    }
  }, [ref])
}
