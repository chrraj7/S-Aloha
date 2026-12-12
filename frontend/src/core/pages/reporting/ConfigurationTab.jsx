import React from 'react'
import { Link } from 'react-router-dom'
import { ColumnChart, HBars, Kpi, ReportHeading } from './charts'
import { date, dateTime, day, fmt, zoned } from './exportCsv'
import { calendarFr, dateTimeFr } from '../../fields'
import DataTable from '../../components/DataTable'

const SOURCES = { IpSweep: 'IP sweep', Snmp: 'SNMP', ActiveDirectory: 'Active Directory' }
const SUPPORT_TONE = { 'End of support passed': 't-bad', 'End of support near': 't-wait' }

/** Onglet Configuration et inventaire (REP-50 à REP-53) : état de la CMDB à date, découverte de la période. */
export default function ConfigurationTab({ data }) {
  const { kpis, staging, resilience } = data
  return (
    <div className="report-body">
      <ReportHeading>CMDB</ReportHeading>
      <div className="kpi-row">
        <Kpi value={kpis.cis} label="CIs in the CMDB (not retired)" sub={`${kpis.applications} application(s), ${kpis.hardware} hardware asset(s)`} />
        <Kpi value={fmt(kpis.portfolioCoverage, 0)} suffix=" %" label="Governed application portfolio"
          sub="Code, department, business owner, IT owner, criticality" />
        <Kpi value={kpis.supportPassed} label="Assets at end of support"
          alert={kpis.supportPassed > 0 ? 'Alert: obsolescence (NIS 2)' : null}
          sub={kpis.supportNear ? `${kpis.supportNear} within 6 months` : null} />
        {staging
          ? <Kpi value={staging.toReconcile + staging.conflicts} label="Assets to handle in the staging area"
              alert={staging.unknown > 0 ? `${staging.unknown} unknown asset(s)` : null}
              sub={<Link to="/configuration/staging">Open the staging area</Link>} />
          : <Kpi value={kpis.supportNear} label="Ends of support within 6 months" />}
        {/* CFG-32, CFG-34 */}
        <Kpi value={fmt(kpis.accuracy, 0)} suffix=" %" label="CMDB accuracy" sub={`CIs in service verified within the last 12 months, out of ${kpis.accuracyMeasured ?? 0} in service`} />
        <Kpi value={kpis.orphans} label="CIs without owner or relationship" />
      </div>

      {/* CAR-20 : la résilience des périmètres gérés (gestionnaires). */}
      {resilience && <>
        <ReportHeading tone="teal">Resilience</ReportHeading>
        <div className="kpi-row">
          <Kpi value={fmt(resilience.mapped, 0)} suffix=" %" label="Mapped services"
            sub={`At least one CI, out of ${resilience.services} service(s) in service`} />
          <Kpi value={fmt(resilience.withTargets, 0)} suffix=" %" label="Services with target RTO and RPO" />
          <Kpi value={resilience.exceedingRto} label="Services whose rebuild exceeds the RTO"
            alert={resilience.exceedingRto > 0 ? 'Alert: continuity (NIS 2)' : null}
            sub={<Link to="/configuration/resilience?tab=services">Service continuity</Link>} />
          <Kpi value={fmt(resilience.criticalComplete, 0)} suffix=" %" label="Critical components with a complete sheet"
            sub={<Link to="/configuration/resilience">{resilience.critical} critical component(s)</Link>} />
          <Kpi value={fmt(resilience.testsUpToDate, 0)} suffix=" %" label="Up-to-date restoration tests"
            sub={`Test successful within the last 12 months, out of ${resilience.components} mapped CI(s)`} />
        </div>
      </>}

      {/* CFG-33 */}
      {(data.topIncidentCis ?? []).length > 0 && <HBars title="CIs most involved in the period's incidents"
        data={data.topIncidentCis.map(c => ({ label: `${c.reference} ${c.title}`, count: c.incidents }))} />}

      <div className="report-grid">
        <HBars title="CIs by type" data={data.byType} empty="No CI." />
        <HBars title="CIs by environment" data={data.byEnvironment} empty="No CI." />
        <HBars title="CIs by status" data={data.byStatus} empty="No CI." />
        <HBars title="Applications by criticality" data={data.byCriticality} empty="No application." />
        <HBars title="Support of hardware assets" data={data.support} empty="No hardware asset."
          note="Date from the CI record or the end-of-support reference; “near”: less than 6 months." />
      </div>

      <ReportHeading tone="teal">Discovery and lifecycle</ReportHeading>
      {staging && (
        <div className="report-grid wide">
          <ColumnChart title="Discovery" days={staging.discovered} series={[
            { key: 'discovered', label: 'New discovered assets', slot: 1 },
            { key: 'reconciled', label: 'Reconciled assets', slot: 2 },
          ]} />
          <HBars title="Discovered assets by source" data={staging.bySource.map(s => ({ ...s, label: SOURCES[s.label] ?? s.label }))}
            empty="No discovered asset." />
        </div>
      )}

      <div className="report-grid wide">
        <div className="card">
          <h3 className="card-title">Assets at end of support</h3>
          {data.obsolete.length === 0 ? <p className="muted small">No asset at end of support, nor within 6 months.</p> : (
            <DataTable compact rows={data.obsolete} columns={[
              { h: 'CI', v: o => <><Link to={'/configuration/' + o.id}>{o.reference}</Link> {o.title}</> },
              { h: 'Type', v: o => o.ciType },
              { h: 'End of support', v: o => <span className={'badge ' + (SUPPORT_TONE[o.state] ?? 't-closed')}>{calendarFr(o.date)}</span> },
              { h: 'Source', className: 'small', v: o => o.source },
            ]} />
          )}
        </div>
        {staging && (
          <div className="card">
            <h3 className="card-title">Unknown assets (Shadow IT)</h3>
            <p className="muted small" style={{ marginBottom: 8 }}>Seen on the network, absent from the directory and without a reconciled CI.</p>
            {staging.unknownAssets.length === 0 ? <p className="muted small">None.</p> : (
              <DataTable compact rows={staging.unknownAssets} columns={[
                { h: 'Device', v: a => <><Link to={'/configuration/staging/' + a.id}>{a.hostname ?? a.ipAddress}</Link>{a.hostname && <span className="muted small"> {a.ipAddress}</span>}</> },
                { h: 'Type', v: a => a.detectedType },
                { h: 'Detected on', className: 'small', v: a => dateTimeFr(a.firstSeenAt) },
              ]} />
            )}
          </div>
        )}
      </div>
    </div>
  )
}

const bars = (title, rows) => ({ title, header: ['Value', 'Count'], rows: rows.map(r => [r.label, r.count]) })

export const configurationCsv = (d) => [
  { title: 'Key indicators', header: ['Indicator', 'Value'], rows: [
    ['CIs not retired', d.kpis.cis], ['Applications', d.kpis.applications],
    ['Governed application portfolio (%)', d.kpis.portfolioCoverage], ['Hardware assets', d.kpis.hardware],
    ['End of support passed', d.kpis.supportPassed], ['End of support within 6 months', d.kpis.supportNear],
    ['CMDB accuracy (%)', d.kpis.accuracy ?? ''], ['CIs in service measured', d.kpis.accuracyMeasured ?? ''], ['CIs without owner or relationship', d.kpis.orphans ?? ''],
    ...(d.staging ? [['Assets to reconcile', d.staging.toReconcile], ['Assets in conflict', d.staging.conflicts],
      ['Unknown assets', d.staging.unknown]] : []),
    // CAR-20
    ...(d.resilience ? [['Services in service (resilience)', d.resilience.services], ['Mapped services (%)', d.resilience.mapped ?? ''],
      ['Services with target RTO and RPO (%)', d.resilience.withTargets ?? ''], ['Services whose rebuild exceeds the RTO', d.resilience.exceedingRto],
      ['Critical components', d.resilience.critical], ['Critical components with a complete sheet (%)', d.resilience.criticalComplete ?? ''],
      ['Mapped CIs', d.resilience.components], ['Up-to-date restoration tests (%)', d.resilience.testsUpToDate ?? '']] : [])] },
  bars('CIs by type', d.byType), bars('CIs by environment', d.byEnvironment), bars('CIs by status', d.byStatus),
  bars('Applications by criticality', d.byCriticality), bars('Support of hardware assets', d.support),
  { title: 'CIs most involved in incidents', header: ['Reference', 'CI', 'Type', 'Incidents'], rows: (d.topIncidentCis ?? []).map(c => [c.reference, c.title, c.ciType, c.incidents]) },
  { title: 'CIs without owner or relationship', header: ['Reference', 'CI', 'Type', 'Status'], rows: (d.orphanCis ?? []).map(c => [c.reference, c.title, c.ciType, c.status]) },
  { title: 'Assets at end of support', header: ['Reference', 'CI', 'Type', 'State', 'Date', 'Source'],
    rows: d.obsolete.map(o => [o.reference, o.title, o.ciType, o.state, day(o.date), o.source]) },
  ...(d.staging ? [
    { title: 'Discovery per day', header: ['Day', 'New assets', 'Reconciled'],
      rows: d.staging.discovered.map(x => [date(x.date), x.discovered, x.reconciled]) },
    { title: 'Unknown assets', header: ['Host name', 'IP address', 'Type', 'Sources', zoned('Detected on')],
      rows: d.staging.unknownAssets.map(a => [a.hostname, a.ipAddress, a.detectedType, a.sources, dateTime(a.firstSeenAt)]) },
  ] : []),
]
