// Les trois vues du calendrier des changements (CHG-08, CHG-09, CHG-25) et le détail d'un changement. Chaque vue reçoit les
// mêmes semaines, déjà filtrées : `{ monday, current, days, from, to, items, starting, freezes }`, les instants en millisecondes.
import React, { useEffect, useId, useRef } from 'react'
import { Link } from 'react-router-dom'
import { calendarDayMonthFr, calendarLongFr, dateTimeFr, dayOf, timeFr } from '../../../core/fields'
import StatusBadge from '../../../core/components/StatusBadge'
import DataTable from '../../../core/components/DataTable'
import { IconFreeze } from '../../../core/components/icons'
import { changeStatuses } from '../config'

const DAYS = ['lun.', 'mar.', 'mer.', 'jeu.', 'ven.', 'sam.', 'dim.']
const TYPE = { Normal: 'is-normal', Standard: 'is-standard', Urgent: 'is-urgent' }
const TYPE_TONE = { Normal: 't-progress', Standard: 't-done', Urgent: 't-bad' }
const RISK_TONE = { 'Élevé': 't-bad', Moyen: 't-wait', Faible: 't-closed' }
/** Ce qui demande attention sur un changement, en toutes lettres ; vide quand rien ne l'appelle. */
const alertOf = c => [c.conflicts.length > 0 && 'conflit de CI', c.frozen.length > 0 && 'dans un gel'].filter(Boolean).join(', ')
/** Le créneau en toutes lettres ; une fin le même jour ne répète pas la date. */
const slot = c => {
  if (!c.plannedEnd) return `le ${dateTimeFr(c.plannedStart)}`
  return dayOf(c.plannedStart) === dayOf(c.plannedEnd) ? `le ${dateTimeFr(c.plannedStart)}, jusqu’à ${timeFr(c.plannedEnd)}` : `du ${dateTimeFr(c.plannedStart)} au ${dateTimeFr(c.plannedEnd)}`
}

/** L'en-tête d'une semaine et les gels qui la couvrent, communs aux trois vues. */
function Week({ week, children }) {
  return (
    <section className={'card schedule-week' + (week.current ? ' is-current' : '')} aria-labelledby={'week-' + week.monday}>
      <h2 className="schedule-week-title" id={'week-' + week.monday}>
        Semaine du {calendarLongFr(week.monday)}{week.current && <span className="badge t-progress">En cours</span>}
      </h2>
      {week.freezes.map(f => (
        <p className="schedule-freeze" key={f.id}><IconFreeze size={14} className="inline-icon" /> <b>Gel : {f.reason}</b>, du {dateTimeFr(f.start)} au {dateTimeFr(f.end)}.
          Aucun changement ne s’y planifie, sauf urgent.</p>))}
      {children}
    </section>
  )
}

/** Une ligne de sept jours par semaine ; un changement figure chaque jour qu'il occupe. Sur téléphone, les jours s'empilent. */
export function DayGrid({ weeks, today, selectedId, onSelect, empty }) {
  return weeks.map(w => (
    <Week key={w.monday} week={w}>
      <ol className="schedule-days">
        {w.days.map((d, k) => {
          const items = w.items.filter(c => c.from < d.to && d.from < c.to)
          const freezes = w.freezes.filter(f => f.from < d.to && d.from < f.to)
          return (
            <li key={d.day} className={['schedule-day', freezes.length > 0 && 'is-frozen', d.day === today && 'is-today', items.length === 0 && 'is-empty'].filter(Boolean).join(' ')}
              aria-current={d.day === today ? 'date' : undefined}>
              <span className="schedule-day-name">{DAYS[k]} {calendarDayMonthFr(d.day)}
                {freezes.length > 0 && <><IconFreeze size={13} /><span className="sr-only">, en gel : {freezes.map(f => f.reason).join(', ')}</span></>}</span>
              {items.map(c => {
                const alert = alertOf(c)
                return (
                  <button type="button" key={c.id} className={`schedule-event ${TYPE[c.changeType]}`} aria-expanded={c.id === selectedId}
                    title={`${c.reference} ${c.title}, ${slot(c)}`} onClick={e => onSelect(c.id, e.currentTarget)}>
                    <span className="schedule-event-head"><b>{dayOf(c.plannedStart) === d.day ? timeFr(c.plannedStart) : 'suite'}</b>
                      <span className="schedule-event-type">{c.changeType}</span>
                      {alert && <span className="schedule-alert"><span aria-hidden="true">!</span><span className="sr-only">{alert}</span></span>}</span>
                    <span className="schedule-event-ref">{c.reference}</span>
                    <span className="schedule-event-title">{c.title}</span>
                  </button>)
              })}
            </li>)
        })}
      </ol>
      {w.items.length === 0 && <p className="muted small schedule-none">{empty}</p>}
    </Week>
  ))
}

/** Une barre par changement, à sa place dans la semaine, sur les gels hachurés. Les heures et les alertes sont écrites. */
export function Timeline({ weeks, selectedId, onSelect, empty }) {
  const hatch = useId()
  return weeks.map(w => {
    const pct = ms => `${Math.max(0, Math.min(100, ((ms - w.from) / (w.to - w.from)) * 100))}%`
    const width = x => `${Math.max(0.8, ((Math.min(x.to, w.to) - Math.max(x.from, w.from)) / (w.to - w.from)) * 100)}%`
    const pattern = hatch + w.monday
    return (
      <Week key={w.monday} week={w}>
        {w.items.length === 0 ? <p className="muted small">{empty}</p> : (
          <div className="schedule-timeline">
            <div className="schedule-row is-head" aria-hidden="true"><span />
              <div className="schedule-ticks">{w.days.map((d, k) => <span key={d.day}>{DAYS[k]} {calendarDayMonthFr(d.day)}</span>)}</div></div>
            {w.items.map(c => {
              const alert = alertOf(c)
              return (
                <button type="button" key={c.id} className={`schedule-row ${TYPE[c.changeType]}`} aria-expanded={c.id === selectedId} onClick={e => onSelect(c.id, e.currentTarget)}>
                  <span className="schedule-row-name">
                    <span><b>{c.reference}</b> <span className="muted">{c.changeType}</span></span>
                    <span>{c.title}</span>
                    <span className="muted small">{slot(c).charAt(0).toUpperCase() + slot(c).slice(1)}</span>
                    {alert && <span className="schedule-warning">{alert.charAt(0).toUpperCase() + alert.slice(1)}</span>}
                  </span>
                  <svg className="schedule-track" aria-hidden="true">
                    <defs><pattern id={pattern} width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><rect className="hatch" width="4" height="8" /></pattern></defs>
                    <rect className="ground" width="100%" height="100%" />
                    {w.freezes.map(f => <rect key={f.id} x={pct(f.from)} width={width(f)} height="100%" fill={`url(#${pattern})`} />)}
                    {w.days.slice(1).map(d => <line key={d.day} x1={pct(d.from)} x2={pct(d.from)} y1="0" y2="100%" />)}
                    <rect className="bar" x={pct(c.from)} width={width(c)} y="30%" height="40%" />
                  </svg>
                </button>)
            })}
          </div>)}
      </Week>)
  })
}

/** Un tableau par semaine, chaque changement une fois, ses alertes écrites sous son titre. */
export function WeekList({ weeks, selectedId, onSelect, empty }) {
  return weeks.map(w => (
    <Week key={w.monday} week={w}>
      {w.starting.length === 0 ? <p className="muted small">{empty}</p> : (
        <DataTable rows={w.starting} rowClass={c => (alertOf(c) ? 'is-flagged' : undefined)} columns={[
          { h: 'Début', v: c => dateTimeFr(c.plannedStart) },
          { h: 'Fin', v: c => dateTimeFr(c.plannedEnd) },
          { h: 'Référence', cell: 'ref', className: 'row-ref', v: c => <Link to={'/changes/' + c.id}>{c.reference}</Link> },
          { h: 'Titre', cell: 'title', v: c => <>{c.title}
            {c.frozen.map(f => <div key={'gel-' + f.id} className="schedule-warning">Dans le gel « {f.reason} »</div>)}
            {c.conflicts.map(x => (
              <div key={x.changeId + '-' + x.ciId} className="schedule-warning">
                Conflit avec {x.changeReference} sur {x.ciReference} {x.ciTitle}
              </div>))}
            <button type="button" className="btn ghost small schedule-open" aria-label={`Détail de ${c.reference}`} aria-expanded={c.id === selectedId}
              onClick={e => onSelect(c.id, e.currentTarget)}>Détail</button></> },
          { h: 'Type', fold: true, v: c => c.changeType },
          { h: 'Risque', fold: true, v: c => c.risk },
          { h: 'Responsable', fold: true, v: c => c.ownerDisplayName },
          { h: 'Statut', cell: 'status', v: c => <StatusBadge statuses={changeStatuses} status={c.status} /> },
        ]} />)}
    </Week>
  ))
}

/**
 * Le détail d'un changement : créneau, gels traversés, conflits et CI. Le focus y va à l'ouverture ; Échap, pressé dedans, le
 * ferme. Un conflit avec un changement des cinq semaines s'ouvre ici ; un autre mène à sa fiche, sauf celui d'un autre
 * périmètre, qui ne se décrit pas (PER-08).
 */
export function ChangePanel({ change: c, known, onInspect, onClose }) {
  const closeRef = useRef(null)
  useEffect(() => { closeRef.current?.focus() }, [c.id])
  return (
    <aside className="schedule-detail" aria-label="Détail du changement" onKeyDown={e => { if (e.key === 'Escape') { e.stopPropagation(); onClose() } }}>
      <div className="schedule-detail-head">
        <div><span className="muted small">{c.reference}</span><h3>{c.title}</h3></div>
        <button ref={closeRef} type="button" className="btn ghost small" aria-label="Fermer le détail" onClick={onClose}>✕</button>
      </div>
      <p className="schedule-badges">
        <StatusBadge statuses={changeStatuses} status={c.status} />
        <span className={'badge ' + TYPE_TONE[c.changeType]}>{c.changeType}</span>
        <span className={'badge ' + RISK_TONE[c.risk]}>Risque {c.risk}</span>
      </p>
      <dl className="schedule-facts">
        <div><dt>Début planifié</dt><dd>{dateTimeFr(c.plannedStart)}</dd></div>
        <div><dt>Fin planifiée</dt><dd>{dateTimeFr(c.plannedEnd)}</dd></div>
        <div><dt>Responsable</dt><dd>{c.ownerDisplayName || '—'}</dd></div>
      </dl>
      {c.crossed.length > 0 && (
        <div className={'schedule-note' + (c.frozen.length > 0 ? ' is-alert' : '')}>
          <h4>{c.frozen.length > 0 ? 'Dans une période de gel' : 'Urgent, permis pendant un gel'}</h4>
          {c.crossed.map(f => <p key={f.id}><b>{f.reason}</b>, du {dateTimeFr(f.start)} au {dateTimeFr(f.end)}</p>)}
        </div>)}
      {c.conflicts.length > 0 ? (
        <div className="schedule-note is-alert">
          <h4>En conflit de CI</h4>
          <ul>{c.conflicts.map(x => (
            <li key={x.changeId + '-' + x.ciId}>
              <span><b>{x.changeReference}</b> sur {x.ciReference} {x.ciTitle}</span>
              {known(x.changeId) ? <button type="button" className="btn ghost small" aria-label={`Voir le détail de ${x.changeReference}`} onClick={() => onInspect(x.changeId)}>Voir</button>
                : x.changeId > 0 && <Link className="btn ghost small" to={'/changes/' + x.changeId}>Ouvrir</Link>}
            </li>))}</ul>
        </div>) : <p className="muted">Aucun conflit de CI sur ce créneau.</p>}
      <div>
        <h4>{c.cis.length > 0 ? `CI reliés (${c.cis.length})` : 'CI reliés'}</h4>
        {c.cis.length === 0 ? <p className="muted">Aucun CI relié : aucun conflit ne peut être vu.</p> : (
          <ul className="schedule-cis">{c.cis.map((x, k) => (
            <li key={k}>{x.hidden ? <span className="muted">{x.title}</span> : <>
              <Link to={'/configuration/' + x.id}>{x.reference} {x.title}</Link><Link className="small" to={`/configuration/map?ci=${x.id}`} aria-label={`${x.reference} sur la carte`}>Carte</Link></>}</li>))}</ul>)}
      </div>
      <div className="schedule-detail-actions"><Link className="btn small" to={'/changes/' + c.id}>Ouvrir la fiche</Link></div>
    </aside>
  )
}
