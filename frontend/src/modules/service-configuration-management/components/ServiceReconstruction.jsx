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
      <h3 className="card-title">Plan de reconstruction</h3>
      {plan.count === 0 && <p className="muted">Aucun CI ne supporte ce service : relier ses CI (onglet Liens) pour en tirer un plan.</p>}
      {plan.cycle.length > 0 && <Notice tone="error">Cycle de dépendances : aucun ordre de reconstruction n’est possible. CI en cause : {plan.cycle.join(', ')}.</Notice>}
      {plan.count > 0 && plan.cycle.length === 0 && <>
        <p style={{ marginBottom: 8 }}>
          Durée estimée : <b>{plan.estimatedHours == null ? 'incomplète' : hours(plan.estimatedHours)}</b>
          {plan.rtoHours != null && <> · RTO cible du service : <b>{hours(plan.rtoHours)}</b></>}
        </p>
        {plan.exceedsRto && <Notice tone="warn">La durée estimée dépasse le RTO cible du service.</Notice>}
        {plan.missingDurations.length > 0 && <Notice tone="warn">Estimation incomplète : sans durée de reconstruction — {plan.missingDurations.join(', ')}.</Notice>}
        <p className="muted small">Une vague se reconstruit en parallèle, après la précédente ; ★ marque le chemin critique, qui donne la durée estimée.</p>
        <DataTable wrap={false} label="Vagues de reconstruction" rowKey={c => c.key}
          rows={plan.waves.flatMap(w => w.items.map((c, i) => ({ ...c, wave: i === 0 ? w.number : '' })))} columns={[
            { h: 'Vague', cell: 'ref', v: c => c.wave === '' ? <span aria-hidden="true" /> : c.wave },
            { h: 'CI', cell: 'title', v: c => <>{c.critical && <span title="Chemin critique" aria-label="Chemin critique">★ </span>}
              {c.hidden ? <i>{c.title}</i> : <Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link>}</> },
            { h: 'Type', v: c => c.ciType },
            { h: 'Durée', v: c => hours(c.rebuildHours) },
            { h: 'Fin au plus tôt', v: c => hours(c.earliestFinish) },
            { h: 'Procédure', v: c => c.procedure && (c.procedure.hidden ? <i>{c.procedure.title}</i>
              : <Link to={'/knowledge/' + c.procedure.id}>{c.procedure.reference}</Link>) },
            { h: 'Site de secours', v: c => c.recoverySite },
          ]} />
        <div style={{ marginTop: 12, display: 'flex', gap: 8 }}>
          <button className="btn ghost small" onClick={exportCsv}>Exporter (CSV / Excel)</button>
          <button className="btn ghost small" onClick={() => window.print()}>Imprimer</button>
        </div>
      </>}
    </div>
  )
}
