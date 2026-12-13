// Pratiques › Configuration › Résilience (F19) : composants critiques (CAR-14), tests de restauration à refaire
// (CAR-17), continuité des services — durée estimée de reconstruction et écarts (CAR-13, CAR-18).
import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr } from '../../../core/fields'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import Tabs, { useTabs } from '../../../core/components/Tabs'
import DataTable from '../../../core/components/DataTable'
import { CRITICALITIES } from '../config'

/** Ce qui manque à une fiche de reconstruction, en mots courts ; le détail au survol et pour les lecteurs d'écran. */
const SHORT = [[/duration/, 'Duration'], [/^procedure/, 'Procedure'], [/test/, 'Test']]
function Missing({ items }) {
  return <span>Missing: {items.map(m => (
    <span key={m} className="badge t-wait missing-item" title={m}>{SHORT.find(([re]) => re.test(m))?.[1] ?? m}<span className="sr-only"> ({m})</span></span>))}</span>
}

/** Criticité en badge, au même ton que dans l'inventaire. */
const criticality = c => c && <span className={'badge crit-' + CRITICALITIES.indexOf(c)}>{c}</span>

const TABS = [
  { id: 'critical', label: 'Critical components' },
  { id: 'tests', label: 'Restoration tests to redo' },
  { id: 'services', label: 'Service continuity' },
]
const hours = h => h == null ? '—' : `${String(h).replace('.', ',')} h`

function Critical({ rows }) {
  if (rows.length === 0) return <p className="muted">No critical component: no CI of your perimeters affects a service of High criticality or a Vital application.</p>
  return (
    <DataTable wrap={false} label="Critical components" rows={rows} columns={[
      { h: 'CI', v: c => <Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link> },
      { h: 'Type', v: c => c.ciType },
      { h: 'Affected services', v: c => <span title={c.touches.join('\n')}>{c.services}</span> },
      { h: 'Highest criticality', v: c => criticality(c.highestCriticality) },
      { h: 'Shortest target RTO', v: c => hours(c.shortestRtoHours) },
      { h: 'Rebuild sheet', cell: 'wide', v: c => c.complete ? <span className="badge t-done">Complete</span> : <Missing items={c.missing} /> },
    ]} />
  )
}

function Due({ rows }) {
  if (rows.length === 0) return <p className="muted">No restoration test to redo.</p>
  return (
    <DataTable wrap={false} label="Restoration tests to redo" rows={rows} columns={[
      { h: 'CI', v: c => <Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link> },
      { h: 'Last successful test', cell: 'wide', v: c => c.lastSuccess ? calendarFr(c.lastSuccess) : 'Never tested' },
    ]} />
  )
}

function Services({ rows }) {
  if (rows.length === 0) return <p className="muted">No service in service.</p>
  return (
    <DataTable wrap={false} label="Service continuity" rows={rows} columns={[
      { h: 'Service', v: s => <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link> },
      { h: 'Criticality', v: s => criticality(s.criticality) },
      { h: 'Target RTO / RPO', v: s => <>{hours(s.rtoHours)} / {hours(s.rpoHours)}</> },
      { h: 'Estimated duration', cell: 'wide',
        v: s => s.cycle ? 'Cycle: no order' : s.estimatedHours == null ? `Incomplete (${s.missingDurations} CIs without a duration)` : hours(s.estimatedHours) },
      { h: 'Gaps', cell: 'wide', v: s => s.issues.length > 0 && <ul className="issue-list">{s.issues.map((i, k) => <li key={k}>{i.message}</li>)}</ul> },
    ]} />
  )
}

export default function Resilience() {
  const [params, setParams] = useSearchParams()
  const tab = TABS.find(t => t.id === params.get('tab')) ?? TABS[0]
  const tabIds = useTabs()
  const [data, setData] = useState({})
  const [error, setError] = useState('')
  useEffect(() => {
    const load = { critical: api.configurationItems.critical, tests: api.configurationItems.restorationDue, services: api.services.continuity }[tab.id]
    if (data[tab.id]) return
    load().then(rows => setData(d => ({ ...d, [tab.id]: rows }))).catch(e => setError(e.message))
  }, [tab.id, data])
  const rows = data[tab.id]
  return (
    <>
      <h1 className="page-title">Resilience</h1>
      <p className="page-sub">What is critical, what remains to be tested, and the time it would take to rebuild each service.</p>
      <Tabs ids={tabIds} className="tabs" tabs={TABS} current={tab.id} label="Resilience"
        onSelect={id => setParams(id === 'critical' ? {} : { tab: id }, { replace: true })} />
      <div {...tabIds.panel(tab.id)}>
        {error && <Notice tone="error">{error}</Notice>}
        {!rows && !error && <Loading />}
        {rows && tab.id === 'critical' && <Critical rows={rows} />}
        {rows && tab.id === 'tests' && <Due rows={rows} />}
        {rows && tab.id === 'services' && <Services rows={rows} />}
      </div>
    </>
  )
}
