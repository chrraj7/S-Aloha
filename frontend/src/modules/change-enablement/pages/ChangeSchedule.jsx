import React, { useEffect, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import useManagesPerimeter from '../../../core/useManagesPerimeter'
import { calendarLongFr, dateTimeFr, dayOf, fromZonedInput, shiftDay, startOfDay, todayIso, weekdayOf, zoneLabel } from '../../../core/fields'
import { fold } from '../../../core/navigation'
import { Kpi } from '../../../core/pages/reporting/charts'
import { changeConfig } from '../config'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Loading from '../../../core/components/Loading'
import { IconFreeze } from '../../../core/components/icons'
import { ChangePanel, DayGrid, Timeline, WeekList } from './ScheduleViews'

/** Lundi de la semaine d'un jour du calendrier `AAAA-MM-JJ` (clé de regroupement) ; les semaines sont celles de l'organisation (ORG-12). */
const mondayOf = day => shiftDay(day, -((weekdayOf(day) + 6) % 7))

/**
 * CHG-25 : périodes de gel — aucun changement (sauf urgent) ne s'y planifie. Lues par tous,
 * tenues par les gestionnaires.
 */
export function Freezes({ onChanged }) {
  const [items, setItems] = useState([])
  const [f, setF] = useState({ start: '', end: '', reason: '' })
  const [error, setError] = useState('')
  const manager = useManagesPerimeter()
  const load = () => Promise.resolve().then(() => api.changeFreezes.list()).then(setItems).catch(() => setItems([]))
  useEffect(() => { load() }, [])
  // ORG-14 : début et fin saisis à l'heure de l'organisation.
  const add = () => api.changeFreezes.create({ start: fromZonedInput(f.start), end: fromZonedInput(f.end), reason: f.reason })
    .then(() => { setF({ start: '', end: '', reason: '' }); setError(''); load(); onChanged?.() }).catch(e => setError(e.message))
  // #943 : le retrait d'une période de gel se confirme, la période nommée.
  const remove = x => confirmAction({ title: `Retirer la période de gel « ${x.reason} » ?`,
    body: `Du ${dateTimeFr(x.start)} au ${dateTimeFr(x.end)}, les changements pourront de nouveau s’y planifier.`, confirmLabel: 'Retirer', danger: true })
    .then(ok => ok && api.changeFreezes.remove(x.id).then(() => { load(); onChanged?.() }).catch(e => setError(e.message)))
  if (!manager && items.length === 0) return null
  return (
    <div className="card freeze-card">
      <h3 className="card-title tight">Périodes de gel</h3>
      <p className="muted small gap-below-sm">Aucun changement ne s'y planifie, sauf urgent.</p>
      {items.length === 0 && <p className="muted small">Aucune période de gel à venir.</p>}
      {items.map(x => (
        <p key={x.id} className="freeze-item">
          <IconFreeze size={14} className="inline-icon" /> <b>{x.reason}</b> : du {dateTimeFr(x.start)} au {dateTimeFr(x.end)}
          {manager && <> <button className="btn ghost small danger" onClick={() => remove(x)}>Retirer</button></>}</p>))}
      {manager && (
        <div className="row3 freeze-form">
          <div className="field"><label htmlFor="freeze-start">Début</label>
            <input id="freeze-start" type="datetime-local" value={f.start} onChange={e => setF({ ...f, start: e.target.value })} aria-describedby="freeze-zone" /></div>
          <div className="field"><label htmlFor="freeze-end">Fin</label>
            <input id="freeze-end" type="datetime-local" value={f.end} onChange={e => setF({ ...f, end: e.target.value })} aria-describedby="freeze-zone" />
            <small className="field-hint" id="freeze-zone">Début et fin à l’{zoneLabel()}.</small></div>
          <div className="field"><label htmlFor="freeze-reason">Motif</label>
            <input id="freeze-reason" value={f.reason} onChange={e => setF({ ...f, reason: e.target.value })} placeholder="Clôture comptable, fêtes…" /></div>
          <button className="btn" onClick={add} disabled={!f.start || !f.end || !f.reason.trim()}>Ajouter la période de gel</button>
        </div>)}
      <Notice tone="error">{error}</Notice>
    </div>
  )
}

const WEEKS = 5
const overlaps = (aStart, aEnd, bStart, bEnd) => aStart < bEnd && bStart < aEnd
const at = d => new Date(d).getTime()
/** Fin d'un créneau : la fin planifiée, sinon une heure après le début, comme le calcul des conflits (CHG-09). */
const endOf = c => (c.plannedEnd ? at(c.plannedEnd) : at(c.plannedStart) + 3600e3)
const count = (n, one, many) => `${n} ${n > 1 ? many : one}`

const VIEWS = [['', 'Calendrier', DayGrid], ['frise', 'Frise', Timeline], ['liste', 'Liste', WeekList]]

/**
 * Calendrier des changements (CHG-08, CHG-09, CHG-25) : cinq semaines à partir de la semaine choisie (`?du=`), navigables
 * (constat 32 de l'audit du 2026-11-30), lues en grille de jours, en frise ou en liste (`?vue=`). Les quatre tuiles et les
 * filtres se gardent dans l'adresse. Les périodes de gel sont posées sur les jours qu'elles couvrent, et un changement non
 * urgent qui tombe dans un gel est signalé (constat 33), comme un conflit de CI. Le détail d'un changement s'ouvre à côté.
 */
export default function ChangeSchedule() {
  const [params, setParams] = useSearchParams()
  // Semaines de l'organisation : jours du calendrier `AAAA-MM-JJ`, bornées à minuit, heure de l'organisation (ORG-12).
  const today = todayIso()
  const thisWeek = mondayOf(today)
  const du = params.get('du')
  const asked = /^\d{4}-\d{2}-\d{2}$/.test(du ?? '') && !Number.isNaN(Date.parse(du)) ? mondayOf(du) : null
  const start = asked ?? shiftDay(thisWeek, -7)
  const end = shiftDay(start, 7 * WEEKS)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)
  const [freezesOpen, setFreezesOpen] = useState(false)
  const [selectedId, setSelectedId] = useState(null)
  const opener = useRef(null)
  const searchRef = useRef(null)
  const manager = useManagesPerimeter()
  useEffect(() => {
    let live = true
    setData(null)
    setError('')
    const [from, to] = [startOfDay(start).toISOString(), startOfDay(end).toISOString()]
    Promise.all([api.changes.schedule(from, to), api.changeFreezes.list(from, to)])
      .then(([items, freezes]) => { if (live) setData({ items, freezes }) })
      .catch(e => { if (live) setError(e.message) })
    return () => { live = false }
  }, [start, version])   // eslint-disable-line react-hooks/exhaustive-deps

  const set = (entries, options) => setParams(p => {
    const next = new URLSearchParams(p)
    for (const [key, value] of Object.entries(entries)) { if (value) next.set(key, value); else next.delete(key) }
    return next
  }, options)
  const go = d => { setSelectedId(null); set({ du: d && d !== shiftDay(thisWeek, -7) ? d : '' }) }
  const [quick, type, risk, alerts, query] = ['filtre', 'type', 'risque', 'alertes', 'q'].map(k => params.get(k) ?? '')
  const [view, , View] = VIEWS.find(([key]) => key === (params.get('vue') ?? '')) ?? VIEWS[0]
  const filtered = !!(quick || type || risk || alerts || query.trim())
  const reset = () => set({ filtre: '', type: '', risque: '', alertes: '', q: '' })

  const freezes = data?.freezes ?? []
  const all = (data?.items ?? []).map(c => {
    const crossed = freezes.filter(f => overlaps(at(c.plannedStart), endOf(c), at(f.start), at(f.end)))
    // Aucun gel ne retient un urgent, qui peut s'y planifier (CHG-25).
    return { ...c, cis: c.cis ?? [], crossed, frozen: c.changeType === 'Urgent' ? [] : crossed, from: at(c.plannedStart), to: endOf(c) }
  })
  const inConflict = c => c.conflicts.length > 0
  const isFrozen = c => c.frozen.length > 0
  const isHigh = c => c.risk === 'Élevé' || c.changeType === 'Urgent'
  const quicks = { conflits: inConflict, gel: isFrozen, risque: isHigh }
  const wanted = fold(query.trim())
  const shown = all.filter(c => (!quicks[quick] || quicks[quick](c)) && (!type || c.changeType === type) && (!risk || c.risk === risk)
    && (!alerts || inConflict(c) || isFrozen(c))
    && fold([c.reference, c.title, c.ownerDisplayName, ...c.cis.flatMap(x => [x.reference, x.title])].join(' ')).includes(wanted))

  const weeks = Array.from({ length: WEEKS }, (_, i) => {
    const from = shiftDay(start, 7 * i)
    const days = Array.from({ length: 7 }, (_, k) => {
      const day = shiftDay(from, k)
      return { day, from: startOfDay(day).getTime(), to: startOfDay(shiftDay(day, 1)).getTime() }
    })
    const span = { from: days[0].from, to: days[6].to }
    const covers = x => overlaps(x.from, x.to, span.from, span.to)
    return {
      monday: from, current: from === thisWeek, days, ...span, items: shown.filter(covers),
      // En liste, un changement se lit une fois : dans la semaine où il commence, ou la première s'il a commencé avant elle.
      starting: shown.filter(c => { const monday = mondayOf(dayOf(c.plannedStart)); return (monday < start ? start : monday) === from }),
      freezes: freezes.map(f => ({ ...f, from: at(f.start), to: at(f.end) })).filter(covers),
    }
  })
  const selected = all.find(c => c.id === selectedId)
  const select = (id, el) => { opener.current = el; setSelectedId(id === selectedId ? null : id) }
  const close = () => { setSelectedId(null); (opener.current?.isConnected ? opener.current : searchRef.current)?.focus() }
  const tally = t => all.filter(c => c.changeType === t).length
  const tile = (key, label, test, sub) => {
    const n = data && all.filter(test).length
    return <Kpi value={n} label={label} sub={sub} pressed={quick === key} onSelect={() => set({ filtre: quick === key ? '' : key })} />
  }

  return (
    <>
      <div className="page-head schedule-head">
        <div>
          <h1 className="page-title">Calendrier des changements</h1>
          <p className="page-sub">Changements planifiés (hors rejetés), conflits de CI et périodes de gel, sur cinq semaines.</p>
        </div>
        <div className="toolbar schedule-actions">
          {/* CHG-25 : les gestionnaires posent et retirent les gels ; tout le monde les voit sur les jours. */}
          {manager && <button type="button" className="btn ghost" aria-expanded={freezesOpen} aria-controls="schedule-freezes" onClick={() => setFreezesOpen(o => !o)}>Gérer les périodes de gel</button>}
          <Link className="btn" to="/changes?nouveau=1">{changeConfig.createLabel}</Link>
        </div>
      </div>
      {manager && freezesOpen && <div id="schedule-freezes"><Freezes onChanged={() => setVersion(v => v + 1)} /></div>}

      <div className="kpi-row schedule-kpis" role="group" aria-label="Changements des cinq semaines, à filtrer">
        {tile('', 'Planifiés', () => true, `${count(tally('Normal'), 'normal', 'normaux')} · ${tally('Standard')} standard · ${count(tally('Urgent'), 'urgent', 'urgents')}`)}
        {tile('conflits', 'En conflit de CI', inConflict, 'Créneaux qui se chevauchent')}
        {tile('gel', 'Dans un gel', isFrozen, 'Hors urgents, permis pendant un gel')}
        {tile('risque', 'Risque élevé ou urgent', isHigh, 'À examiner en premier')}
      </div>

      <div className="card schedule-tools">
        <div className="schedule-bar">
          <nav className="schedule-nav" aria-label="Semaines affichées">
            <button type="button" className="btn ghost small" aria-label={`${WEEKS} semaines plus tôt`} onClick={() => go(shiftDay(start, -7 * WEEKS))}>← {WEEKS} sem.</button>
            <button type="button" className="btn ghost small" onClick={() => go(null)}>Semaine en cours</button>
            <button type="button" className="btn ghost small" aria-label={`${WEEKS} semaines plus tard`} onClick={() => go(shiftDay(start, 7 * WEEKS))}>{WEEKS} sem. →</button>
            <span className="small" aria-live="polite">Du {calendarLongFr(start)} au {calendarLongFr(shiftDay(end, -1))}</span>
          </nav>
          <div className="schedule-switch" role="group" aria-label="Affichage">
            {VIEWS.map(([key, label]) => (
              <button type="button" key={label} aria-pressed={view === key} onClick={() => set({ vue: key })}>{label}</button>))}
          </div>
        </div>
        <div className="schedule-bar schedule-filters">
          <input ref={searchRef} type="search" aria-label="Rechercher un changement" placeholder="Référence, titre, CI ou responsable" value={query}
            onChange={e => set({ q: e.target.value }, { replace: true })} />
          <select aria-label="Type" value={type} onChange={e => set({ type: e.target.value })}>
            <option value="">Tous les types</option><option>Normal</option><option>Standard</option><option>Urgent</option>
          </select>
          <select aria-label="Risque" value={risk} onChange={e => set({ risque: e.target.value })}>
            <option value="">Tous les risques</option><option>Élevé</option><option>Moyen</option><option>Faible</option>
          </select>
          <label className="schedule-check"><input type="checkbox" checked={!!alerts} onChange={e => set({ alertes: e.target.checked ? '1' : '' })} /> Conflits et gels seulement</label>
          {filtered && <button type="button" className="btn ghost small" onClick={reset}>Réinitialiser</button>}
          {data && <span className="muted small schedule-count" role="status">{shown.length} / {count(all.length, 'changement', 'changements')}</span>}
        </div>
      </div>

      <Notice tone="error">{error}</Notice>
      {!data && !error && <Loading />}
      {data && (
        <div className="schedule-zone">
          <div className={'schedule-body' + (selected ? ' has-detail' : '')}>
            {/* Le détail précède les semaines : sur un cadre étroit, il s'ouvre au-dessus d'elles, pas dessous. */}
            {selected && <ChangePanel change={selected} known={id => all.some(c => c.id === id)} onInspect={setSelectedId} onClose={close} />}
            <div className="schedule-main">
              <View weeks={weeks} today={today} selectedId={selected?.id} onSelect={select}
                empty={filtered ? 'Aucun changement ne répond aux filtres.' : 'Aucun changement planifié.'} />
            </div>
          </div>
        </div>)}
    </>
  )
}
