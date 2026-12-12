import React from 'react'
import { Link } from 'react-router-dom'
import { HBars, Kpi, ReportHeading } from './charts'
import { day, fmt } from './exportCsv'
import { calendarFr, dateFr } from '../../fields'
import DataTable from '../../components/DataTable'

const rateTone = (r) => r == null ? 't-closed' : r >= 95 ? 't-done' : r >= 80 ? 't-wait' : 't-bad'

/**
 * Onglet Conformité & métriques (REP-40 à REP-43) : NIS 2, niveaux de service,
 * amélioration continue et connaissances. Les déclarations réglementaires y
 * prendront place avec leur module.
 */
export default function ComplianceTab({ data }) {
  const { nis2, nis2Pending = [], sla, improvements, knowledge, regulatory = [], availability = [] } = data
  return (
    <div className="report-body">
      <ReportHeading tone="violet">Regulatory compliance</ReportHeading>
      <div className="card">
        <h3 className="card-title">NIS 2 — last validated assessment</h3>
        {!nis2 ? (
          <p className="muted small">No validated assessment: the score is only kept once the assessment is validated.{' '}
            <Link to="/assessments">Assess NIS 2 compliance →</Link></p>
        ) : (
          <>
            <p className="small"><Link to={`/assessments/${nis2.id}`}>{nis2.reference}</Link> {nis2.title} — validated on {dateFr(nis2.validatedAt)}</p>
            <div className="kpi-row">
              <Kpi value={fmt(nis2.percent, 0)} suffix=" %" label="Compliance score" />
              <Kpi value={nis2.maturity ? `${nis2.maturity.level}` : null} label={nis2.maturity ? `Maturity: ${nis2.maturity.name}` : 'Maturity'}
                sub={nis2.maturityRule === 'Levels' ? 'by levels (NIS-28)' : undefined} />
              <Kpi value={nis2.gaps} label="Requirements with a gap" />
              <Kpi value={nis2.improvements} label="Linked improvements" />
              {/* NIS-30, NIS-31 */}
              <Kpi value={fmt(nis2.gapsTreatedRate, 0)} suffix=" %" label="Gaps handled" sub={`${nis2.gapsTreated ?? 0} gap(s) out of ${nis2.gaps} with an improvement`} />
              <Kpi value={nis2.delta == null ? null : `${nis2.delta > 0 ? '+' : ''}${fmt(nis2.delta)}`} suffix=" pts" label="Score trend"
                sub={nis2.previous ? <>since <Link to={`/assessments/${nis2.previous.id}`}>{nis2.previous.reference}</Link> ({fmt(nis2.previous.percent, 0)} %)</> : 'No previous validated assessment'} />
            </div>
            <HBars title="Score by pillar" unit=" %" max={100}
              data={nis2.pillars.map(p => ({ label: p.pillar, count: Math.round(p.percent ?? 0) }))} />
          </>
        )}
        {nis2Pending.length > 0 && (
          <p className="small chart-note">In progress: {nis2Pending.map((a, i) => (
            <span key={a.id}>{i > 0 && ', '}<Link to={`/assessments/${a.id}`}>{a.reference}</Link> ({a.status})</span>))}</p>
        )}
      </div>

      <div className="report-grid wide">
        {/* REP-44, DRG-20 : déclarations réglementaires de la période et respect des délais légaux. */}
        <div className="card">
          <h3 className="card-title">Regulatory notifications</h3>
          {regulatory.every(r => r.total === 0) ? <p className="muted small">No notification over the period.</p> : (
            <DataTable compact rows={regulatory} rowKey={r => r.regime} columns={[
              { h: 'Regime', v: r => <b>{r.regime}</b> },
              { h: 'Notifications', v: r => r.total },
              { h: 'Submitted', v: r => r.declared ?? 0 },
              { h: 'In progress', v: r => r.inProgress },
              { h: 'Not required', v: r => r.notRequired },
              { h: 'Deadlines met', className: 'small', cell: 'wide',
                v: r => r.steps.length === 0 ? null : r.steps.map(s => `${s.step}: ${s.onTime}/${s.sent} (${s.percent} %)`).join(' · ') },
            ]} />)}
        </div>
        {/* DRG-21 */}
        <Kpi value={fmt(data.qualificationHours)} suffix=" h" label="Average qualification time" sub="cyber incidents, from awareness" />
      </div>

      <ReportHeading>Service levels</ReportHeading>
      <div className="report-grid split">
        <div className="card">
          <h3 className="card-title">SLA compliance, by service</h3>
          {sla.byService.length === 0 ? <p className="muted small">No incident resolved with an SLA over the period.</p> : (
            <DataTable compact rows={sla.byService} rowKey={s => s.service} columns={[
              { h: 'Service', v: s => s.service },
              { h: 'Resolved', v: s => s.resolved },
              { h: 'Within SLA', v: s => s.withinSla },
              { h: 'Rate', v: s => <span className={`badge ${rateTone(s.rate)}`}>{fmt(s.rate)} %</span> },
            ]} />
          )}
          <h4 className="sub-title">SLAs to review</h4>
          {sla.toReview.length === 0 ? <p className="muted small">No active SLA with an overdue review.</p> : (
            <ul className="plain-list">{sla.toReview.map(a => (
              <li key={a.id}><Link to={`/agreements/${a.id}`}>{a.reference}</Link> {a.title} — {a.service}, review planned on {calendarFr(a.reviewDate)}</li>))}</ul>
          )}
        </div>
        {/* SLM-31 : disponibilité mesurée des SLA dotés d'une cible, sur la période. */}
        {availability.length > 0 && <div className="card">
          <h3 className="card-title">Availability of services under SLA</h3>
          <DataTable compact rows={availability} columns={[
            { h: 'SLA', v: a => <><Link to={`/agreements/${a.id}`}>{a.reference}</Link> {a.title}</> },
            { h: 'Service', v: a => a.service },
            { h: 'Availability', v: a => <span className={`badge ${a.met === false ? 't-bad' : 't-done'}`}>{a.percent == null ? '—' : `${fmt(a.percent, 2)} %`}</span> },
            { h: 'Target', v: a => `${a.target} %` },
            { h: 'Downtime', className: 'small', v: a => `${fmt(a.downtimeHours)} h, ${a.majorIncidents} major incident(s)` },
          ]} />
        </div>}
      </div>

      <ReportHeading tone="teal">Continual improvement</ReportHeading>
      {/* CSI-31, CSI-32 */}
      <div className="kpi-row">
        <Kpi value={fmt(improvements.completionDays)} suffix=" j" label="Average completion time" sub="from validation to completion" />
        <Kpi value={fmt(improvements.abandonRate)} suffix=" %" label="Improvement abandonment rate" />
      </div>
      <div className="report-grid">
        <HBars title="Improvements, by status" data={improvements.byStatus.map(s => ({ label: s.status, count: s.count }))}
          note={`${improvements.completed} improvement(s) completed over the period.`} />
        {/* CSI-30 */}
        <HBars title="Improvements completed, by source" data={improvements.completedBySource ?? []} />
      </div>

      <ReportHeading tone="amber">Knowledge</ReportHeading>
      <div className="kpi-row">
        <Kpi value={knowledge.published} label="Published articles" />
        <Kpi value={knowledge.publishedInPeriod} label="Published over the period" />
        <Kpi value={knowledge.reviewOverdue} label="Overdue article reviews" />
        <Kpi value={knowledge.drafts} label="Drafts" />
        {/* KB-31, KB-32 */}
        <Kpi value={fmt(knowledge.upToDate, 0)} suffix=" %" label="Up-to-date articles" sub="published, review not overdue" />
        <Kpi value={fmt(knowledge.incidentsWithArticle, 0)} suffix=" %" label="Incidents resolved with an article" />
      </div>
      {/* KB-30 */}
      {(knowledge.topUsed ?? []).length > 0 && <HBars title="Most used articles (linked incidents and requests)"
        data={knowledge.topUsed.map(a => ({ label: `${a.reference} ${a.title}`, count: a.uses }))} />}
    </div>
  )
}

export const complianceCsv = (d) => [
  { title: 'Regulatory notifications', header: ['Regime', 'Notifications', 'In progress', 'Not required', 'Step', 'Submissions', 'On time', '%'],
    rows: (d.regulatory ?? []).flatMap(r => (r.steps.length ? r.steps : [{ step: '', sent: 0, onTime: 0, percent: '' }])
      .map(s => [r.regime, r.total, r.inProgress, r.notRequired, s.step, s.sent, s.onTime, s.percent])) },
  { title: 'Notifications by outcome', header: ['Regime', 'Submitted', 'Not required'], rows: (d.regulatory ?? []).map(r => [r.regime, r.declared ?? 0, r.notRequired]) },
  ...(d.nis2 ? [
    { title: `NIS 2 — ${d.nis2.reference} ${d.nis2.title}`, header: ['Indicator', 'Value'], rows: [
      ['Score (%)', d.nis2.percent], ['Maturity', d.nis2.maturity ? `${d.nis2.maturity.level} — ${d.nis2.maturity.name}${d.nis2.maturityRule === 'Levels' ? ' (by levels)' : ''}` : ''],
      ['Requirements with a gap', d.nis2.gaps], ['Linked improvements', d.nis2.improvements],
      ['Gaps handled (%)', d.nis2.gapsTreatedRate ?? ''], ['Score trend (points)', d.nis2.delta ?? '']] },
    { title: 'NIS 2 — score by pillar', header: ['Pillar', 'Score (%)'], rows: d.nis2.pillars.map(p => [p.pillar, p.percent]) },
  ] : []),
  { title: 'SLA compliance by service', header: ['Service', 'Resolved', 'Within SLA', 'Rate (%)'],
    rows: d.sla.byService.map(s => [s.service, s.resolved, s.withinSla, s.rate]) },
  { title: 'SLAs to review', header: ['Reference', 'Title', 'Service', 'Review planned'], rows: d.sla.toReview.map(a => [a.reference, a.title, a.service, day(a.reviewDate)]) },
  { title: 'Improvements by status', header: ['Status', 'Count'], rows: d.improvements.byStatus.map(s => [s.status, s.count]) },
  { title: 'Improvements completed by source', header: ['Source', 'Count'], rows: (d.improvements.completedBySource ?? []).map(s => [s.label, s.count]) },
  { title: 'Improvement and notifications', header: ['Indicator', 'Value'], rows: [
    ['Average completion time (days)', d.improvements.completionDays ?? ''], ['Abandonment rate (%)', d.improvements.abandonRate ?? ''],
    ['Average qualification time (hours)', d.qualificationHours ?? '']] },
  { title: 'Availability of services under SLA', header: ['SLA', 'Service', 'Availability (%)', 'Target (%)', 'Downtime (hours)'],
    rows: (d.availability ?? []).map(a => [a.reference, a.service, a.percent, a.target, a.downtimeHours]) },
  { title: 'Knowledge', header: ['Indicator', 'Value'], rows: [
    ['Published articles', d.knowledge.published], ['Published over the period', d.knowledge.publishedInPeriod],
    ['Overdue reviews', d.knowledge.reviewOverdue], ['Drafts', d.knowledge.drafts],
    ['Up-to-date articles (%)', d.knowledge.upToDate ?? ''], ['Incidents resolved with an article (%)', d.knowledge.incidentsWithArticle ?? '']] },
  { title: 'Most used articles', header: ['Reference', 'Title', 'Uses'], rows: (d.knowledge.topUsed ?? []).map(a => [a.reference, a.title, a.uses]) },
]
