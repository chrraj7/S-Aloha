// CAR-16, CAR-18 : l'onglet « Reconstruction » d'un service — l'ordre de reconstruction en vagues, la durée estimée par
// le chemin critique, comparée au RTO cible du service ; export CSV à joindre au plan de reprise.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'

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
        <table aria-label="Vagues de reconstruction">
          <thead><tr><th>Vague</th><th>CI</th><th>Type</th><th>Durée</th><th>Fin au plus tôt</th><th>Procédure</th><th>Site de secours</th></tr></thead>
          <tbody>{plan.waves.flatMap(w => w.items.map((c, i) => (
            <tr key={c.key}>
              <td>{i === 0 ? w.number : ''}</td>
              <td>{c.critical && <span title="Chemin critique" aria-label="Chemin critique">★ </span>}
                {c.hidden ? <i>{c.title}</i> : <Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link>}</td>
              <td>{c.ciType}</td><td>{hours(c.rebuildHours)}</td><td>{hours(c.earliestFinish)}</td>
              <td>{!c.procedure ? '—' : c.procedure.hidden ? <i>{c.procedure.title}</i>
                : <Link to={'/knowledge/' + c.procedure.id}>{c.procedure.reference}</Link>}</td>
              <td>{c.recoverySite || '—'}</td>
            </tr>)))}</tbody>
        </table>
        <div style={{ marginTop: 12, display: 'flex', gap: 8 }}>
          <button className="btn ghost small" onClick={exportCsv}>Exporter (CSV / Excel)</button>
          <button className="btn ghost small" onClick={() => window.print()}>Imprimer</button>
        </div>
      </>}
    </div>
  )
}
