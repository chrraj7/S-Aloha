// CAR-16, CAR-18 : l'onglet « Reconstruction » d'un service — l'ordre de reconstruction en vagues, la durée estimée par
// le chemin critique, comparée au RTO cible du service ; export CSV à joindre au plan de reprise.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

const hours = h => h == null ? '—' : `${String(h).replace('.', ',')} h`

export default function ServiceReconstruction({ service }) {
  const [plan, setPlan] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.services.reconstruction(service.id).then(setPlan).catch(e => setError(e.message)) }, [service.id])
  if (error) return <Notice tone="error">{error}</Notice>
  if (!plan) return <Loading />
  const exportCsv = () => api.services.reconstructionCsv(service.id).catch(e => setError(e.message))
  return (
    <div className="card">
      <h3 className="card-title">Rebuild plan</h3>
      {plan.count === 0 && <p className="muted">No CI supports this service: link its CIs (Links tab) to derive a plan.</p>}
      {plan.cycle.length > 0 && <Notice tone="error">Dependency cycle: no rebuild order is possible. CIs involved: {plan.cycle.join(', ')}.</Notice>}
      {plan.count > 0 && plan.cycle.length === 0 && <>
        <p className="gap-below-sm">
          Estimated duration: <b>{plan.estimatedHours == null ? 'incomplete' : hours(plan.estimatedHours)}</b>
          {plan.rtoHours != null && <> · service's target RTO: <b>{hours(plan.rtoHours)}</b></>}
        </p>
        {plan.exceedsRto && <Notice tone="warn">The estimated duration exceeds the service's target RTO.</Notice>}
        {plan.missingDurations.length > 0 && <Notice tone="warn">Incomplete estimate: without a rebuild duration — {plan.missingDurations.join(', ')}.</Notice>}
        <p className="muted small">A wave is rebuilt in parallel, after the previous one; ★ marks the critical path, which gives the estimated duration.</p>
        <DataTable wrap={false} label="Rebuild waves" rowKey={c => c.key}
          rows={plan.waves.flatMap(w => w.items.map((c, i) => ({ ...c, wave: i === 0 ? w.number : '' })))} columns={[
            { h: 'Vague', cell: 'ref', v: c => c.wave === '' ? <span aria-hidden="true" /> : c.wave },
            { h: 'CI', cell: 'title', v: c => <>{c.critical && <span title="Critical path" aria-label="Critical path">★ </span>}
              {c.hidden ? <i>{c.title}</i> : <Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link>}</> },
            { h: 'Type', v: c => c.ciType },
            { h: 'Duration', v: c => hours(c.rebuildHours) },
            { h: 'Earliest end', v: c => hours(c.earliestFinish) },
            { h: 'Procedure', v: c => c.procedure && (c.procedure.hidden ? <i>{c.procedure.title}</i>
              : <Link to={'/knowledge/' + c.procedure.id}>{c.procedure.reference}</Link>) },
            { h: 'Recovery site', v: c => c.recoverySite },
          ]} />
        <div className="reconstruction-actions">
          <button className="btn ghost small" onClick={exportCsv}>Export (CSV / Excel)</button>
          <button className="btn ghost small" onClick={() => window.print()}>Print</button>
        </div>
      </>}
    </div>
  )
}
