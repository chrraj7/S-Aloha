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
import Pager from '../../../core/components/Pager'

// #959 : les listes se lisent par pages de SIZE ; recherche et tuile filtrent côté API, l'export reçoit la liste entière.
const SIZE = 50
const pct = (part, total) => (total ? Math.round((100 * part) / total) : null)
const yes = v => (v ? 'Oui' : 'Non')
// Le badge est réservé à ce qui demande une action ou atteste un état ; une date non renseignée s'écrit en gris.
const Tone = ({ map, value }) => (value === 'Non renseigné' || !value
  ? <span className="muted small">Non renseigné</span>
  : <span className={'badge ' + (map[value] ?? 't-closed')}>{value}</span>)

/** Portefeuille applicatif : gouvernance, criticité, cycle de vie, exigences RGPD et NIS 2 (CFG-43). */
function Applications({ rows }) {
  return (
    <DataTable compact rows={rows} rowClass={a => (a.governed ? undefined : 'warn-row')} empty="Aucune application." columns={[
      { h: 'Code', className: 'mono', cell: 'ref', v: a => a.appCode },
      // Constat 30 : écrit, pas seulement la couleur de la ligne (WCAG 1.4.1).
      { h: 'Application', cell: 'title', v: a => <><Link to={'/configuration/' + a.id}><b>{a.reference}</b> {a.title}</Link><div className="muted small">{a.status} · {a.environment}</div>
        {!a.governed && <span className="badge t-wait">Gouvernance incomplète</span>}</> },
      { h: 'Direction', v: a => a.businessUnit },
      { h: 'Propriétaire métier', v: a => a.businessOwnerDisplayName },
      { h: 'Responsable DSI', v: a => a.technicalOwnerDisplayName },
      { h: 'Criticité', cell: 'status', v: a => a.criticality && <span className={'badge crit-' + CRITICALITIES.indexOf(a.criticality)}>{a.criticality}</span> },
      { h: 'Cycle', v: a => a.appLifecycle },
      { h: 'RTO / RPO', className: 'mono nowrap', v: a => <>{a.rtoHours ?? '—'} h / {a.rpoHours ?? '—'} h</> },
      { h: 'RGPD', v: a => yes(a.gdprSensitive) },
      { h: 'NIS 2', v: a => yes(a.nis2Scope) },
    ]} />
  )
}

/** Actifs matériels : identification, garantie et fin de support (CFG-44, CFG-47). */
function Hardware({ rows }) {
  return (
    <DataTable compact rows={rows} empty="Aucun actif matériel." columns={[
      { h: 'Équipement', v: h => <><Link to={'/configuration/' + h.id}><b>{h.reference}</b> {h.title}</Link><div className="muted small">{h.status}{h.ipAddress && ` · ${h.ipAddress}`}</div></> },
      { h: 'Type', v: h => h.ciType },
      { h: 'Constructeur / modèle', v: h => [h.vendor, h.model].filter(Boolean).join(' ') },
      { h: 'N° de série', className: 'mono', v: h => h.serialNumber },
      { h: 'Emplacement', v: h => h.location },
      { h: 'Système', className: 'small', v: h => h.operatingSystem },
      { h: 'Garantie', v: h => <><Tone map={WARRANTY_TONES} value={h.warranty} />{h.warrantyExpiry && <div className="muted small">{calendarFr(h.warrantyExpiry)}</div>}</> },
      { h: 'Fin de support', v: h => <><Tone map={SUPPORT_TONES} value={h.supportState} />
        {h.supportDate && <div className="muted small">{calendarFr(h.supportDate)}{h.supportSource !== 'Fiche du CI' && ` · ${h.supportSource}`}</div>}</> },
    ]} />
  )
}

const TABS = [
  { id: 'applications', label: 'Portefeuille applicatif' },
  { id: 'hardware', label: 'Actifs matériels' },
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
  const [page, setPage] = useState(1)
  const [error, setError] = useState('')
  const filters = useMemo(() => ({ retired, list: tab.id, q: q.trim(), only }), [retired, tab.id, q, only])
  // Un filtre, un onglet ou « Inclure les retirés » changé repart de la première page.
  useEffect(() => { setPage(1) }, [filters])
  useEffect(() => {
    let alive = true   // une frappe rapide : seule la dernière réponse s'affiche
    api.configurationItems.inventory({ ...filters, page, size: SIZE })
      .then(d => { if (alive) { setData(d); setError('') } }).catch(e => alive && setError(e.message))
    return () => { alive = false }
  }, [filters, page])

  const apps = data?.applications ?? []
  const hardware = data?.hardware ?? []
  // L'export reprend la liste filtrée entière (sans `page`), pas la seule page affichée.
  const exportCsv = () => api.configurationItems.inventory(filters).then(all => csv(all.applications ?? [], all.hardware ?? []))
    .catch(e => setError(e.message))
  const csv = (apps, hardware) => downloadCsv(`tafarina-inventaire-${tab.id}-${todayIso()}.csv`, tab.id === 'applications'
    ? [{ title: 'Portefeuille applicatif', header: ['Code', 'Référence', 'Application', 'Statut', 'Environnement', 'Direction', 'Propriétaire métier',
        'Responsable DSI', 'Criticité', 'Cycle', 'RTO (h)', 'RPO (h)', 'RGPD', 'NIS 2', 'Gouvernance complète'],
        rows: apps.map(a => [a.appCode, a.reference, a.title, a.status, a.environment, a.businessUnit, a.businessOwnerDisplayName,
          a.technicalOwnerDisplayName, a.criticality, a.appLifecycle, a.rtoHours, a.rpoHours, yes(a.gdprSensitive), yes(a.nis2Scope), yes(a.governed)]) }]
    : [{ title: 'Actifs matériels', header: ['Référence', 'Équipement', 'Type', 'Statut', 'Constructeur', 'Modèle', 'N° de série', 'Emplacement',
        'Adresse IP', 'Système', 'Acquisition', 'Fin de garantie', 'Garantie', 'Fin de support', 'État du support', 'Source de la date'],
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
      <h1 className="page-title">Inventaire</h1>
      <p className="page-sub">Portefeuille applicatif et actifs matériels de vos périmètres, tenus dans la CMDB.</p>
      {error && <Notice tone="error">{error}</Notice>}
      {s && (
        <div className="kpi-row">
          <Kpi value={s.applications} label="Applications" {...pick('applications', s.applications - s.governed > 0 ? 'ungoverned' : '')}
            sub={s.applications ? `${pct(s.governed, s.applications)} % avec leur gouvernance complète` : null}
            alert={s.applications - s.governed > 0 ? `${s.applications - s.governed} à compléter` : null} />
          <Kpi value={s.hardware} label="Actifs matériels" {...pick('hardware', '')}
            sub={s.missingSerial ? `${s.missingSerial} équipement(s) sans numéro de série` : null} />
          <Kpi value={s.supportPassed} label="Fin de support dépassée" alert={s.supportPassed > 0 ? 'À remplacer ou isoler' : null}
            {...pick('hardware', 'Fin de support dépassée')}
            sub={s.supportNear ? `${s.supportNear} dans les 6 mois` : null} />
          <Kpi value={s.warrantyExpired} label="Garantie expirée" {...pick('hardware', 'Expirée')} />
        </div>
      )}

      <Tabs ids={tabIds} className="tabs no-print" tabs={TABS} current={tab.id} label="Inventaire"
        onSelect={id => { setOnly(''); setParams(id === 'applications' ? {} : { tab: id }, { replace: true }) }} />
      <div {...tabIds.panel(tab.id)}>
      <div className="registry-toolbar no-print" role="search" aria-label="Filtrer l’inventaire">
        <FilterField label="Rechercher dans l’inventaire" width={280}>
          <input type="search" value={q} onChange={e => setQ(e.target.value)} />
        </FilterField>
        <FilterField label={tab.id === 'applications' ? 'Gouvernance et criticité' : 'Support et garantie'} width={240}>
          <select value={only} onChange={e => setOnly(e.target.value)}>
            <option value="">Tout</option>
            {tab.id === 'applications'
              ? <><option value="ungoverned">Gouvernance incomplète</option>{CRITICALITIES.map(c => <option key={c} value={c}>Criticité {c.toLowerCase()}</option>)}</>
              : Object.keys(SUPPORT_TONES).concat('Expirée', 'Expire bientôt').map(v => <option key={v} value={v}>{v}</option>)}
          </select>
        </FilterField>
        <label className="check registry-mine"><input type="checkbox" checked={retired} onChange={e => setRetired(e.target.checked)} /> Inclure les retirés</label>
        <span className="registry-create with-actions">
          <button className="btn ghost small" onClick={exportCsv} disabled={!data}>Exporter (CSV / Excel)</button>
          <button className="btn small" onClick={() => window.print()} disabled={!data}>Imprimer</button>
        </span>
      </div>
      {!data && !error && <Loading />}
      {data && (tab.id === 'applications' ? <Applications rows={apps} /> : <Hardware rows={hardware} />)}
      {data && <Pager page={page} size={SIZE} total={data.total} label={tab.id === 'applications' ? 'Pages des applications' : 'Pages des actifs matériels'} onPage={setPage} />}
      </div>
      <p className="muted small gap-above-md">
        Fins de support : date de la fiche du CI, ou celle du référentiel <Link to="/settings/discovery?tab=eol">Fins de support</Link> dont
        le produit figure dans le système, le constructeur ou le modèle ; la plus proche l’emporte.
      </p>
    </>
  )
}
