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
const SHORT = [[/^durée/, 'Durée'], [/^procédure/, 'Procédure'], [/^test/, 'Test']]
function Missing({ items }) {
  return <span>Il manque : {items.map(m => (
    <span key={m} className="badge t-wait" title={m} style={{ marginRight: 4 }}>{SHORT.find(([re]) => re.test(m))?.[1] ?? m}<span className="sr-only"> ({m})</span></span>))}</span>
}

/** Criticité en badge, au même ton que dans l'inventaire. */
const criticality = c => c && <span className={'badge crit-' + CRITICALITIES.indexOf(c)}>{c}</span>

const TABS = [
  { id: 'critical', label: 'Composants critiques' },
  { id: 'tests', label: 'Tests de restauration à refaire' },
  { id: 'services', label: 'Continuité des services' },
]
const hours = h => h == null ? '—' : `${String(h).replace('.', ',')} h`

function Critical({ rows }) {
  if (rows.length === 0) return <p className="muted">Aucun composant critique : aucun CI de vos périmètres ne touche un service de criticité Élevée ni une application Vitale.</p>
  return (
    <DataTable wrap={false} label="Composants critiques" rows={rows} columns={[
      { h: 'CI', v: c => <Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link> },
      { h: 'Type', v: c => c.ciType },
      { h: 'Services touchés', v: c => <span title={c.touches.join('\n')}>{c.services}</span> },
      { h: 'Criticité la plus haute', v: c => criticality(c.highestCriticality) },
      { h: 'RTO cible le plus court', v: c => hours(c.shortestRtoHours) },
      { h: 'Fiche de reconstruction', cell: 'wide', v: c => c.complete ? <span className="badge t-done">Complète</span> : <Missing items={c.missing} /> },
    ]} />
  )
}

function Due({ rows }) {
  if (rows.length === 0) return <p className="muted">Aucun test de restauration à refaire.</p>
  return (
    <DataTable wrap={false} label="Tests de restauration à refaire" rows={rows} columns={[
      { h: 'CI', v: c => <Link to={'/configuration/' + c.id}><b>{c.reference}</b> {c.title}</Link> },
      { h: 'Dernier test réussi', cell: 'wide', v: c => c.lastSuccess ? calendarFr(c.lastSuccess) : 'Jamais testé' },
    ]} />
  )
}

function Services({ rows }) {
  if (rows.length === 0) return <p className="muted">Aucun service en service.</p>
  return (
    <DataTable wrap={false} label="Continuité des services" rows={rows} columns={[
      { h: 'Service', v: s => <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link> },
      { h: 'Criticité', v: s => criticality(s.criticality) },
      { h: 'RTO / RPO cibles', v: s => <>{hours(s.rtoHours)} / {hours(s.rpoHours)}</> },
      { h: 'Durée estimée', cell: 'wide',
        v: s => s.cycle ? 'Cycle : aucun ordre' : s.estimatedHours == null ? `Incomplète (${s.missingDurations} CI sans durée)` : hours(s.estimatedHours) },
      { h: 'Écarts', cell: 'wide', v: s => s.issues.length > 0 && <ul style={{ margin: 0, paddingLeft: 16 }}>{s.issues.map((i, k) => <li key={k}>{i.message}</li>)}</ul> },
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
