import { useEffect } from 'react'

/**
 * Ferme un menu ou un panneau ouvert par Échap ou par un clic ailleurs (menus du rail, cloche des notifications).
 * `ref` : l'élément qui contient le bouton et le panneau — un clic dedans ne ferme rien ; `close(reason)` reçoit
 * « escape » ou « outside », pour rendre le focus au bouton quand c'est le clavier qui ferme.
 */
export default function useDismiss(open, ref, close) {
  useEffect(() => {
    if (!open) return undefined
    const outside = (e) => { if (!ref.current?.contains(e.target)) close('outside') }
    const escape = (e) => { if (e.key === 'Escape') close('escape') }
    document.addEventListener('mousedown', outside)
    document.addEventListener('keydown', escape)
    return () => { document.removeEventListener('mousedown', outside); document.removeEventListener('keydown', escape) }
  }, [open])   // eslint-disable-line react-hooks/exhaustive-deps
}
