import { useEffect } from 'react'

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), '
  + 'textarea:not([disabled]), summary, [tabindex]:not([tabindex="-1"])'

/**
 * Garde le focus du clavier dans une boîte modale : Tab et Maj+Tab y tournent en boucle, et une
 * tabulation partie d'ailleurs y ramène. Sans cela, `aria-modal` annonce une modale alors que le
 * clavier agit sur la page voilée derrière. `ref` : l'élément de la boîte.
 */
export default function useFocusTrap(ref) {
  useEffect(() => {
    const onKey = e => {
      const box = ref.current
      if (e.key !== 'Tab' || !box) return
      const items = [...box.querySelectorAll(FOCUSABLE)]
      if (items.length === 0) { e.preventDefault(); return }
      const first = items[0], last = items[items.length - 1], active = document.activeElement
      if (!box.contains(active)) { e.preventDefault(); (e.shiftKey ? last : first).focus() }
      else if (e.shiftKey && active === first) { e.preventDefault(); last.focus() }
      else if (!e.shiftKey && active === last) { e.preventDefault(); first.focus() }
    }
    document.addEventListener('keydown', onKey)
    return () => document.removeEventListener('keydown', onKey)
  }, [ref])
}
