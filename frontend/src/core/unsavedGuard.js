import { useLayoutEffect } from 'react'

// Garde d'une saisie non enregistrée (chantier F15, constat 39) : avant de quitter une fiche
// modifiée — lien de l'application, palette « Aller à », déconnexion, fermeture ou
// rechargement de l'onglet —, l'utilisateur confirme. Une seule fiche est modifiée à la fois.
let dirty = false
const QUESTION = 'Des modifications ne sont pas enregistrées. Quitter la fiche sans les enregistrer ?'

/** Peut-on quitter la page ? Demande confirmation si une saisie n'est pas enregistrée. */
export const confirmLeave = () => !dirty || window.confirm(QUESTION)

/** Un lien interne vers une autre page, ouvert dans cet onglet. */
function leaving(event) {
  if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return false
  const a = event.target instanceof Element ? event.target.closest('a[href]') : null
  if (!a || (a.target && a.target !== '_self') || a.hasAttribute('download')) return false
  const url = new URL(a.href, window.location.href)
  return url.origin === window.location.origin && url.pathname !== window.location.pathname
}

/**
 * Active la garde tant que `active` est vrai. Posée et levée dans la même validation du rendu
 * (`useLayoutEffect`) : l'état de la garde suit exactement ce que l'écran annonce.
 */
export function useUnsavedGuard(active) {
  useLayoutEffect(() => {
    if (!active) return undefined
    dirty = true
    // En capture sur le document : avant le routeur, qui naviguerait sinon.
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
