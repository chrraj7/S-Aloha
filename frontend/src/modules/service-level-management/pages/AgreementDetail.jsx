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
    <div className="card gap-above">
      <h3 className="card-title tight">SLA reviews</h3>
      <p className="card-hint">
        Next review: {calendarFr(agreement.reviewDate)}. A recorded review postpones it by 12 months, unless a date is chosen.</p>
      {reviews.length === 0 && <p className="muted small">No review recorded.</p>}
      {reviews.map(r => (
        <div key={r.id} className="sla-review">
          <b>{dateTimeFr(r.reviewedAt)}</b> — {r.reviewedBy} · next on {calendarFr(r.nextReviewDate)}
          {r.findings && <p className="sla-review-text"><b>Findings:</b> {r.findings}</p>}
          {r.decisions && <p className="sla-review-text"><b>Decisions:</b> {r.decisions}</p>}
        </div>))}
      {isManager && agreement.status !== 'Expired' && (
        <div className="sla-review-form">
          {error && <Notice tone="error">{error}</Notice>}
          <div className="row2">
            <div className="field"><label htmlFor="review-findings">Findings</label>
              <textarea id="review-findings" rows={2} value={f.findings} onChange={e => setF({ ...f, findings: e.target.value })}
                placeholder="Deadline compliance, notable incidents, customer feedback…" /></div>
            <div className="field"><label htmlFor="review-decisions">Decisions</label>
              <textarea id="review-decisions" rows={2} value={f.decisions} onChange={e => setF({ ...f, decisions: e.target.value })}
                placeholder="Targets reviewed, actions, improvement…" /></div>
          </div>
          <div className="field field-date"><label htmlFor="review-next">Next review (optional)</label>
            <input id="review-next" type="date" value={f.nextReviewDate} onChange={e => setF({ ...f, nextReviewDate: e.target.value })} /></div>
          <button className="btn" onClick={save} disabled={!f.findings.trim() && !f.decisions.trim()}>Save the review</button>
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
    <div className="card gap-above">
      <h3 className="card-title tight">SLA compliance</h3>
      <p className="card-hint">
        Share of the service's incidents resolved on time, by month
        {data.complianceTarget != null ? `; target: ${data.complianceTarget} %. A month completed below target alerts managers and proposes an improvement.` : '; no target set: no alert.'}
        {' '}Availability: service hours without a major incident{data.availabilityTarget != null ? ` (target: ${data.availabilityTarget} %)` : ''}.</p>
      <DataTable wrap={false} rows={data.months.slice().reverse()} rowKey={m => m.period} columns={[
        { h: 'Month', v: m => monthFr(m.period) },
        { h: 'Incidents', v: m => m.total },
        { h: 'On time', v: m => m.onTime },
        { h: 'Compliance', v: m => <span className={m.met === false ? 'sla-measure is-below' : 'sla-measure'}>
          {m.percent == null ? '—' : `${m.percent.toLocaleString('en-GB')} %`}
          {m.met === false && <span className="badge t-bad">below target</span>}</span> },
        { h: 'By priority', className: 'small', cell: 'wide', v: m => m.byPriority.map(p => `${p.priority}: ${p.onTime}/${p.total}`).join(' · ') },
        // SLM-21 : disponibilité mesurée sur les incidents majeurs du service.
        { h: 'Availability', v: m => <span className={m.availability?.met === false ? 'sla-measure is-below' : 'sla-measure'}
          title={m.availability ? `${m.availability.downtimeHours.toLocaleString('en-GB')} h of downtime, ${m.availability.majorIncidents} major incident(s)` : undefined}>
          {m.availability?.percent == null ? '—' : `${m.availability.percent.toLocaleString('en-GB')} %`}
          {m.availability?.met === false && <span className="badge t-bad">below target</span>}</span> },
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
