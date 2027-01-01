import React, { useEffect, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api } from '../../api'
import { dateTimeFr } from '../fields'
import { hrefOf } from '../itemTypes'
import useDismiss from '../useDismiss'

const Bell = () => (
  <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round"
    strokeLinejoin="round" aria-hidden><path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9" /><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0" /></svg>
)

const PERIOD = 60000
const EMPTY = { unread: 0, items: [] }

/**
 * Lecture partagée par les cloches montées ensemble (barre latérale et barre mobile du gabarit) : une requête à
 * l'ouverture, puis chaque minute tant que l'onglet est visible, et au retour sur l'onglet si la dernière lecture date
 * de plus d'une minute, comme `useLive` (#962 : deux lectures par minute, onglet caché compris). Quand la dernière cloche
se démonte (déconnexion, sans rechargement), tout est oublié et `gen` change : la cloche du compte suivant part vide, et
une lecture du compte précédent qui répondrait ensuite n'est ni affichée ni reprise.
 */
const shared = { data: EMPTY, subscribers: new Set(), timer: null, last: 0, pending: null, gen: 0 }

function refresh(reuse = true) {
  if (!api.notifications?.list) return Promise.resolve()
  if (reuse && shared.pending) return shared.pending
  shared.last = Date.now()
  const gen = shared.gen
  const mine = api.notifications.list()
    .then(d => { if (gen !== shared.gen) return; shared.data = d; shared.subscribers.forEach(f => f(d)) }, () => {})
    .finally(() => { if (shared.pending === mine) shared.pending = null })
  shared.pending = mine
  return mine
}

const onVisible = () => { if (!document.hidden && Date.now() - shared.last >= PERIOD) refresh() }

function subscribe(f) {
  shared.subscribers.add(f)
  if (shared.subscribers.size === 1) {
    refresh()
    shared.timer = setInterval(() => { if (!document.hidden) refresh() }, PERIOD)
    document.addEventListener('visibilitychange', onVisible)
  }
  return () => {
    shared.subscribers.delete(f)
    if (shared.subscribers.size > 0) return
    clearInterval(shared.timer)
    document.removeEventListener('visibilitychange', onVisible)
    Object.assign(shared, { data: EMPTY, last: 0, pending: null, gen: shared.gen + 1 })
  }
}

/**
 * Cloche des notifications (SOC-21) : compteur des non lues, liste des dernières ;
 * ouvrir une notification la marque lue et mène à la fiche. Relue chaque minute, onglet visible. Le panneau se ferme par la cloche,
 * par Échap (le focus revient à la cloche) ou par un clic ailleurs, comme les menus du rail.
 * `placement` : « side » (pied de la barre latérale) ou « top » (barre mobile).
 */
export default function NotificationBell({ placement = 'side', onNavigate }) {
  const [data, setData] = useState(shared.data)
  const [open, setOpen] = useState(false)
  const [actionError, setActionError] = useState('')
  const nav = useNavigate()
  const box = useRef(null)
  const bell = useRef(null)
  useDismiss(open, box, reason => { setOpen(false); setActionError(''); if (reason === 'escape') bell.current?.focus() })
  // Après un geste (notification ouverte, tout marquer lu), une lecture neuve : celle en cours peut précéder le geste.
  const load = () => refresh(false)
  useEffect(() => subscribe(setData), [])

  const go = (n) => {
    const done = () => { setOpen(false); setActionError(''); onNavigate?.(); nav(hrefOf(n.targetType, n.targetId)); load() }
    n.read ? done() : api.notifications.read(n.id).then(done).catch(done)
  }
  const readAll = () => {
    setActionError('')
    return api.notifications.readAll().then(load).catch(e => setActionError(e?.message || 'Impossible de marquer les notifications comme lues.'))
  }
  const label = data.unread ? `Notifications : ${data.unread} non lue(s)` : 'Notifications'

  return (
    <div className={'notif ' + placement} ref={box}>
      <button ref={bell} className="notif-btn" onClick={() => setOpen(o => { setActionError(''); return !o })} aria-label={label} title={label} aria-expanded={open}>
        <Bell />{data.unread > 0 && <span className="notif-count">{data.unread > 99 ? '99+' : data.unread}</span>}
      </button>
      {open && (
        <div className="notif-panel" role="dialog" aria-label="Notifications">
          <div className="notif-head">
            <b>Notifications</b>
            {data.unread > 0 && <button className="btn ghost small" onClick={readAll}>Tout marquer lu</button>}
          </div>
          {actionError && <p className="error" role="alert">{actionError}</p>}
          {data.items.length === 0 && <p className="muted notif-empty">Rien de nouveau.</p>}
          <ul>
            {data.items.map(n => (
              <li key={n.id} className={n.read ? '' : 'unread'}>
                <button onClick={() => go(n)}>
                  <span className="notif-event">{n.event}</span>
                  <span className="notif-title"><b>{n.reference}</b> {n.title}</span>
                  <span className="notif-meta">{n.actorDisplayName} · {dateTimeFr(n.createdAt)}</span>
                </button>
              </li>))}
          </ul>
        </div>
      )}
    </div>
  )
}
