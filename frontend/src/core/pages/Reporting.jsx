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
import ContinuityTab, { continuityCsv } from './reporting/ContinuityTab'
import { useFeatures } from '../features'
import useManagesPerimeter from '../useManagesPerimeter'
import { day, downloadCsv } from './reporting/exportCsv'
import Notice from '../components/Notice'
import Tabs, { useTabs } from '../components/Tabs'
import Loading from '../components/Loading'
import { dateTimeFr, dayOf, shiftDay, calendarFr } from '../fields'

/**
 * Onglets du tableau de bord (REP-xx, docs/reference/reporting.md) :
 * `badge` — clé des alertes renvoyées par la synthèse (REP-07) ;
 * `service` — le filtre de service s'applique-t-il à l'onglet.
 */
export const TABS = [
  { id: 'overview', label: 'Synthèse globale', short: 'Synthèse', load: 'overview', View: Overview, csv: overviewCsv, service: true },
  { id: 'incidents', label: 'Incidents', load: 'incidents', View: IncidentsTab, csv: incidentsCsv, badge: 'incidents', service: true },
  { id: 'requests', label: 'Demandes', load: 'requests', View: RequestsTab, csv: requestsCsv, badge: 'requests', service: true },
  { id: 'problems', label: 'Problèmes', load: 'problems', View: ProblemsTab, csv: problemsCsv, badge: 'problems', service: true },
  { id: 'changes', label: 'Changements & projets', load: 'changes-projects', View: ChangesProjectsTab, csv: changesProjectsCsv, badge: 'changesProjects', service: false },
  { id: 'compliance', label: 'Conformité & métriques', short: 'Conformité', load: 'compliance', View: ComplianceTab, csv: complianceCsv, badge: 'compliance', service: true },
  { id: 'configuration', label: 'Configuration & inventaire', short: 'Configuration', load: 'configuration', View: ConfigurationTab, csv: configurationCsv, badge: 'configuration', service: false },
  // SCM-33 : gestionnaires, sur leurs périmètres.
  { id: 'continuity', label: 'Continuité', load: 'continuity', View: ContinuityTab, csv: continuityCsv, service: false, when: ({ manages }) => manages },
  // REP-70 : gestionnaires, une fonctionnalité assistée activée.
  { id: 'assisted', label: 'Fonctionnalités assistées', short: 'Assisté', load: 'assisted', View: AssistedTab, csv: assistedCsv, service: false,
    when: ({ features, manages }) => manages && ['assisted-ticket-triage', 'assisted-cmdb', 'assisted-drafting'].some(k => features.has(k)) },
]

export const PERIODS = [
  { id: '7', label: '7 derniers jours' },
  { id: '30', label: '30 derniers jours' },
  { id: '90', label: '90 derniers jours' },
  { id: '365', label: '12 derniers mois' },
  { id: 'custom', label: 'Personnalisée' },
]

/**
 * Bornes de la période choisie, au format attendu par l'API (bornes incluses) : des jours de
 * l'organisation (ORG-12), que l'API lit dans son fuseau.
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
  // PER-09 : les indicateurs portent sur mes périmètres ; on peut n'en retenir qu'un.
  const query = useMemo(() => ({ ...bounds, ...(service ? { service } : {}), ...(perimeter ? { perimeter } : {}) }),
    [bounds.from, bounds.to, service, perimeter])

  const [services, setServices] = useState([])
  const [overview, setOverview] = useState(null)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const tabIds = useTabs()
  const [printing, setPrinting] = useState(null)   // données de tous les onglets, le temps de l'impression

  const set = (changes) => setParams(p => {
    const next = new URLSearchParams(p)
    Object.entries(changes).forEach(([k, v]) => (v ? next.set(k, v) : next.delete(k)))
    return next
  }, { replace: true })

  useEffect(() => { api.services.list().then(l => setServices(l.map(s => s.title).sort((a, b) => a.localeCompare(b, 'fr')))).catch(() => {}) }, [])
  // La synthèse alimente aussi les badges des onglets : chargée quel que soit l'onglet ouvert.
  useEffect(() => { api.reports.dashboard('overview', query).then(setOverview).catch(e => setError(e.message)) }, [query])
  useEffect(() => {
    setError('')
    if (tab.id === 'overview') return
    api.reports.dashboard(tab.load, query).then(value => setData({ tab: tab.id, value })).catch(e => setError(e.message))
  }, [tab.id, query])

  // Export PDF (REP-08) : tous les onglets, imprimés par le navigateur.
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
    const timer = setTimeout(() => window.print(), 300)   // le temps du rendu des graphiques
    return () => { clearTimeout(timer); window.removeEventListener('afterprint', done) }
  }, [printing])

  // Données rattachées à l'onglet qui les a demandées : au changement d'onglet,
  // la vue ne reçoit jamais celles de l'onglet précédent.
  const current = tab.id === 'overview' ? overview : data?.tab === tab.id ? data.value : null
  const exportCsv = () => downloadCsv(`tafarina-${tab.id}-${bounds.from}-${bounds.to}.csv`, [
    { title: `Tafarina — ${tab.label}`, header: ['Période', 'Service', 'Périmètre'], rows: [[`${day(bounds.from)} – ${day(bounds.to)}`, tab.service ? service || 'Tous' : 'Sans objet',
      perimeter ? perimeterName(perimeters, Number(perimeter)) : 'Tous mes périmètres']] },
    ...tab.csv(current)])
  const badges = overview?.badges ?? {}

  return (
    <>
      <div className="report-head">
        <div>
          <h1 className="page-title">Reporting</h1>
          <p className="page-sub">Indicateurs des pratiques, sur la période et le service choisis.</p>
        </div>
        <div className="report-controls no-print">
          <div className="report-toolbar" role="search" aria-label="Filtres du tableau de bord">
            <label>Période
              <select value={period} onChange={e => set(e.target.value === 'custom'
                ? { period: 'custom', from: bounds.from, to: bounds.to } : { period: e.target.value, from: null, to: null })}>
                {PERIODS.map(p => <option key={p.id} value={p.id}>{p.label}</option>)}
              </select>
            </label>
            {period === 'custom' && <>
              <label>Du <input type="date" value={bounds.from} max={bounds.to} onChange={e => e.target.value && set({ from: e.target.value })} /></label>
              <label>Au <input type="date" value={bounds.to} min={bounds.from} onChange={e => e.target.value && set({ to: e.target.value })} /></label>
            </>}
            <label>Service
              <select value={service} onChange={e => set({ service: e.target.value })}>
                <option value="">Tous les services</option>
                {services.map(s => <option key={s} value={s}>{s}</option>)}
              </select>
            </label>
            {perimeters.length > 1 && <label>Périmètre
              <select value={perimeter} onChange={e => set({ perimeter: e.target.value })}>
                <option value="">Tous mes périmètres</option>
                {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
              </select>
            </label>}
          </div>
          <div className="report-export">
            <button className="btn ghost small" onClick={exportCsv} disabled={!current}>Exporter l'onglet (CSV / Excel)</button>
            <button className="btn small" onClick={exportPdf} disabled={!overview}>Rapport complet (PDF)</button>
          </div>
        </div>
      </div>

      <Tabs ids={tabIds} className="tabs report-tabs no-print" label="Onglets du tableau de bord" current={tab.id}
        onSelect={id => set({ tab: id === 'overview' ? null : id })}
        tabs={tabs.map(t => {
          const b = t.badge && badges[t.badge]
          return { id: t.id, label: t.label, content: <>{t.short ? <><span aria-hidden="true" title={t.label}>{t.short}</span><span className="sr-only">{t.label}</span></> : t.label}
            {/* #917 : l'espace sépare le libellé du compte dans le nom lu, « Incidents 3 alerte(s) », comme les onglets d'une fiche (#580). */}
            {b?.count > 0 && <>{' '}<span className={`tab-badge ${b.tone}`} aria-label={`${b.count} alerte(s)`}>{b.count}</span></>}</> }
        })} />

      <p className="print-only report-print-head">
        {/* Constat 9 : le périmètre, comme dans l'export CSV. */}
        Période du {calendarFr(bounds.from)} au {calendarFr(bounds.to)} — service : {service || 'tous'} — périmètre : {perimeter
          ? perimeterName(perimeters, Number(perimeter)) : 'tous mes périmètres'} — édité le {dateTimeFr(new Date())}
      </p>
      {service && !tab.service && !printing &&
        <p className="notice info small no-print">{tab.id === 'configuration'
          ? 'Le filtre de service ne s\'applique pas à la configuration : la CMDB est montrée en entier.'
          : 'Le filtre de service ne s\'applique pas aux changements ni aux projets, qui ne portent pas de service.'}</p>}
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
