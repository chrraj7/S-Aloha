// Pratiques › Configuration › Résilience (F19) : composants critiques (CAR-14), tests de restauration à refaire
// (CAR-17), continuité des services — durée estimée de reconstruction et écarts (CAR-13, CAR-18).
import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr } from '../../../core/fields'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import Tabs, { useTabs } from '../../../core/components/Tabs'

const TABS = [
  { id: 'critical', label: 'Composants critiques' },
  { id: 'tests', label: 'Tests de restauration à refaire' },
  { id: 'services', label: 'Continuité des services' },
]
const hours = h => h == null ? '—' : `${String(h).replace('.', ',')} h`

function Critical({ rows }) {
  if (rows.length === 0) return <p className="muted">Aucun composant critique : aucun CI de vos périmètres ne touche un service de criticité Élevée ni une application Vitale.</p>
  return (
    <table aria-label="Composants critiques">
      <thead><tr><th>CI</th><th>Type</th><th>Services touchés</th><th>Criticité la plus haute</th><th>RTO cible le plus court</th><th>Fiche de reconstruction</th></tr></thead>
      <tbody>{rows.map(c => (
        <tr key={c.id}>
          <td><Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link></td><td>{c.ciType}</td>
          <td title={c.touches.join('\n')}>{c.services}</td><td>{c.highestCriticality}</td><td>{hours(c.shortestRtoHours)}</td>
          <td>{c.complete ? 'Complète' : `Il manque ${c.missing.join(', ')}`}</td>
        </tr>))}</tbody>
    </table>
  )
}

function Due({ rows }) {
  if (rows.length === 0) return <p className="muted">Aucun test de restauration à refaire.</p>
  return (
    <table aria-label="Tests de restauration à refaire">
      <thead><tr><th>CI</th><th>Dernier test réussi</th></tr></thead>
      <tbody>{rows.map(c => (
        <tr key={c.id}>
          <td><Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link></td>
          <td>{c.lastSuccess ? calendarFr(c.lastSuccess) : 'Jamais testé'}</td>
        </tr>))}</tbody>
    </table>
  )
}

function Services({ rows }) {
  if (rows.length === 0) return <p className="muted">Aucun service en service.</p>
  return (
    <table aria-label="Continuité des services">
      <thead><tr><th>Service</th><th>Criticité</th><th>RTO / RPO cibles</th><th>Durée estimée</th><th>Écarts</th></tr></thead>
      <tbody>{rows.map(s => (
        <tr key={s.id}>
          <td><Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link></td><td>{s.criticality}</td>
          <td>{hours(s.rtoHours)} / {hours(s.rpoHours)}</td>
          <td>{s.cycle ? 'Cycle : aucun ordre' : s.estimatedHours == null ? `Incomplète (${s.missingDurations} CI sans durée)` : hours(s.estimatedHours)}</td>
          <td>{s.issues.length === 0 ? '—' : <ul style={{ margin: 0, paddingLeft: 16 }}>{s.issues.map((i, k) => <li key={k}>{i.message}</li>)}</ul>}</td>
        </tr>))}</tbody>
    </table>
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
      <h1 className="page-title">Résilience</h1>
      <p className="page-sub">Ce qui est critique, ce qui reste à tester, et le temps qu’il faudrait pour reconstruire chaque service.</p>
      <Tabs ids={tabIds} className="tabs" tabs={TABS} current={tab.id} label="Résilience"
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
