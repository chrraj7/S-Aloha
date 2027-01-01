// Pratiques › Continuité › Programme annuel (SCM-10) : les exercices de l'année par date prévue, le taux de réalisation,
// ce que chaque service et chaque périmètre a exercé en dernier, les natures de scénario jouées, la participation.
import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr, dateFr, todayIso } from '../../../core/fields'
import usePerimeters from '../../../core/usePerimeters'
import DataTable from '../../../core/components/DataTable'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import StatusBadge from '../../../core/components/StatusBadge'
import { Kpi } from '../../../core/pages/reporting/charts'
import { exerciseConfig } from '../config'

const statuses = exerciseConfig().statuses
const plural = (n, one, many) => `${n} ${n > 1 ? many : one}`

export default function Programme() {
  const [params, setParams] = useSearchParams()
  const thisYear = Number(todayIso().slice(0, 4))
  const year = /^\d{4}$/.test(params.get('year') ?? '') ? Number(params.get('year')) : thisYear
  const perimeter = params.get('perimeter') ?? ''
  const perimeters = usePerimeters()
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const [exportError, setExportError] = useState('')
  const set = (key, value) => setParams(p => { const n = new URLSearchParams(p); value ? n.set(key, value) : n.delete(key); return n }, { replace: true })
  useEffect(() => {
    let live = true
    setData(null); setError(''); setExportError('')
    api.exercises.programme(year, perimeter).then(d => live && setData(d), e => live && setError(e.message))
    return () => { live = false }
  }, [year, perimeter])
  const exportCsv = () => {
    setExportError('')
    return api.exercises.programmeCsv(year, perimeter).catch(e => setExportError(e?.message || 'Export impossible.'))
  }
  const c = data?.counts

  return (
    <>
      <div className="report-head">
        <div>
          <h1 className="page-title">Programme annuel</h1>
          <p className="page-sub">Les exercices de l’année, ce qui est fait, ce qui est en retard, et ce qui n’a pas encore été exercé.</p>
        </div>
        <div className="report-export">
          <button type="button" className="btn ghost small" onClick={() => set('year', String(year - 1))} aria-label={`Année ${year - 1}`}>← {year - 1}</button>
          <b aria-live="polite">{year}</b>
          <button type="button" className="btn ghost small" onClick={() => set('year', year + 1 === thisYear ? '' : String(year + 1))} aria-label={`Année ${year + 1}`}>{year + 1} →</button>
          {perimeters.length > 1 && (
            <select aria-label="Périmètre" value={perimeter} onChange={e => set('perimeter', e.target.value)}>
              <option value="">Tous mes périmètres</option>
              {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>)}
          <button type="button" className="btn ghost small" disabled={!data} onClick={exportCsv}>Exporter (CSV)</button>
        </div>
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      {exportError && <Notice tone="error">{exportError}</Notice>}
      {!data ? !error && <Loading lines={5} /> : (
        <div className="report-body">
          <div className="kpi-row">
            <Kpi value={c.total} label="Exercices prévus" sub={c.cancelled ? plural(c.cancelled, 'annulé', 'annulés') : 'Aucun annulé'} />
            <Kpi value={c.realizationRate} suffix=" %" label="Taux de réalisation" sub={`${plural(c.done, 'réalisé', 'réalisés')}, hors annulés`} />
            <Kpi value={c.late} label="En retard" alert={c.late > 0 ? 'Date prévue passée' : null} sub="Ni réalisés ni annulés" />
            <Kpi value={c.participationRate} suffix=" %" label="Participation" sub="Présents parmi les participants désignés" />
          </div>
          <section className="card" aria-label="Exercices de l’année">
            <h2 className="card-title">Exercices de {year}</h2>
            <DataTable label={`Exercices de ${year}`} rows={data.exercises} empty={`Aucun exercice prévu en ${year}.`} columns={[
              { h: 'Exercice', cell: 'title', v: e => <Link to={'/continuity/exercises/' + e.id}><b>{e.reference}</b> {e.title}</Link> },
              { h: 'Type', v: e => e.type },
              { h: 'Format', fold: true, v: e => e.format },
              { h: 'Date prévue', v: e => <>{calendarFr(e.plannedOn)}{e.late && <span className="badge t-bad trailing">en retard</span>}</> },
              { h: 'Réalisé le', fold: true, v: e => e.performedOn && calendarFr(e.performedOn) },
              { h: 'Statut', cell: 'status', v: e => <StatusBadge status={e.status} statuses={statuses} /> },
            ]} />
            {data.activations.length > 0 && <>
              <h3 className="card-title gap-above">Activations réelles</h3>
              <p className="muted small">Elles ne comptent pas au taux de réalisation.</p>
              <ul>{data.activations.map(a => <li key={a.id}><Link to={'/continuity/exercises/' + a.id}><b>{a.reference}</b> {a.title}</Link>, ouverte le {dateFr(a.createdAt)}</li>)}</ul>
            </>}
          </section>
          <div className="report-grid">
            <section className="card" aria-label="Dernière Reprise de chaque service">
              <h2 className="card-title">Services : leur dernière Reprise</h2>
              <DataTable compact label="Dernière Reprise de chaque service" rows={data.services} empty="Aucun service En service avec un RTO cible." columns={[
                { h: 'Service', cell: 'title', v: s => <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link> },
                { h: 'Criticité', v: s => s.criticality },
                { h: 'Dernière Reprise', cell: 'wide', v: s => !s.lastRecoveryOn ? <span className="badge t-wait">Jamais exercé</span> : <>
                  {calendarFr(s.lastRecoveryOn)}, {s.lastRecoveryFormat}
                  {s.lastRecoveryExerciseId && <> (<Link to={'/continuity/exercises/' + s.lastRecoveryExerciseId}>{s.lastRecoveryReference}</Link>)</>}
                </> },
              ]} />
            </section>
            <section className="card" aria-label="Dernière Crise de chaque périmètre">
              <h2 className="card-title">Périmètres : leur dernière Crise</h2>
              <DataTable compact label="Dernière Crise de chaque périmètre" rows={data.perimeters} columns={[
                { h: 'Périmètre', rowHeader: true, v: p => p.name },
                { h: 'Dernière Crise', v: p => p.lastCrisisOn ? calendarFr(p.lastCrisisOn) : <span className="badge t-wait">Jamais exercé</span> },
              ]} />
              <h2 className="card-title gap-above">Natures de scénario jouées</h2>
              <DataTable compact label="Natures de scénario jouées" rows={data.scenarios} rowKey={s => s.kind} columns={[
                { h: 'Nature du scénario', rowHeader: true, v: s => s.kind },
                { h: 'Jouée le', v: s => !s.lastPlayedOn ? <span className="badge t-wait">Jamais jouée</span>
                  : <>{calendarFr(s.lastPlayedOn)}{!s.recent && <span className="badge t-wait trailing">plus de 36 mois</span>}</> },
              ]} />
            </section>
          </div>
        </div>)}
    </>
  )
}
