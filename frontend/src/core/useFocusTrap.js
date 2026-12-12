import { useEffect } from 'react'

const FOCUSABLE = 'a[href], button:not([disabled]), input:not([disabled]):not([type="hidden"]), select:not([disabled]), '
  + 'textarea:not([disabled]), summary, [tabindex]:not([tabindex="-1"])'

// Boîtes ouvertes, de la plus ancienne à la plus récente : seule la dernière, celle du dessus, tient le focus.
const open = []

/** Cette boîte est-elle celle du dessus ? */
export const isTopBox = ref => open.length === 0 || open[open.length - 1] === ref

/**
 * Cet appui sur Échap ferme-t-il cette boîte ? Oui si elle est celle du dessus et que la touche n'a pas déjà servi :
 * la palette, qui la traite dans son champ, se referme avant que l'événement n'atteigne la boîte qu'elle couvrait.
 */
export const closesBox = (e, ref) => e.key === 'Escape' && !e.defaultPrevented && isTopBox(ref)

/**
 * Garde le focus du clavier dans une boîte modale : Tab et Maj+Tab y tournent en boucle, et une
 * tabulation partie d'ailleurs y ramène. Sans cela, `aria-modal` annonce une modale alors que le
 * clavier agit sur la page voilée derrière. `ref` : l'élément de la boîte.
 *
 * Deux boîtes l'une sur l'autre (la palette ouverte pendant une boîte d'étape, une confirmation par-dessus une
 * boîte) : seul le piège de la boîte du dessus agit ; à sa fermeture, celui du dessous reprend.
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
