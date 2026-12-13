import React, { useEffect, useMemo, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr, todayIso } from '../../../core/fields'
import { Kpi } from '../../../core/pages/reporting/charts'
import { downloadCsv, day } from '../../../core/pages/reporting/exportCsv'
import { CRITICALITIES, SUPPORT_TONES, WARRANTY_TONES } from '../config'
import Notice from '../../../core/components/Notice'
import Tabs, { useTabs } from '../../../core/components/Tabs'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'
import FilterField from '../../../core/components/FilterField'

const pct = (part, total) => (total ? Math.round((100 * part) / total) : null)
const yes = v => (v ? 'Yes' : 'No')
// Le badge est réservé à ce qui demande une action ou atteste un état ; une date non renseignée s'écrit en gris.
const Tone = ({ map, value }) => (value === 'Not specified' || !value
  ? <span className="muted small">Not specified</span>
  : <span className={'badge ' + (map[value] ?? 't-closed')}>{value}</span>)
const match = (text, q) => !q || text.some(t => (t ?? '').toLowerCase().includes(q.toLowerCase()))

/** Portefeuille applicatif : gouvernance, criticité, cycle de vie, exigences RGPD et NIS 2 (CFG-43). */
function Applications({ rows }) {
  return (
    <DataTable compact rows={rows} rowClass={a => (a.governed ? undefined : 'warn-row')} empty="No application." columns={[
      { h: 'Code', className: 'mono', cell: 'ref', v: a => a.appCode },
      // Constat 30 : écrit, pas seulement la couleur de la ligne (WCAG 1.4.1).
      { h: 'Application', cell: 'title', v: a => <><Link to={'/configuration/' + a.id}><b>{a.reference}</b> {a.title}</Link><div className="muted small">{a.status} · {a.environment}</div>
        {!a.governed && <span className="badge t-wait">Incomplete governance</span>}</> },
      { h: 'Department', v: a => a.businessUnit },
      { h: 'Business owner', v: a => a.businessOwnerDisplayName },
      { h: 'IT owner', v: a => a.technicalOwnerDisplayName },
      { h: 'Criticality', cell: 'status', v: a => a.criticality && <span className={'badge crit-' + CRITICALITIES.indexOf(a.criticality)}>{a.criticality}</span> },
      { h: 'Life cycle', v: a => a.appLifecycle },
      { h: 'RTO / RPO', className: 'mono nowrap', v: a => <>{a.rtoHours ?? '—'} h / {a.rpoHours ?? '—'} h</> },
      { h: 'GDPR', v: a => yes(a.gdprSensitive) },
      { h: 'NIS 2', v: a => yes(a.nis2Scope) },
    ]} />
  )
}

/** Actifs matériels : identification, garantie et fin de support (CFG-44, CFG-47). */
function Hardware({ rows }) {
  return (
    <DataTable compact rows={rows} empty="No hardware asset." columns={[
      { h: 'Device', v: h => <><Link to={'/configuration/' + h.id}><b>{h.reference}</b> {h.title}</Link><div className="muted small">{h.status}{h.ipAddress && ` · ${h.ipAddress}`}</div></> },
      { h: 'Type', v: h => h.ciType },
      { h: 'Vendor / model', v: h => [h.vendor, h.model].filter(Boolean).join(' ') },
      { h: 'Serial no.', className: 'mono', v: h => h.serialNumber },
      { h: 'Location', v: h => h.location },
      { h: 'Operating system', className: 'small', v: h => h.operatingSystem },
      { h: 'Warranty', v: h => <><Tone map={WARRANTY_TONES} value={h.warranty} />{h.warrantyExpiry && <div className="muted small">{calendarFr(h.warrantyExpiry)}</div>}</> },
      { h: 'End of support', v: h => <><Tone map={SUPPORT_TONES} value={h.supportState} />
        {h.supportDate && <div className="muted small">{calendarFr(h.supportDate)}{h.supportSource !== 'CI record' && ` · ${h.supportSource}`}</div>}</> },
    ]} />
  )
}

const TABS = [
  { id: 'applications', label: 'Application portfolio' },
  { id: 'hardware', label: 'Hardware assets' },
]

/** Rapport d'inventaire (CFG-39) : portefeuille applicatif et actifs matériels, export CSV et impression. */
export default function Inventory() {
  const [params, setParams] = useSearchParams()
  const tabIds = useTabs()
  const tab = TABS.find(t => t.id === params.get('tab')) ?? TABS[0]
  const [data, setData] = useState(null)
  const [retired, setRetired] = useState(false)
  const [q, setQ] = useState('')
  const [only, setOnly] = useState('')
  const [error, setError] = useState('')
  useEffect(() => { api.configurationItems.inventory(retired).then(setData).catch(e => setError(e.message)) }, [retired])

  const apps = useMemo(() => (data?.applications ?? []).filter(a =>
    match([a.title, a.reference, a.appCode, a.businessUnit, a.businessOwnerDisplayName, a.technicalOwnerDisplayName], q)
    && (!only || (only === 'ungoverned' ? !a.governed : a.criticality === only))), [data, q, only])
  const hardware = useMemo(() => (data?.hardware ?? []).filter(h =>
    match([h.title, h.reference, h.vendor, h.model, h.serialNumber, h.location, h.ipAddress, h.operatingSystem], q)
    && (!only || h.supportState === only || h.warranty === only)), [data, q, only])

  const exportCsv = () => downloadCsv(`s-aloha-inventory-${tab.id}-${todayIso()}.csv`, tab.id === 'applications'
    ? [{ title: 'Application portfolio', header: ['Code', 'Reference', 'Application', 'Status', 'Environment', 'Department', 'Business owner',
        'IT owner', 'Criticality', 'Cycle', 'RTO (h)', 'RPO (h)', 'GDPR', 'NIS 2', 'Complete governance'],
        rows: apps.map(a => [a.appCode, a.reference, a.title, a.status, a.environment, a.businessUnit, a.businessOwnerDisplayName,
          a.technicalOwnerDisplayName, a.criticality, a.appLifecycle, a.rtoHours, a.rpoHours, yes(a.gdprSensitive), yes(a.nis2Scope), yes(a.governed)]) }]
    : [{ title: 'Hardware assets', header: ['Reference', 'Device', 'Type', 'Status', 'Vendor', 'Model', 'Serial no.', 'Emplacement',
        'IP address', 'Operating system', 'Acquisition', 'End of warranty', 'Warranty', 'End of support', 'Support state', 'Date source'],
        rows: hardware.map(h => [h.reference, h.title, h.ciType, h.status, h.vendor, h.model, h.serialNumber, h.location, h.ipAddress,
          h.operatingSystem, day(h.purchaseDate), day(h.warrantyExpiry), h.warranty, day(h.supportDate), h.supportState, h.supportSource]) }])

  const s = data?.summary
  // Constat 31 : une tuile ouvre la liste qu'elle compte, filtre posé ; recliquée, elle l'ôte.
  const pick = (tabId, filter) => ({
    // Une tuile sans filtre ne fait qu'ouvrir son onglet : elle n'est jamais « enfoncée », l'onglet dit déjà où l'on est.
    pressed: filter !== '' && tab.id === tabId && only === filter,
    onSelect: () => {
      const again = tab.id === tabId && only === filter
      setParams(tabId === 'applications' ? {} : { tab: tabId }, { replace: true })
      setOnly(again ? '' : filter)
    },
  })
  return (
    <>
      <h1 className="page-title">Inventory</h1>
      <p className="page-sub">Application portfolio and hardware assets of your perimeters, kept in the CMDB.</p>
      {error && <Notice tone="error">{error}</Notice>}
      {s && (
        <div className="kpi-row">
          <Kpi value={s.applications} label="Applications" {...pick('applications', s.applications - s.governed > 0 ? 'ungoverned' : '')}
            sub={s.applications ? `${pct(s.governed, s.applications)} % with complete governance` : null}
            alert={s.applications - s.governed > 0 ? `${s.applications - s.governed} to complete` : null} />
          <Kpi value={s.hardware} label="Hardware assets" {...pick('hardware', '')}
            sub={s.missingSerial ? `${s.missingSerial} device(s) without a serial number` : null} />
          <Kpi value={s.supportPassed} label="End of support passed" alert={s.supportPassed > 0 ? 'To replace or isolate' : null}
            {...pick('hardware', 'End of support passed')}
            sub={s.supportNear ? `${s.supportNear} within 6 months` : null} />
          <Kpi value={s.warrantyExpired} label="Warranty expired" {...pick('hardware', 'Expired')} />
        </div>
      )}

      <Tabs ids={tabIds} className="tabs no-print" tabs={TABS} current={tab.id} label="Inventory"
        onSelect={id => { setOnly(''); setParams(id === 'applications' ? {} : { tab: id }, { replace: true }) }} />
      <div {...tabIds.panel(tab.id)}>
      <div className="registry-toolbar no-print" role="search" aria-label="Filter the inventory">
        <FilterField label="Search the inventory" width={280}>
          <input type="search" value={q} onChange={e => setQ(e.target.value)} />
        </FilterField>
        <FilterField label={tab.id === 'applications' ? 'Governance and criticality' : 'Support and warranty'} width={240}>
          <select value={only} onChange={e => setOnly(e.target.value)}>
            <option value="">All</option>
            {tab.id === 'applications'
              ? <><option value="ungoverned">Incomplete governance</option>{CRITICALITIES.map(c => <option key={c} value={c}>Criticality {c.toLowerCase()}</option>)}</>
              : Object.keys(SUPPORT_TONES).concat('Expired', 'Expiring soon').map(v => <option key={v} value={v}>{v}</option>)}
          </select>
        </FilterField>
        <label className="check registry-mine"><input type="checkbox" checked={retired} onChange={e => setRetired(e.target.checked)} /> Include retired ones</label>
        <span className="registry-create with-actions">
          <button className="btn ghost small" onClick={exportCsv} disabled={!data}>Export (CSV / Excel)</button>
          <button className="btn small" onClick={() => window.print()} disabled={!data}>Print</button>
        </span>
      </div>
      {!data && !error && <Loading />}
      {data && (tab.id === 'applications' ? <Applications rows={apps} /> : <Hardware rows={hardware} />)}
      </div>
      <p className="muted small gap-above-md">
        Ends of support: date from the CI record, or that of the reference <Link to="/settings/discovery?tab=eol">Ends of support</Link> whose product appears in the operating system, vendor or model; the closest one wins.
      </p>
    </>
  )
}
