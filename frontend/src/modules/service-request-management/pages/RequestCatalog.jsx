import React, { useEffect, useId, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import useManagesPerimeter from '../../../core/useManagesPerimeter'
import useServices from '../../../core/useServices'
import ServiceSelect from '../../../core/components/ServiceSelect'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import StatusBadge from '../../../core/components/StatusBadge'
import DataTable from '../../../core/components/DataTable'
import EmptyState from '../../../core/components/EmptyState'

const EMPTY = { name: '', description: '', serviceId: '', requiresApproval: true, targetHours: '', fulfillmentGroup: '', active: true, tasks: [] }

/** REQ-24 : tâches prédéfinies du modèle, recopiées sur la demande à l'approbation. */
export function TaskTemplates({ tasks, onChange }) {
  const set = (i, patch) => onChange(tasks.map((t, j) => (j === i ? { ...t, ...patch } : t)))
  return (
    <div className="field full"><span className="field-label">Tâches d’exécution prédéfinies</span>
      {tasks.map((t, i) => (
        <div className="toolbar" key={i} style={{ marginBottom: 6 }}>
          <input value={t.title} onChange={e => set(i, { title: e.target.value })} placeholder={`Tâche ${i + 1}, ex. : préparer le poste`}
            aria-label={`Titre de la tâche ${i + 1}`} style={{ flex: 2 }} />
          <input value={t.ownerId ?? ''} onChange={e => set(i, { ownerId: e.target.value, ownerType: 'User', ownerDisplayName: e.target.value })}
            placeholder="Responsable (compte AD), sinon celui de la demande" aria-label={`Responsable de la tâche ${i + 1}`} style={{ flex: 1 }} />
          <button type="button" className="btn ghost small" onClick={() => onChange(tasks.filter((_, j) => j !== i))}>Retirer</button>
        </div>))}
      <button type="button" className="btn ghost small" onClick={() => onChange([...tasks, { title: '', ownerId: '' }])}>+ Ajouter une tâche</button>
      <small className="field-hint">Créées sur la demande à son approbation ; la demande n’est satisfaite que ses tâches terminées ou annulées.</small>
    </div>
  )
}

/** Carte d'un modèle proposé : « Demander » ouvre la demande, le modèle déjà choisi (F15, constat 34). */
function CatalogCard({ item, service }) {
  return (
    <li className="card catalog-card">
      <h2 className="catalog-card-title">{item.name}</h2>
      {item.description && <p className="muted small">{item.description}</p>}
      <ul className="chips catalog-card-facts" aria-label="Conditions">
        {service && <li className="chip">{service}</li>}
        <li className="chip">{item.requiresApproval ? 'Approbation requise' : 'Pré-approuvé'}</li>
        {item.targetHours && <li className="chip">Délai cible : {item.targetHours} h</li>}
      </ul>
      <Link className="btn small catalog-card-action" to={`/requests?nouveau=1&catalogItemId=${item.id}`}
        aria-label={`Demander : ${item.name}`}>Demander</Link>
    </li>
  )
}

/**
 * REQ-20 : catalogue de demandes. Chaque modèle donne l'objet demandé, le service, l'approbation
 * requise (REQ-21), le délai cible en heures de service (REQ-22) et le groupe d'exécution
 * (REQ-23). Tenu par les gestionnaires ; un modèle se désactive plutôt que de se supprimer.
 * F15, constats 34 et 35 : la porte d'entrée du libre-service, en cartes « Demander » ; le
 * tableau de gestion (groupe d'exécution, modèles désactivés) est réservé aux gestionnaires.
 */
export default function RequestCatalog() {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const [items, setItems] = useState(null)
  const [f, setF] = useState(null)   // modèle en édition (id absent : nouveau)
  const [error, setError] = useState('')
  const services = useServices() ?? []
  const manager = useManagesPerimeter()
  const [manage, setManage] = useState(false)
  const [search, setSearch] = useState('')
  const load = () => api.requestCatalog.list(true).then(setItems).catch(e => setError(e.message))
  useEffect(() => { load() }, [])

  const set = k => e => setF({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value })
  const save = () => {
    const dto = { ...f, serviceId: f.serviceId ? Number(f.serviceId) : null, targetHours: f.targetHours ? Number(f.targetHours) : null }
    return (f.id ? api.requestCatalog.update(f.id, dto) : api.requestCatalog.create(dto))
      .then(() => { setF(null); setError(''); load() }).catch(e => setError(e.message))
  }
  const serviceName = id => services.find(s => s.id === id)?.title ?? '—'

  const words = search.trim().toLowerCase()
  const offered = (items ?? []).filter(i => i.active
    && (!words || `${i.name} ${i.description ?? ''} ${serviceName(i.serviceId)}`.toLowerCase().includes(words)))

  if (!manage) return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">Catalogue de demandes</h1>
          <p className="page-sub">Choisissez ce dont vous avez besoin : la demande part avec son service, son délai et, s’il le faut, son approbation.</p>
        </div>
        {manager && !(items && !items.some(i => i.active)) && <button className="btn ghost small" onClick={() => setManage(true)}>Gérer le catalogue</button>}
      </div>
      <Notice tone="error">{error}</Notice>
      <div className="registry-toolbar" role="search">
        <div className="field"><label htmlFor={fid + '-search'}>Rechercher dans le catalogue</label>
          <input id={fid + '-search'} type="search" value={search} onChange={e => setSearch(e.target.value)} placeholder="Accès, poste, logiciel…" /></div>
      </div>
      {!items ? <Loading /> : offered.length > 0 ? (
        <ul className="catalog-grid">{offered.map(i => <CatalogCard key={i.id} item={i} service={i.serviceId ? serviceName(i.serviceId) : null} />)}</ul>
      ) : (
        words ? (
          <EmptyState title="Aucun modèle ne correspond" action={<Link className="btn ghost" to="/requests?nouveau=1">Faire une demande libre</Link>}>
            Essayez d’autres mots, ou décrivez votre besoin dans une demande libre.</EmptyState>
        ) : (
          // Catalogue vide : le gestionnaire qui peut le remplir y est mené ; les autres font une demande libre.
          <EmptyState title="Aucun modèle proposé pour l’instant" action={<>
            {manager && <button className="btn" onClick={() => setManage(true)}>Gérer le catalogue</button>}
            <Link className={manager ? 'btn ghost' : 'btn'} to="/requests?nouveau=1">Faire une demande libre</Link></>}>
            Une demande libre part sans modèle : décrivez ce dont vous avez besoin.</EmptyState>
        )
      )}
    </>
  )

  return (
    <>
      <div className="page-head">
        <div>
          <h1 className="page-title">Gérer le catalogue de demandes</h1>
          <p className="page-sub">Modèles de demande proposés aux utilisateurs : objet, service, approbation, délai cible et groupe qui les traite.</p>
        </div>
        <button className="btn ghost small" onClick={() => { setManage(false); setF(null) }}>Voir le catalogue</button>
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      {manager && !f && <button className="btn" style={{ marginBottom: 16 }} onClick={() => setF(EMPTY)}>+ Nouveau modèle</button>}
      {f && (
        <div className="card" style={{ marginBottom: 16 }}>
          <div className="row2">
            <div className="field"><label htmlFor={fid + '-name'}>Objet demandé *</label>
              <input id={fid + '-name'} value={f.name} onChange={set('name')} placeholder="Accès VPN, poste portable…" /></div>
            <div className="field"><label htmlFor={fid + '-1'}>Service</label>
              <ServiceSelect id={fid + '-1'} services={services.filter(s => s.status !== 'Retiré')} value={f.serviceId ?? ''} onChange={set('serviceId')} /></div>
          </div>
          <div className="field"><label htmlFor={fid + '-desc'}>Description</label>
            <textarea id={fid + '-desc'} rows={2} value={f.description} onChange={set('description')} /></div>
          <div className="row3">
            <div className="field"><label htmlFor={fid + '-hours'}>Délai cible (heures de service)</label>
              <input id={fid + '-hours'} type="number" min="1" value={f.targetHours ?? ''} onChange={set('targetHours')} /></div>
            <div className="field"><label htmlFor={fid + '-group'}>Groupe d'exécution (AD)</label>
              <input id={fid + '-group'} value={f.fulfillmentGroup ?? ''} onChange={set('fulfillmentGroup')} placeholder="GRP-SUPPORT…" /></div>
            <div className="field">
              <label style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
                <input type="checkbox" style={{ width: 'auto' }} checked={f.requiresApproval} onChange={set('requiresApproval')} /> Approbation requise</label>
              <label style={{ display: 'flex', gap: 6, alignItems: 'center' }}>
                <input type="checkbox" style={{ width: 'auto' }} checked={f.active} onChange={set('active')} /> Proposé (actif)</label>
            </div>
          </div>
          <TaskTemplates tasks={f.tasks ?? []} onChange={tasks => setF({ ...f, tasks })} />
          <button className="btn" onClick={save} disabled={!f.name.trim() || (f.tasks ?? []).some(t => !t.title.trim())}>Enregistrer</button>{' '}
          <button className="btn ghost" onClick={() => setF(null)}>Annuler</button>
        </div>
      )}
      {!items ? <Loading /> : (
        <DataTable wrap={false} rows={items} rowStyle={i => (i.active ? {} : { color: 'var(--text-secondary)' })}
          empty="Aucun modèle : les demandes restent libres." columns={[
            { h: 'Objet demandé', v: i => <><b>{i.name}</b>{i.description && <div className="muted small">{i.description}</div>}</> },
            { h: 'Service', v: i => serviceName(i.serviceId) },
            { h: 'Approbation', v: i => i.requiresApproval ? 'Requise' : 'Pré-approuvé' },
            { h: 'Délai cible', v: i => i.targetHours ? `${i.targetHours} h` : null },
            { h: 'Groupe d\'exécution', v: i => i.fulfillmentGroup },
            { h: 'Statut', cell: 'status', v: i => <StatusBadge status={i.active ? 'Proposé' : 'Désactivé'} /> },
            manager && { h: 'Actions', hidden: true, cell: 'actions', v: i => <button className="btn ghost small" onClick={() => setF({ ...EMPTY, ...i, serviceId: i.serviceId ?? '', targetHours: i.targetHours ?? '', fulfillmentGroup: i.fulfillmentGroup ?? '', tasks: i.tasks ?? [] })}>Modifier</button> },
          ]} />)}
    </>
  )
}
