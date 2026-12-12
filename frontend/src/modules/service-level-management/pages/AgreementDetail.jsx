import React, { useEffect, useState } from 'react'
import { api, getUser } from '../../../api'
import RecordDetail from '../../../core/components/RecordDetail'
import { dateTimeFr, monthYearFr, calendarFr } from '../../../core/fields'
import usePerimeters from '../../../core/usePerimeters'
import useAgreementConfig from './useAgreementConfig'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

/**
 * SLM-22 : revues du SLA — le gestionnaire enregistre constats et décisions ; la
 * prochaine revue est reportée de 12 mois, sauf date choisie.
 */
export function AgreementReviews({ agreement, onSaved }) {
  const perimeters = usePerimeters()
  const here = perimeters.find(p => p.id === agreement.perimeterId)?.role
  const isManager = ['Admin', 'Manager'].includes(here ?? getUser()?.role)
  const [f, setF] = useState({ findings: '', decisions: '', nextReviewDate: '' })
  const [error, setError] = useState('')
  const reviews = agreement.reviews ?? []
  const save = () => api.agreements.review(agreement.id, { ...f, nextReviewDate: f.nextReviewDate || null })
    .then(() => { setF({ findings: '', decisions: '', nextReviewDate: '' }); setError(''); onSaved() })
    .catch(e => setError(e.message))

  return (
    <div className="card" style={{ marginTop: 16 }}>
      <h3 className="card-title tight">Revues du SLA</h3>
      <p style={{ color: 'var(--text-secondary)', fontSize: 'var(--fs-sm)', marginBottom: 10 }}>
        Prochaine revue : {calendarFr(agreement.reviewDate)}. Une revue enregistrée la reporte de 12 mois, sauf date choisie.</p>
      {reviews.length === 0 && <p className="muted small">Aucune revue enregistrée.</p>}
      {reviews.map(r => (
        <div key={r.id} style={{ borderTop: '1px solid var(--border-default)', padding: '8px 0', fontSize: 'var(--fs-sm)' }}>
          <b>{dateTimeFr(r.reviewedAt)}</b> — {r.reviewedBy} · prochaine le {calendarFr(r.nextReviewDate)}
          {r.findings && <p style={{ margin: '4px 0', whiteSpace: 'pre-line' }}><b>Constats :</b> {r.findings}</p>}
          {r.decisions && <p style={{ margin: '4px 0', whiteSpace: 'pre-line' }}><b>Décisions :</b> {r.decisions}</p>}
        </div>))}
      {isManager && agreement.status !== 'Expiré' && (
        <div style={{ borderTop: '1px solid var(--border-default)', paddingTop: 10 }}>
          {error && <Notice tone="error">{error}</Notice>}
          <div className="row2">
            <div className="field"><label htmlFor="review-findings">Constats</label>
              <textarea id="review-findings" rows={2} value={f.findings} onChange={e => setF({ ...f, findings: e.target.value })}
                placeholder="Respect des délais, incidents marquants, retours du client…" /></div>
            <div className="field"><label htmlFor="review-decisions">Décisions</label>
              <textarea id="review-decisions" rows={2} value={f.decisions} onChange={e => setF({ ...f, decisions: e.target.value })}
                placeholder="Cibles revues, actions, amélioration…" /></div>
          </div>
          <div className="field" style={{ maxWidth: 220 }}><label htmlFor="review-next">Prochaine revue (facultatif)</label>
            <input id="review-next" type="date" value={f.nextReviewDate} onChange={e => setF({ ...f, nextReviewDate: e.target.value })} /></div>
          <button className="btn" onClick={save} disabled={!f.findings.trim() && !f.decisions.trim()}>Enregistrer la revue</button>
        </div>)}
    </div>
  )
}

const monthFr = monthYearFr

/**
 * SLM-20 : respect mesuré du SLA sur les six derniers mois — part des incidents du service
 * résolus dans le délai, par priorité ; un mois sous la cible est signalé (SLM-23).
 */
export function AgreementCompliance({ agreement }) {
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.agreements.compliance(agreement.id).then(setData).catch(e => setError(e.message)) }, [agreement.id, agreement.updatedAt])
  if (error) return <Notice tone="error">{error}</Notice>
  if (!data) return null
  return (
    <div className="card" style={{ marginTop: 16 }}>
      <h3 className="card-title tight">Respect du SLA</h3>
      <p style={{ color: 'var(--text-secondary)', fontSize: 'var(--fs-sm)', marginBottom: 10 }}>
        Part des incidents du service résolus dans le délai, par mois
        {data.complianceTarget != null ? ` ; cible : ${data.complianceTarget} %. Un mois achevé sous la cible alerte les gestionnaires et propose une amélioration.` : ' ; aucune cible fixée : pas d\'alerte.'}
        {' '}Disponibilité : heures de service sans incident majeur{data.availabilityTarget != null ? ` (cible : ${data.availabilityTarget} %)` : ''}.</p>
      <DataTable wrap={false} rows={data.months.slice().reverse()} rowKey={m => m.period} columns={[
        { h: 'Mois', v: m => monthFr(m.period) },
        { h: 'Incidents', v: m => m.total },
        { h: 'Dans le délai', v: m => m.onTime },
        { h: 'Respect', v: m => <span style={m.met === false ? { color: 'var(--accent-red)', fontWeight: 700 } : undefined}>
          {m.percent == null ? '—' : `${m.percent.toLocaleString('fr-FR')} %`}
          {m.met === false && <span className="badge t-bad" style={{ marginLeft: 6 }}>sous la cible</span>}</span> },
        { h: 'Par priorité', className: 'small', cell: 'wide', v: m => m.byPriority.map(p => `${p.priority} : ${p.onTime}/${p.total}`).join(' · ') },
        // SLM-21 : disponibilité mesurée sur les incidents majeurs du service.
        { h: 'Disponibilité', v: m => <span style={m.availability?.met === false ? { color: 'var(--accent-red)', fontWeight: 700 } : undefined}
          title={m.availability ? `${m.availability.downtimeHours.toLocaleString('fr-FR')} h d'indisponibilité, ${m.availability.majorIncidents} incident(s) majeur(s)` : undefined}>
          {m.availability?.percent == null ? '—' : `${m.availability.percent.toLocaleString('fr-FR')} %`}
          {m.availability?.met === false && <span className="badge t-bad" style={{ marginLeft: 6 }}>sous la cible</span>}</span> },
      ]} />
    </div>
  )
}

export default function AgreementDetail() {
  const config = useAgreementConfig()
  return config
    ? <RecordDetail config={config}>{(r, reload) => <><AgreementCompliance agreement={r} /><AgreementReviews agreement={r} onSaved={reload} /></>}</RecordDetail>
    : <Loading page />
}
