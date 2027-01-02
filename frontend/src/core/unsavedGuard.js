import { useLayoutEffect } from 'react'

// Garde d'une saisie non enregistrée (chantier F15, constat 39) : avant de quitter une saisie
// modifiée — lien de l'application, palette « Aller à », déconnexion, fermeture ou
// rechargement de l'onglet —, l'utilisateur confirme. #942 : plusieurs saisies peuvent être
// modifiées à la fois (une boîte d'étape ouverte sur une fiche modifiée) ; la garde compte
// celles qui sont actives, et la fermeture de l'une ne lève pas celle des autres.
let active = 0
// #942 (partie 2) : une saisie posée dans un onglet démonté au changement (commentaire, analyse)
// se perd aussi en changeant d'onglet ; celle de l'onglet Informations, gardé monté, non.
let inTabs = 0
const QUESTION = 'Des modifications ne sont pas enregistrées. Quitter la fiche sans les enregistrer ?'
const DISCARD = 'La saisie n’est pas enregistrée. Fermer sans l’enregistrer ?'
const TAB = 'La saisie de cet onglet n’est pas enregistrée. Changer d’onglet sans l’enregistrer ?'

/** Peut-on quitter la page ? Demande confirmation si une saisie n'est pas enregistrée. */
export const confirmLeave = () => active === 0 || window.confirm(QUESTION)

/** Peut-on fermer une boîte dont la saisie est commencée (`started`) ? */
export const confirmDiscard = (started) => !started || window.confirm(DISCARD)

/** Peut-on changer d'onglet ? Demande confirmation si la saisie d'un onglet démonté serait perdue. */
export const confirmTabChange = () => inTabs === 0 || window.confirm(TAB)

/** Un lien interne vers une autre page, ouvert dans cet onglet. */
function leaving(event) {
  if (event.defaultPrevented || event.button !== 0 || event.metaKey || event.ctrlKey || event.shiftKey || event.altKey) return false
  const a = event.target instanceof Element ? event.target.closest('a[href]') : null
  if (!a || (a.target && a.target !== '_self') || a.hasAttribute('download')) return false
  const url = new URL(a.href, window.location.href)
  return url.origin === window.location.origin && url.pathname !== window.location.pathname
}

// Un seul jeu d'écouteurs pour toutes les saisies actives : une seule question par départ.
const click = (e) => { if (leaving(e) && !confirmLeave()) { e.preventDefault(); e.stopPropagation() } }
const unload = (e) => { e.preventDefault(); e.returnValue = '' }

/**
 * Active la garde tant que `on` est vrai ; `inTab` : la saisie vit dans un onglet qui se démonte
 * quand on en change (`confirmTabChange`). Posée et levée dans la même validation du rendu
 * (`useLayoutEffect`) : l'état de la garde suit exactement ce que l'écran annonce.
 */
export function useUnsavedGuard(on, inTab = false) {
  useLayoutEffect(() => {
    if (!on) return undefined
    active += 1
    if (inTab) inTabs += 1
    if (active === 1) {
      // En capture sur le document : avant le routeur, qui naviguerait sinon.
      document.addEventListener('click', click, true)
      window.addEventListener('beforeunload', unload)
    }
    return () => {
      active -= 1
      if (inTab) inTabs -= 1
      if (active === 0) {
        document.removeEventListener('click', click, true)
        window.removeEventListener('beforeunload', unload)
      }
    }
  }, [on, inTab])
}
