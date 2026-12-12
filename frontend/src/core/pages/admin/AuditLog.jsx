import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr, todayIso, shiftDay } from '../../fields'
import { ITEM_TYPES, hrefOf } from '../../itemTypes'
import Notice from '../../components/Notice'
import DataTable from '../../components/DataTable'
import FilterField from '../../components/FilterField'
import Pager from '../../components/Pager'
import { labelsOf, show } from '../../components/History'
import { incidentConfig } from '../../../modules/incident-management/config'
import { requestConfig } from '../../../modules/service-request-management/config'
import { problemConfig } from '../../../modules/problem-management/config'
import { changeConfig } from '../../../modules/change-enablement/config'
import { ciConfig } from '../../../modules/service-configuration-management/config'
import { serviceConfig, agreementConfig } from '../../../modules/service-level-management/config'
import { knowledgeConfig } from '../../../modules/knowledge-management/config'
import { improvementConfig } from '../../../modules/continual-improvement/config'
import { assessmentConfig } from '../../../modules/compliance-assessment/config'
import { declarationConfig } from '../../../modules/regulatory-notifications/config'
import { projectConfig } from '../../../modules/project-management/config'

// Le journal nomme un champ comme la fiche le nomme (« Assigné à », pas `ownerId`) : mêmes libellés que l'historique
// d'une fiche, pris dans la configuration de la pratique ; un champ inconnu garde son nom technique.
const LABELS = Object.fromEntries(Object.entries({
  incident: incidentConfig, request: requestConfig, problem: problemConfig, change: changeConfig, ci: ciConfig,
  service: serviceConfig, agreement: agreementConfig([]), article: knowledgeConfig, improvement: improvementConfig,
  assessment: assessmentConfig, notification: declarationConfig, project: projectConfig,
}).map(([type, config]) => [type, labelsOf(config.fields)]))
const fieldLabel = a => (a.field === 'status' ? 'Statut' : LABELS[a.entityType]?.[a.field] ?? a.field)


const ACTIONS = ['Création', 'Modification', 'Transition', 'Transition forcée', 'Suppression', 'Lien ajouté', 'Lien retiré']
// OPT-08 : origine d'une modification (saisie, ou proposition appliquée d'une fonctionnalité optionnelle).
const ORIGINS = ['Saisie', 'Tri assisté des tickets', 'CMDB assistée']

/** Administration → Journal d'audit (ADM-30, ADM-31) : toutes pratiques, filtres, export CSV. */
export default function AuditLog() {
  // ORG-12 : les 30 derniers jours de l'organisation, bornes comprises.
  const today = todayIso()
  const [f, setF] = useState({ author: '', type: '', action: '', reference: '', origin: '',
    from: shiftDay(today, -29), to: today })
  const [page, setPage] = useState(1)
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  const params = Object.fromEntries(Object.entries(f).filter(([, v]) => v))
  const load = (p = page) => api.admin.audit({ ...params, page: p }).then(d => { setData(d); setError('') }).catch(e => setError(e.message))
  useEffect(() => { load(page) }, [page])
  const search = () => { setPage(1); load(1) }
  const set = k => e => setF({ ...f, [k]: e.target.value })

  return (
    <>
      <h1 className="page-title">Journal d'audit</h1>
      <p className="page-sub">Toutes les créations, modifications, transitions, suppressions et liens, toutes pratiques confondues.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <div className="registry-toolbar" role="search" aria-label="Filtres du journal">
        <FilterField label="Auteur" width={180}>
          <input value={f.author} onChange={set('author')} onKeyDown={e => e.key === 'Enter' && search()} />
        </FilterField>
        <FilterField label="Référence" width={160}>
          <input value={f.reference} onChange={set('reference')} onKeyDown={e => e.key === 'Enter' && search()} />
        </FilterField>
        <FilterField label="Pratique" width={180}>
          <select value={f.type} onChange={set('type')}>
            <option value="">Toutes les pratiques</option>
            {Object.entries(ITEM_TYPES).map(([k, t]) => <option key={k} value={k}>{t.label}</option>)}
          </select>
        </FilterField>
        <FilterField label="Action" width={180}>
          <select value={f.action} onChange={set('action')}>
            <option value="">Toutes les actions</option>
            {ACTIONS.map(a => <option key={a}>{a}</option>)}
          </select>
        </FilterField>
        <FilterField label="Origine" width={190}>
          <select value={f.origin} onChange={set('origin')}>
            <option value="">Toutes les origines</option>
            {ORIGINS.map(o => <option key={o}>{o}</option>)}
          </select>
        </FilterField>
        <FilterField label="Du"><input type="date" value={f.from} max={f.to} onChange={set('from')} /></FilterField>
        <FilterField label="au"><input type="date" value={f.to} min={f.from} onChange={set('to')} /></FilterField>
        <button className="btn" onClick={search}>Filtrer</button>
        <button className="btn ghost registry-create" onClick={() => api.admin.auditExport(params).catch(e => setError(e.message))}
          disabled={!data?.total}>Exporter (CSV / Excel)</button>
      </div>
      {data && <p className="muted small" style={{ marginBottom: 8 }}>{data.total} ligne(s){data.total > 10000 && ' — l\'export en garde les 10 000 plus récentes'}.</p>}
      <DataTable compact rows={data?.items ?? []} empty={data ? 'Aucune ligne pour ces filtres.' : undefined} columns={[
        { h: 'Date', className: 'small mono', cell: 'ref', v: a => dateTimeFr(a.at) },
        { h: 'Auteur', cell: 'status', v: a => a.authorDisplayName },
        { h: 'Enregistrement', cell: 'title', v: a => <>{a.action === 'Suppression' || !ITEM_TYPES[a.entityType] ? <b>{a.reference}</b>
          : <Link to={hrefOf(a.entityType, a.entityId)}><b>{a.reference}</b></Link>}
          <div className="muted small">{ITEM_TYPES[a.entityType]?.label ?? a.entityType}</div></> },
        { h: 'Action', v: a => <>{a.action}{a.origin && a.origin !== 'Saisie' && <div><span className="badge t-progress">{a.origin}</span></div>}</> },
        { h: 'Détail', className: 'small', cell: 'wide', v: a => (a.field || a.oldValue != null || a.newValue || a.reason) && <>
          {a.field && <><b>{fieldLabel(a)}</b> : </>}{a.oldValue != null && <span className="muted">{show(a.oldValue)} → </span>}{a.newValue != null && a.newValue !== '' && show(a.newValue)}
          {a.reason && <div className="muted">Motif : {a.reason}</div>}</> },
      ]} />
      {data && <Pager page={page} size={data.pageSize} total={data.total} label="Pages du journal" onPage={setPage} />}
    </>
  )
}
