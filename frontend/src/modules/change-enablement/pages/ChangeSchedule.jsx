import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import useManagesPerimeter from '../../../core/useManagesPerimeter'
import StatusBadge from '../../../core/components/StatusBadge'
import { dateTimeFr } from '../../../core/fields'
import { changeStatuses } from '../config'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'

/** Lundi de la semaine d'une date (clé de regroupement). */
const mondayOf = iso => {
  const d = new Date(iso)
  d.setHours(0, 0, 0, 0)
  d.setDate(d.getDate() - ((d.getDay() + 6) % 7))
  return d
}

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
  const add = () => api.changeFreezes.create({ start: new Date(f.start).toISOString(), end: new Date(f.end).toISOString(), reason: f.reason })
    .then(() => { setF({ start: '', end: '', reason: '' }); setError(''); load(); onChanged?.() }).catch(e => setError(e.message))
  const remove = id => api.changeFreezes.remove(id).then(() => { load(); onChanged?.() }).catch(e => setError(e.message))
  if (!manager && items.length === 0) return null
  return (
    <div className="card" style={{ marginBottom: 14, borderLeft: '4px solid var(--danger)' }}>
      <h3 style={{ color: 'var(--navy)', marginBottom: 6 }}>Périodes de gel</h3>
      <p className="muted small" style={{ marginBottom: 8 }}>Aucun changement ne s'y planifie, sauf urgent.</p>
      {items.length === 0 && <p className="muted small">Aucune période de gel à venir.</p>}
      {items.map(x => (
        <p key={x.id} style={{ fontSize: 13, margin: '4px 0' }}>
          ❄ <b>{x.reason}</b> : du {dateTimeFr(x.start)} au {dateTimeFr(x.end)}
          {manager && <> <button className="btn ghost small" onClick={() => remove(x.id)}>Retirer</button></>}</p>))}
      {manager && (
        <div className="row3" style={{ marginTop: 8, alignItems: 'end' }}>
          <div className="field"><label htmlFor="freeze-start">Début</label>
            <input id="freeze-start" type="datetime-local" value={f.start} onChange={e => setF({ ...f, start: e.target.value })} /></div>
          <div className="field"><label htmlFor="freeze-end">Fin</label>
            <input id="freeze-end" type="datetime-local" value={f.end} onChange={e => setF({ ...f, end: e.target.value })} /></div>
          <div className="field"><label htmlFor="freeze-reason">Motif</label>
            <input id="freeze-reason" value={f.reason} onChange={e => setF({ ...f, reason: e.target.value })} placeholder="Clôture comptable, fêtes…" /></div>
          <button className="btn" onClick={add} disabled={!f.start || !f.end || !f.reason.trim()}>Ajouter la période de gel</button>
        </div>)}
      <Notice tone="error">{error}</Notice>
    </div>
  )
}

const WEEKS = 5
const addDays = (d, n) => { const x = new Date(d); x.setDate(x.getDate() + n); return x }
const isoDay = d => `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`
const longDay = d => d.toLocaleDateString('fr-FR', { day: 'numeric', month: 'long', year: 'numeric' })
const overlaps = (aStart, aEnd, bStart, bEnd) => aStart < bEnd && bStart < aEnd
/** Fin d'un créneau : la fin planifiée, sinon le début (un instant). */
const endOf = c => new Date(c.plannedEnd ?? c.plannedStart).getTime() + (c.plannedEnd ? 0 : 1)

/**
 * Calendrier des changements (CHG-25) : cinq semaines à partir de la semaine choisie (`?du=`),
 * navigables (constat 32 de l'audit du 2026-11-30). Les périodes de gel sont posées sur les
 * semaines qu'elles couvrent, et un changement non urgent qui tombe dans un gel est signalé
 * (constat 33), comme un conflit de CI.
 */
export default function ChangeSchedule() {
  const [params, setParams] = useSearchParams()
  const thisWeek = mondayOf(new Date())
  const asked = params.get('du') ? mondayOf(params.get('du') + 'T00:00:00') : null
  const start = asked && !Number.isNaN(asked.getTime()) ? asked : addDays(thisWeek, -7)
  const end = addDays(start, 7 * WEEKS)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)
  const manager = useManagesPerimeter()
  useEffect(() => {
    let live = true
    setData(null)
    Promise.all([api.changes.schedule(start.toISOString(), end.toISOString()), api.changeFreezes.list(start.toISOString(), end.toISOString())])
      .then(([items, freezes]) => { if (live) setData({ items, freezes }) })
      .catch(e => { if (live) setError(e.message) })
    return () => { live = false }
  }, [start.getTime(), version])   // eslint-disable-line react-hooks/exhaustive-deps
  const go = d => setParams(d && d.getTime() !== addDays(thisWeek, -7).getTime() ? { du: isoDay(d) } : {})

  const weeks = Array.from({ length: WEEKS }, (_, i) => {
    const from = addDays(start, 7 * i)
    const to = addDays(from, 7)
    // Un changement commencé avant la fenêtre se range dans sa première semaine.
    const items = (data?.items ?? []).filter(c => {
      const at = Math.max(mondayOf(c.plannedStart).getTime(), start.getTime())
      return at === from.getTime()
    })
    const freezes = (data?.freezes ?? []).filter(f => overlaps(new Date(f.start), new Date(f.end), from, to))
    return { from, to, items, freezes }
  })
  // Les gels que traverse un changement ; aucun pour un urgent, qui peut s'y planifier (CHG-25).
  const frozen = c => (c.changeType === 'Urgent' ? [] : (data?.freezes ?? [])
    .filter(f => overlaps(new Date(c.plannedStart).getTime(), endOf(c), new Date(f.start).getTime(), new Date(f.end).getTime())))

  return (
    <>
      <h1 className="page-title">Calendrier des changements</h1>
      <p className="page-sub">Changements planifiés (hors rejetés) et périodes de gel, semaine par semaine.</p>
      <nav className="schedule-nav" aria-label="Semaines affichées">
        <button type="button" className="btn ghost small" onClick={() => go(addDays(start, -7 * WEEKS))}>← {WEEKS} semaines plus tôt</button>
        <button type="button" className="btn ghost small" onClick={() => go(null)}>Semaine en cours</button>
        <button type="button" className="btn ghost small" onClick={() => go(addDays(start, 7 * WEEKS))}>{WEEKS} semaines plus tard →</button>
        <span className="muted small" aria-live="polite">Du {longDay(start)} au {longDay(addDays(end, -1))}</span>
      </nav>
      <Notice tone="error">{error}</Notice>
      {/* CHG-25 : les gestionnaires posent et retirent les gels ; tout le monde les voit sur les semaines. */}
      {manager && <details className="schedule-freezes"><summary>Gérer les périodes de gel</summary>
        <Freezes onChanged={() => setVersion(v => v + 1)} /></details>}
      {!data && !error && <Loading />}
      {data && weeks.map(w => (
        <section className={'card schedule-week' + (w.from.getTime() === thisWeek.getTime() ? ' is-current' : '')} key={w.from.getTime()}
          aria-labelledby={'week-' + w.from.getTime()}>
          <h2 className="schedule-week-title" id={'week-' + w.from.getTime()}>
            Semaine du {longDay(w.from)}{w.from.getTime() === thisWeek.getTime() && <span className="badge t-progress">En cours</span>}
          </h2>
          {w.freezes.map(f => (
            <p className="schedule-freeze" key={f.id}><span aria-hidden="true">❄ </span><b>Gel : {f.reason}</b>, du {dateTimeFr(f.start)} au {dateTimeFr(f.end)}.
              Aucun changement ne s’y planifie, sauf urgent.</p>))}
          {w.items.length === 0 ? <p className="muted small">Aucun changement planifié.</p> : (
            <div className="table-wrap"><table>
              <thead><tr><th>Début</th><th>Fin</th><th>Référence</th><th>Titre</th><th>Type</th><th>Risque</th><th>Responsable</th><th>Statut</th></tr></thead>
              <tbody>{w.items.map(c => {
                const inFreeze = frozen(c)
                const flagged = c.conflicts.length > 0 || inFreeze.length > 0
                return (
                  <tr key={c.id} className={flagged ? 'is-flagged' : undefined}>
                    <td>{dateTimeFr(c.plannedStart)}</td><td>{dateTimeFr(c.plannedEnd)}</td>
                    <td className="row-ref"><Link to={'/changes/' + c.id}>{c.reference}</Link></td>
                    <td>{c.title}
                      {inFreeze.map(f => <div key={'gel-' + f.id} className="schedule-warning">Dans le gel « {f.reason} »</div>)}
                      {c.conflicts.map(x => (
                        <div key={x.changeId + '-' + x.ciId} className="schedule-warning">
                          Conflit avec {x.changeReference} sur {x.ciReference} {x.ciTitle}
                        </div>))}
                    </td><td>{c.changeType}</td><td>{c.risk}</td>
                    <td>{c.ownerDisplayName || '—'}</td>
                    <td><StatusBadge statuses={changeStatuses} status={c.status} /></td>
                  </tr>)
              })}
              </tbody>
            </table></div>)}
        </section>
      ))}
    </>
  )
}
