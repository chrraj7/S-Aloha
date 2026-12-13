import React, { useEffect, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../../api'
import usePerimeters, { perimeterName } from '../usePerimeters'
import Overview, { overviewCsv } from './reporting/Overview'
import IncidentsTab, { incidentsCsv } from './reporting/IncidentsTab'
import ProblemsTab, { problemsCsv } from './reporting/ProblemsTab'
import RequestsTab, { requestsCsv } from './reporting/RequestsTab'
import ChangesProjectsTab, { changesProjectsCsv } from './reporting/ChangesProjectsTab'
import ComplianceTab, { complianceCsv } from './reporting/ComplianceTab'
import ConfigurationTab, { configurationCsv } from './reporting/ConfigurationTab'
import AssistedTab, { assistedCsv } from './reporting/AssistedTab'
import { useFeatures } from '../features'
import useManagesPerimeter from '../useManagesPerimeter'
import { day, downloadCsv } from './reporting/exportCsv'
import Notice from '../components/Notice'
import Tabs, { useTabs } from '../components/Tabs'
import Loading from '../components/Loading'
import { dateTimeFr, dayOf, shiftDay, calendarFr } from '../fields'

/**
 * Dashboard tabs (REP-xx, docs/reference/reporting.md):
 * `badge` — key of the alerts returned by the summary (REP-07);
 * `service` — does the service filter apply to the tab.
 */
export const TABS = [
  { id: 'overview', label: 'Overall summary', short: 'Summary', load: 'overview', View: Overview, csv: overviewCsv, service: true },
  { id: 'incidents', label: 'Incidents', load: 'incidents', View: IncidentsTab, csv: incidentsCsv, badge: 'incidents', service: true },
  { id: 'requests', label: 'Requests', load: 'requests', View: RequestsTab, csv: requestsCsv, badge: 'requests', service: true },
  { id: 'problems', label: 'Problems', load: 'problems', View: ProblemsTab, csv: problemsCsv, badge: 'problems', service: true },
  { id: 'changes', label: 'Changes & projects', load: 'changes-projects', View: ChangesProjectsTab, csv: changesProjectsCsv, badge: 'changesProjects', service: false },
  { id: 'compliance', label: 'Compliance & metrics', short: 'Compliance', load: 'compliance', View: ComplianceTab, csv: complianceCsv, badge: 'compliance', service: true },
  { id: 'configuration', label: 'Configuration & inventory', short: 'Configuration', load: 'configuration', View: ConfigurationTab, csv: configurationCsv, badge: 'configuration', service: false },
  // REP-70: managers, an assisted feature enabled.
  { id: 'assisted', label: 'Assisted features', short: 'Assisted', load: 'assisted', View: AssistedTab, csv: assistedCsv, service: false,
    when: ({ features, manages }) => manages && ['assisted-ticket-triage', 'assisted-cmdb', 'assisted-drafting'].some(k => features.has(k)) },
]

export const PERIODS = [
  { id: '7', label: 'Last 7 days' },
  { id: '30', label: 'Last 30 days' },
  { id: '90', label: 'Last 90 days' },
  { id: '365', label: 'Last 12 months' },
  { id: 'custom', label: 'Custom' },
]

/**
 * Bounds of the chosen period, in the format expected by the API (bounds included): days of the
 * organisation (ORG-12), which the API reads in its time zone.
 */
export function periodBounds(period, from, to, today = new Date()) {
  if (period === 'custom' && from && to) return { from, to }
  const last = typeof today === 'string' ? today : dayOf(today)
  return { from: shiftDay(last, -(Number(period) || 30) + 1), to: last }
}

export default function Reporting() {
  const [params, setParams] = useSearchParams()
  const features = useFeatures()
  const manages = useManagesPerimeter()
  const tabs = TABS.filter(t => !t.when || t.when({ features, manages }))
  const tab = tabs.find(t => t.id === params.get('tab')) ?? tabs[0]
  const period = params.get('period') ?? '30'
  const service = params.get('service') ?? ''
  const perimeter = params.get('perimeter') ?? ''
  const perimeters = usePerimeters()
  const bounds = periodBounds(period, params.get('from'), params.get('to'))
  // PER-09: the indicators cover my perimeters; one can keep just one.
  const query = useMemo(() => ({ ...bounds, ...(service ? { service } : {}), ...(perimeter ? { perimeter } : {}) }),
    [bounds.from, bounds.to, service, perimeter])

  const [services, setServices] = useState([])
  const [overview, setOverview] = useState(null)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const tabIds = useTabs()
  const [printing, setPrinting] = useState(null)   // data of all the tabs, while printing

  const set = (changes) => setParams(p => {
    const next = new URLSearchParams(p)
    Object.entries(changes).forEach(([k, v]) => (v ? next.set(k, v) : next.delete(k)))
    return next
  }, { replace: true })

  useEffect(() => { api.services.list().then(l => setServices(l.map(s => s.title).sort((a, b) => a.localeCompare(b, 'fr')))).catch(() => {}) }, [])
  // The summary also feeds the tab badges: loaded whatever the open tab.
  useEffect(() => { api.reports.dashboard('overview', query).then(setOverview).catch(e => setError(e.message)) }, [query])
  useEffect(() => {
    setError('')
    if (tab.id === 'overview') return
    api.reports.dashboard(tab.load, query).then(value => setData({ tab: tab.id, value })).catch(e => setError(e.message))
  }, [tab.id, query])

  // PDF export (REP-08): all the tabs, printed by the browser.
  const exportPdf = async () => {
    try {
      const all = await Promise.all(tabs.map(t => t.id === 'overview' ? overview : api.reports.dashboard(t.load, query)))
      setPrinting(all)
    } catch (e) { setError(e.message) }
  }
  useEffect(() => {
    if (!printing) return
    const done = () => setPrinting(null)
    window.addEventListener('afterprint', done, { once: true })
    const timer = setTimeout(() => window.print(), 300)   // while the charts render
    return () => { clearTimeout(timer); window.removeEventListener('afterprint', done) }
  }, [printing])

  // Data tied to the tab that requested it: when the tab changes,
  // the view never receives the previous tab's data.
  const current = tab.id === 'overview' ? overview : data?.tab === tab.id ? data.value : null
  const exportCsv = () => downloadCsv(`s-aloha-${tab.id}-${bounds.from}-${bounds.to}.csv`, [
    { title: `S-Aloha — ${tab.label}`, header: ['Period', 'Service', 'Perimeter'], rows: [[`${day(bounds.from)} – ${day(bounds.to)}`, tab.service ? service || 'All' : 'Not applicable',
      perimeter ? perimeterName(perimeters, Number(perimeter)) : 'All my perimeters']] },
    ...tab.csv(current)])
  const badges = overview?.badges ?? {}

  return (
    <>
      <div className="report-head">
        <div>
          <h1 className="page-title">Reporting</h1>
          <p className="page-sub">Practice indicators, over the chosen period and service.</p>
        </div>
        <div className="report-controls no-print">
          <div className="report-toolbar" role="search" aria-label="Dashboard filters">
            <label>Period
              <select value={period} onChange={e => set(e.target.value === 'custom'
                ? { period: 'custom', from: bounds.from, to: bounds.to } : { period: e.target.value, from: null, to: null })}>
                {PERIODS.map(p => <option key={p.id} value={p.id}>{p.label}</option>)}
              </select>
            </label>
            {period === 'custom' && <>
              <label>From <input type="date" value={bounds.from} max={bounds.to} onChange={e => e.target.value && set({ from: e.target.value })} /></label>
              <label>To <input type="date" value={bounds.to} min={bounds.from} onChange={e => e.target.value && set({ to: e.target.value })} /></label>
            </>}
            <label>Service
              <select value={service} onChange={e => set({ service: e.target.value })}>
                <option value="">All services</option>
                {services.map(s => <option key={s} value={s}>{s}</option>)}
              </select>
            </label>
            {perimeters.length > 1 && <label>Perimeter
              <select value={perimeter} onChange={e => set({ perimeter: e.target.value })}>
                <option value="">All my perimeters</option>
                {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
              </select>
            </label>}
          </div>
          <div className="report-export">
            <button className="btn ghost small" onClick={exportCsv} disabled={!current}>Export the tab (CSV / Excel)</button>
            <button className="btn small" onClick={exportPdf} disabled={!overview}>Full report (PDF)</button>
          </div>
        </div>
      </div>

      <Tabs ids={tabIds} className="tabs report-tabs no-print" label="Dashboard tabs" current={tab.id}
        onSelect={id => set({ tab: id === 'overview' ? null : id })}
        tabs={tabs.map(t => {
          const b = t.badge && badges[t.badge]
          return { id: t.id, label: t.label, content: <>{t.short ? <><span aria-hidden="true" title={t.label}>{t.short}</span><span className="sr-only">{t.label}</span></> : t.label}
            {b?.count > 0 && <span className={`tab-badge ${b.tone}`} aria-label={`${b.count} alert(s)`}>{b.count}</span>}</> }
        })} />

      <p className="print-only report-print-head">
        {/* Finding 9: the perimeter, as in the CSV export. */}
        Period from {calendarFr(bounds.from)} to {calendarFr(bounds.to)} — service: {service || 'all'} — perimeter: {perimeter
          ? perimeterName(perimeters, Number(perimeter)) : 'all my perimeters'} — generated on {dateTimeFr(new Date())}
      </p>
      {service && !tab.service && !printing &&
        <p className="notice info small no-print">{tab.id === 'configuration'
          ? 'The service filter does not apply to configuration: the CMDB is shown in full.'
          : 'The service filter does not apply to changes or projects, which carry no service.'}</p>}
      {error && <Notice tone="error">{error}</Notice>}

      {printing ? tabs.map((t, i) => (
        <section key={t.id} className="report-section">
          <h2 className="report-section-title">{t.label}</h2>
          <t.View data={printing[i]} />
        </section>
      )) : current ? <div {...tabIds.panel(tab.id)}><tab.View data={current} /></div>
        : !error && <Loading />}
    </>
  )
}
