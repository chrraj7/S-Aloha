import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import { dateFr, dateTimeFr } from '../../../core/fields'
import RecordDetail from '../../../core/components/RecordDetail'
import useManagerOn from '../../../core/useManagerOn'
import useManagesPerimeter from '../../../core/useManagesPerimeter'
import { ciConfig, RELATION_TYPES } from '../config'
import { Sources, StagingBadge } from '../components/Discovery'
import { useFeatures } from '../../../core/features'
import Proposals from '../../../core/components/Proposals'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Reconstruction from '../components/Reconstruction'
import DataTable from '../../../core/components/DataTable'

/** Dépendances du CI : relations sortantes (ce CI → autre) et entrantes (autre → ce CI). */
function Relations({ ci, onChanged }) {
  const [type, setType] = useState(RELATION_TYPES[0])
  const [reference, setReference] = useState('')
  const [error, setError] = useState('')
  const add = () => api.configurationItems.addRelation(ci.id, { targetReference: reference, type })
    .then(() => { setReference(''); setError(''); onChanged() }).catch(e => setError(e.message))
  // #943 : une relation porte la carte, l'impact et l'ordre de reconstruction ; son retrait se confirme.
  const remove = r => confirmAction({ title: `Retirer la relation « ${r.type.toLowerCase()} » ${r.before ? 'depuis' : 'vers'} ${r.other.reference} ?`,
    body: 'La carte, l’impact et l’ordre de reconstruction n’en tiendront plus compte.', confirmLabel: 'Retirer', danger: true })
    .then(ok => ok && api.configurationItems.removeRelation(r.id).then(onChanged).catch(e => setError(e.message)))

  const rows = [
    ...ci.outgoing.map(r => ({ id: r.id, type: r.type, text: `${ci.title} ${r.type.toLowerCase()}`, other: r.target })),
    ...ci.incoming.map(r => ({ id: r.id, type: r.type, text: `${r.type.toLowerCase()} ${ci.title}`, other: r.source, before: true })),
  ]
  return (
    <div className="card">
      <h3 className="card-title">Relations ({rows.length})</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {rows.length > 0 && (
        <DataTable wrap={false} cards={false} headless className="ci-relations" rows={rows} columns={[
          { h: 'Relation', v: r => {
            // PER-08 : un CI d'un autre périmètre est cité sans lien (id 0, sans référence).
            const other = r.other.id === 0 ? <span className="secondary">{r.other.title}</span>
              : <Link to={'/configuration/' + r.other.id}><b>{r.other.reference}</b> {r.other.title}</Link>
            return r.before ? <>{other} {r.text}</> : <>{r.text} {other}</>
          } },
          { h: 'Retirer', style: { textAlign: 'right' }, v: r => r.other.id === 0 ? null : (
            <button className="btn ghost small danger" onClick={() => remove(r)} title="Retirer la relation"
              aria-label={`Retirer la relation avec ${r.other.reference}`}>×</button>) },
        ]} />
      )}
      <div className="ci-relation-add">
        <select className="ci-relation-type" aria-label="Type de relation" value={type} onChange={e => setType(e.target.value)}>
          {RELATION_TYPES.map(t => <option key={t}>{t}</option>)}
        </select>
        <input className="ci-relation-target" aria-label="Référence du CI cible" value={reference} onChange={e => setReference(e.target.value)}
          placeholder="CI cible, ex. CI-2026-0002" />
        <button className="btn ghost" onClick={add} disabled={!reference}>Ajouter</button>
      </div>
    </div>
  )
}

/** Une colonne de la vue d'impact : CI atteints, en retrait selon leur distance. */
function ImpactList({ title, hint, nodes }) {
  return (
    <div>
      <h4 className="subsection-title">{title} ({nodes.length})</h4>
      <p className="impact-hint">{hint}</p>
      {nodes.length === 0 && <p className="secondary small">Aucun.</p>}
      {nodes.map(n => (
        <div key={n.id} className="impact-node" style={{ paddingLeft: (n.depth - 1) * 18 }}>
          <Link to={'/configuration/' + n.id}><b>{n.reference}</b> {n.title}</Link>
          <span className="impact-meta"> — {n.ciType}, {n.status} · {n.relation.toLowerCase()} {n.via.reference}</span>
        </div>
      ))}
    </div>
  )
}

/** Vue d'impact transitive : ce qui tombe si ce CI tombe (aval), ce dont il dépend (amont). */
function Impact({ ci }) {
  const [impact, setImpact] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.configurationItems.impact(ci.id).then(setImpact).catch(e => setError(e.message)) }, [ci])
  return (
    <div className="card gap-above">
      <h3 className="card-title">Impact</h3>
      {/* CAR-06 : la même vue, dessinée en trois tiers. */}
      <p className="impact-map-link"><Link to={`/configuration/map?ci=${ci.id}`}>Voir sur la carte</Link></p>
      {error && <Notice tone="error">{error}</Notice>}
      {impact && (
        <>
          <div className="row2">
            <ImpactList title="En aval" hint="Touchés si ce CI tombe." nodes={impact.downstream} />
            <ImpactList title="En amont" hint="Ce dont ce CI dépend." nodes={impact.upstream} />
          </div>
          <ServicesTouched services={impact.services} />
        </>
      )}
    </div>
  )
}

/** CFG-21 : services du catalogue touchés (supportés par ce CI ou par un CI en aval). */
export function ServicesTouched({ services }) {
  return (
    <div className="services-touched">
      <h4 className="subsection-title">Services touchés ({services.length})</h4>
      <p className="impact-hint">
        Services supportés par ce CI ou par un CI en aval (liens CI ↔ service, onglet Liens).</p>
      {services.length === 0 && <p className="secondary small">Aucun.</p>}
      {services.map(s => (
        <div key={s.id} className="impact-node">
          <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link>
          <span className="impact-meta"> — {s.status}{s.ownerDisplayName && ` · ${s.ownerDisplayName}`}</span>
        </div>
      ))}
    </div>
  )
}

/**
 * CFG-16 : attributs propres au type du CI (CPU, mémoire, version, éditeur…). L'enregistrement
 * renvoie la fiche entière avec ses attributs ; l'API vérifie les clés, les nombres et les adresses.
 */
export function Attributes({ ci, onSaved }) {
  const [types, setTypes] = useState(null)
  const [f, setF] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.configurationItems.attributeTypes().then(setTypes).catch(() => setTypes({})) }, [])
  const defined = types?.[ci.ciType] ?? []
  if (!types || defined.length === 0) return null
  const save = () => api.configurationItems.update(ci.id, { ...ci, attributes: f })
    .then(() => { setF(null); setError(''); onSaved() }).catch(e => setError(e.message))
  return (
    <div className="card gap-above" aria-label="Attributs">
      <h3 className="card-title">Attributs ({ci.ciType})</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {f ? <>
        <div className="row3">{defined.map(a => (
          <div className="field" key={a.key}><label htmlFor={'attr-' + a.key}>{a.label}</label>
            <input id={'attr-' + a.key} value={f[a.key] ?? ''} inputMode={a.kind === 'nombre' ? 'decimal' : undefined}
              type={a.kind === 'url' ? 'url' : 'text'} onChange={e => setF({ ...f, [a.key]: e.target.value })} /></div>))}
        </div>
        <button className="btn" onClick={save}>Enregistrer</button>{' '}
        <button className="btn ghost" onClick={() => setF(null)}>Annuler</button>
      </> : <>
        <dl className="small inline-pairs">{defined.filter(a => ci.attributes?.[a.key]).map(a => (
          <div key={a.key}><dt className="muted">{a.label} : </dt><dd>{ci.attributes[a.key]}</dd></div>))}
        </dl>
        {!defined.some(a => ci.attributes?.[a.key]) && <p className="muted small">Aucun attribut renseigné.</p>}
        <button className="btn ghost small" onClick={() => setF({ ...(ci.attributes ?? {}) })}>Modifier les attributs</button>
      </>}
    </div>
  )
}

/** CFG-15 : le propriétaire (ou un gestionnaire) atteste que la fiche est exacte. */
export function Verification({ ci, onSaved }) {
  const [msg, setMsg] = useState(null)
  const user = getUser()
  // PER-06 : gestionnaire du périmètre du CI, comme `IsManager` de l'API.
  const isManager = useManagerOn(ci.perimeterId)
  const can = isManager || ci.ownerType === 'Group'
    || (ci.ownerId ?? '').toLowerCase() === (user?.username ?? '').toLowerCase()
  const verify = () => api.configurationItems.verify(ci.id)
    .then(() => { setMsg({ ok: true, text: 'Fiche attestée exacte.' }); onSaved() }).catch(e => setMsg({ ok: false, text: e.message }))
  return (
    <div className="card gap-above">
      <h3 className="card-title tight">Vérification</h3>
      <Notice msg={msg} />
      <p className="small para-gap">
        {ci.lastVerifiedAt ? `Vérifiée le ${dateFr(ci.lastVerifiedAt)} par ${ci.lastVerifiedBy}.` : 'Jamais vérifiée.'}
        {' '}Un CI en service non vérifié depuis 12 mois est signalé à son propriétaire.</p>
      {can && <button className="btn ghost" onClick={verify}>Attester que la fiche est exacte</button>}
    </div>
  )
}

/**
 * CFG-40 : actifs de la découverte rapprochés de ce CI (gestionnaires) — d'où vient son
 * identification technique, et quand il a été vu pour la dernière fois.
 */
export function DiscoveryTrace({ ci }) {
  const [assets, setAssets] = useState([])
  // Le sas se filtre sur les périmètres gérés : gestionnaire d'au moins un, comme l'API.
  const isManager = useManagesPerimeter()
  useEffect(() => {
    if (isManager) api.discovery.staging.list({ ci: ci.id }).then(setAssets).catch(() => setAssets([]))
  }, [ci.id, isManager])
  if (assets.length === 0) return null
  return (
    <div className="card gap-above">
      <h3 className="card-title">Découverte</h3>
      <ul className="plain-list">
        {assets.map(a => (
          <li key={a.id}>
            <Link to={'/configuration/staging/' + a.id}><b>{a.hostname ?? a.ipAddress}</b></Link>{' '}
            <StagingBadge status={a.status} />
            <span className="muted"> — <Sources value={a.sources} />, vu le {dateTimeFr(a.lastSeenAt)}</span>
          </li>))}
      </ul>
    </div>
  )
}

export default function ConfigurationItemDetail() {
  // CMA-03 : l'encadré des propositions, la CMDB assistée activée seulement (OPT-04).
  const assisted = useFeatures().has('assisted-cmdb')
  return (
    // F15, constat 57 : les propositions de la CMDB assistée au-dessus du formulaire.
    <RecordDetail config={ciConfig} urgent={(r, reload) => assisted && <Proposals config={ciConfig} record={r} reload={reload} title="Propositions de la CMDB assistée" />} tab={[{
      label: 'Relations et impact',
      render: (r, reload) => <><Relations ci={r} onChanged={reload} /><Impact ci={r} /></>
    }, {
      // CAR-15, CAR-17 : fiche de reconstruction et tests de restauration.
      label: 'Reconstruction',
      render: r => <Reconstruction ci={r} />
    }]}
    // F15, constat 56 : la vérification et la découverte accompagnent la fiche, dans sa colonne de contexte.
    aside={(r, reload) => <><Verification ci={r} onSaved={reload} /><DiscoveryTrace ci={r} /></>}>
      {(r, reload) => <Attributes ci={r} onSaved={reload} />}
    </RecordDetail>
  )
}
