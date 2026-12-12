import React, { useEffect, useId, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import { api } from '../../../api'
import FiveWhys from '../components/FiveWhys'
import Ishikawa from '../components/Ishikawa'
import FtaTree from '../components/FtaTree'
import RaciEditor from '../../../core/components/RaciEditor'
import SimilarCases from '../../../core/components/SimilarCases'
import DeleteDialog from '../../../core/components/DeleteDialog'
import RecordDetail from '../../../core/components/RecordDetail'
import { useServiceConfig } from '../../../core/useServices'
import { useCategoryConfig } from '../../../core/useCategories'
import useManagerOn from '../../../core/useManagerOn'
import Notice from '../../../core/components/Notice'
import { overdue } from './Actions'
import { problemConfig } from '../config'
import Loading from '../../../core/components/Loading'
import { DRAFTING, ProblemReview } from '../../../core/components/AssistedDraft'
import { useFeatures } from '../../../core/features'
import { AssigneeIcon, IconClock } from '../../../core/components/icons'
import { dateFr, calendarFr } from '../../../core/fields'
import EmptyState from '../../../core/components/EmptyState'

const METHODS = { FIVE_WHYS: '5 Pourquoi', ISHIKAWA: 'Ishikawa (6M)', FTA: 'Arbre des défaillances (FTA)' }

/**
 * PRB-30, KB-12 : une erreur connue se documente dans la base de connaissances.
 * L'article (type Erreur connue, brouillon) reprend le titre, les symptômes et le
 * contournement, et se relie au problème ; s'il existe déjà, la fiche y renvoie. Son brouillon
 * naît dans le périmètre du problème (PER-04), comme le changement de CHG-23.
 */
export function KnownErrorArticle({ p }) {
  const [article, setArticle] = useState(undefined)
  const [error, setError] = useState('')
  const nav = useNavigate()
  useEffect(() => {
    api.links.list('problem', p.id)
      .then(l => setArticle(l.find(x => x.type === 'article') ?? null)).catch(() => setArticle(null))
  }, [p.id])
  if (article === undefined || !(p.status === 'Erreur connue' || article)) return null

  const create = async () => {
    try {
      const a = await api.knowledge.create({
        title: p.title, articleType: 'Erreur connue', perimeterId: p.perimeterId,
        description: `Erreur connue documentée depuis le problème ${p.reference}.`,
        content: `## Symptômes\n\n${p.description || '—'}\n\n## Contournement\n\n${p.knownErrorWorkaround || '—'}\n\n## Problème\n\n${p.reference}`,
        keywords: [p.category, p.affectedService].filter(Boolean).join(', ')
      })
      await api.links.create({ fromType: 'problem', fromId: p.id, toReference: a.reference })
      nav('/knowledge/' + a.id)
    } catch (e) { setError(e.message) }
  }
  return (
    <div className="card" style={{ marginTop: 16 }}>
      <h3 className="card-title tight">Article d'erreur connue</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {article
        ? <p style={{ fontSize: 'var(--fs-sm)' }}>Documentée dans <Link to={'/knowledge/' + article.id}><b>{article.reference}</b></Link> — {article.title} ({article.status}).</p>
        : <>
          <p style={{ color: 'var(--text-secondary)', fontSize: 'var(--fs-sm)', marginBottom: 10 }}>
            Publier l'erreur connue dans la base de connaissances : le support applique le contournement sans attendre le correctif.</p>
          <button className="btn ghost" onClick={create}>Créer l'article d'erreur connue</button>
        </>}
    </div>
  )
}

/**
 * CHG-23 : le correctif d'un problème se met en œuvre par un changement. Créé depuis la fiche,
 * il reprend le titre et la description, et se relie au problème ; il naît dans le périmètre
 * du problème, sans quoi l'API refuse pour un utilisateur de plusieurs périmètres (PER-04).
 */
export function ProblemChange({ p }) {
  const [error, setError] = useState('')
  const nav = useNavigate()
  const create = async () => {
    try {
      const c = await api.changes.create({
        title: p.title, changeType: 'Normal', risk: 'Moyen', perimeterId: p.perimeterId,
        description: `${p.description ? p.description + '\n\n' : ''}Correctif du problème ${p.reference}.`
      })
      await api.links.create({ fromType: 'problem', fromId: p.id, toReference: c.reference })
      nav('/changes/' + c.id)
    } catch (e) { setError(e.message) }
  }
  return (
    <div className="card" style={{ marginTop: 16 }}>
      <h3 className="card-title tight">Correctif</h3>
      <p style={{ color: 'var(--text-secondary)', fontSize: 'var(--fs-sm)', marginBottom: 10 }}>
        Mettre en œuvre le correctif par un changement, relié à ce problème.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <button className="btn ghost" onClick={create}>Créer un changement</button>
    </div>
  )
}

/**
 * Fiche d'un problème (F15, constat 53) : la fiche commune, avec ses onglets propres (analyse de
 * cause racine, actions correctives), l'article d'erreur connue et le correctif sous les
 * informations, les cas similaires dans la colonne de contexte.
 */
export default function ProblemDetail() {
  const config = useCategoryConfig(useServiceConfig(problemConfig), 'problem')
  // F15, constat 20 : une action ouverte depuis « Actions correctives » (`#action-12`) ouvre l'onglet.
  const toAction = useLocation().hash.startsWith('#action-')
  // RED-01 : la revue d'un incident majeur, la rédaction assistée activée.
  const drafting = useFeatures().has(DRAFTING)
  if (!config) return <Loading page />
  return (
    <RecordDetail config={toAction ? { ...config, defaultTab: 'Actions correctives' } : config}
      tab={r => [
        { label: 'Analyse de cause racine', render: (p, reload) => <Rca p={p} onSaved={reload} /> },
        // Le compte par la pastille commune des onglets, plus dans le libellé.
        { label: 'Actions correctives', count: r.actions.length, render: (p, reload) => <ActionsTab p={p} onSaved={reload} /> },
      ]}
      aside={r => <SimilarCases type="problem" id={r.id} />}>
      {(r, reload) => <><KnownErrorArticle p={r} /><ProblemChange p={r} />
        {drafting && <ProblemReview problem={r} config={config} reload={reload} />}</>}
    </RecordDetail>
  )
}

function Rca({ p, onSaved }) {
  const isManager = useManagerOn(p.perimeterId)
  const [current, setCurrent] = useState(p.analyses[p.analyses.length - 1] || null)
  // Initialisation paresseuse : passée en valeur, l'expression était
  // réévaluée à CHAQUE rendu, et une analyse qu'on démarre (sans dataJson)
  // faisait planter l'onglet — aucune analyse ne pouvait être créée (B1).
  const [data, setData] = useState(() => (current ? JSON.parse(current.dataJson) : {}))
  const [msg, setMsg] = useState('')
  const [deleting, setDeleting] = useState(false)

  const start = (method) => { setCurrent({ method, id: null }); setData({}) }
  // SOC-14 : un gestionnaire supprime une analyse (doublon, méthode abandonnée).
  const remove = () => api.analyses.remove(p.id, current.id).then(() => { setDeleting(false); setCurrent(null); setMsg(''); onSaved() })
  const open = (a) => { setCurrent(a); setData(JSON.parse(a.dataJson)) }
  // PRB-07 : un gestionnaire retient la conclusion de l'analyse comme cause racine du problème.
  const validate = () => api.analyses.validate(p.id, current.id)
    .then(a => { setCurrent(a); setMsg('Conclusion retenue comme cause racine du problème.'); onSaved() }).catch(e => setMsg(e.message))

  const save = async () => {
    const dto = { method: current.method, dataJson: JSON.stringify(data), conclusion: data.rootCause || null }
    try {
      const saved = current.id
        ? await api.analyses.update(p.id, current.id, dto)
        : await api.analyses.create(p.id, dto)
      setCurrent(saved); setMsg('Analyse enregistrée.'); onSaved()
    } catch (e) { setMsg(e.message) }
  }

  return (
    <div className="card">
      <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', marginBottom: 16 }}>
        {p.analyses.map(a => (
          <button key={a.id} className={'btn small ' + (current?.id === a.id ? '' : 'ghost')} onClick={() => open(a)}>
            {METHODS[a.method]} — {dateFr(a.createdAt)}
          </button>
        ))}
        <span style={{ marginLeft: 'auto', display: 'flex', gap: 8 }}>
          {Object.entries(METHODS).map(([k, l]) =>
            <button key={k} className="btn ghost small" onClick={() => start(k)}>+ {l}</button>)}
        </span>
      </div>

      {!current && <p style={{ color: 'var(--text-secondary)' }}>
        Choisissez une méthodologie de recherche de cause racine pour démarrer une analyse.</p>}

      {current && (
        <>
          <h3 className="card-title">{METHODS[current.method]}</h3>
          <Notice tone="ok">{msg}</Notice>
          {current.method === 'FIVE_WHYS' && <FiveWhys data={data} onChange={setData} />}
          {current.method === 'ISHIKAWA' && <Ishikawa data={data} onChange={setData} />}
          {current.method === 'FTA' && <FtaTree data={data} onChange={setData} />}
          <div className="actions" style={{ marginTop: 16 }}>
            <button className="btn" onClick={save}>Enregistrer l'analyse</button>
            {isManager && current.id && current.conclusion && !['Résolu', 'Clos'].includes(p.status) && (
              current.validatedAt
                ? <span className="badge t-done" title={`Validée par ${current.validatedBy}`}>Cause racine retenue</span>
                : <button className="btn ghost" onClick={validate}>Valider comme cause racine</button>)}
            {isManager && current.id && <button className="btn ghost danger" style={{ marginLeft: 'auto' }} onClick={() => setDeleting(true)}>Supprimer l'analyse</button>}
          </div>
          {deleting && <DeleteDialog reference={`${METHODS[current.method]} du ${dateFr(current.createdAt)}`}
            note="La cause racine validée du problème n'est pas modifiée." onConfirm={remove} onClose={() => setDeleting(false)} />}
        </>
      )}
    </div>
  )
}

function ActionsTab({ p, onSaved }) {
  const isManager = useManagerOn(p.perimeterId)
  // L'action désignée par l'adresse (`#action-12`) est amenée à l'écran et reçoit le focus.
  const { hash } = useLocation()
  useEffect(() => {
    const el = hash.startsWith('#action-') && document.getElementById(hash.slice(1))
    if (el) { el.scrollIntoView?.({ block: 'center' }); el.focus() }
  }, [hash])
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const nav = useNavigate()
  const [deleting, setDeleting] = useState(null)
  const [showForm, setShowForm] = useState(false)
  const [f, setF] = useState({ title: '', description: '', dueDate: '', raci: [] })
  const [msg, setMsg] = useState('')

  const submit = () => api.actions.create(p.id, {
    ...f, dueDate: f.dueDate ? new Date(f.dueDate).toISOString() : null
  }).then(() => { setShowForm(false); setF({ title: '', description: '', dueDate: '', raci: [] }); onSaved() })
    .catch(e => setMsg(e.message))

  const setStatus = (a, status) =>
    api.actions.update(a.id, { title: a.title, description: a.description, status, dueDate: a.dueDate, raci: a.raci })
      .then(onSaved).catch(e => setMsg(e.message))
  // PRB-25 : le R demande à l'A d'approuver l'action ; seul l'A (ou un gestionnaire) la termine.
  const askApproval = a => api.actions.requestApproval(a.id).then(onSaved).catch(e => setMsg(e.message))
  // PRB-27 : le changement reprend le titre et la description de l'action, puis lui est rattaché (et relié au problème) ;
  // il naît dans le périmètre du problème, sans quoi l'API refuse pour un utilisateur de plusieurs périmètres (PER-04).
  const createChange = async a => {
    try {
      const c = await api.changes.create({
        title: a.title, changeType: 'Normal', risk: 'Moyen', perimeterId: p.perimeterId,
        description: `${a.description ? a.description + '\n\n' : ''}Correctif de l'action « ${a.title} » du problème ${p.reference}.`
      })
      await api.actions.setChange(a.id, c.reference)
      nav('/changes/' + c.id)
    } catch (e) { setMsg(e.message) }
  }

  return (
    <>
      {msg && <Notice tone="error">{msg}</Notice>}
      {(showForm || p.actions.length > 0) && <button className="btn" style={{ marginBottom: 16 }} onClick={() => setShowForm(v => !v)}>
        {showForm ? 'Fermer' : '+ Nouvelle action corrective'}
      </button>}

      {showForm && (
        <div className="card" style={{ marginBottom: 20 }}>
          <div className="field"><label htmlFor={fid + '-12'}>Titre</label>
            <input id={fid + '-12'} value={f.title} onChange={e => setF({ ...f, title: e.target.value })} /></div>
          <div className="field"><label htmlFor={fid + '-13'}>Description</label>
            <textarea id={fid + '-13'} rows={3} value={f.description} onChange={e => setF({ ...f, description: e.target.value })} /></div>
          <div className="field" style={{ maxWidth: 220 }}><label htmlFor={fid + '-14'}>Échéance</label>
            <input id={fid + '-14'} type="date" value={f.dueDate} onChange={e => setF({ ...f, dueDate: e.target.value })} /></div>
          <span className="field-label">Matrice RACI</span>
          <RaciEditor value={f.raci} onChange={raci => setF({ ...f, raci })} />
          <button className="btn" style={{ marginTop: 14 }} onClick={submit} disabled={!f.title}>Créer l'action</button>
        </div>
      )}

      {p.actions.map(a => (
        <div className="card" key={a.id} id={'action-' + a.id} tabIndex={-1} style={{ marginBottom: 12 }}>
          <div style={{ display: 'flex', alignItems: 'center', gap: 10 }}>
            <b style={{ flex: 1 }}>{a.title}</b>
            <select style={{ maxWidth: 150 }} value={a.status} onChange={e => setStatus(a, e.target.value)} aria-label={`Statut de l'action ${a.title}`}>
              <option>À faire</option><option>En cours</option><option>Terminée</option><option>Annulée</option>
            </select>
          </div>
          <p style={{ fontSize: 'var(--fs-sm)', color: 'var(--text-secondary)', margin: '6px 0' }}>
            {a.description} {a.dueDate && <> — <span style={overdue(a) ? { color: 'var(--accent-red)', fontWeight: 700 } : undefined}>Échéance : {calendarFr(a.dueDate)}</span>
              {overdue(a) && <span className="badge t-bad" style={{ marginLeft: 6 }}>en retard</span>}</>}
          </p>
          {a.approvalRequestedAt && a.status === 'En cours' &&
            <p style={{ fontSize: 'var(--fs-sm)', margin: '0 0 6px' }}><IconClock size={14} className="inline-icon" /> Approbation demandée le {dateFr(a.approvalRequestedAt)} : l'approbateur (A) la déclare terminée.</p>}
          <div>
            {a.raci.map(r => (
              <span className="chip" key={r.id}>
                <span className={'badge ' + r.role}>{r.role}</span>
                <AssigneeIcon type={r.assigneeType} /> {r.assigneeDisplayName}
              </span>
            ))}
          </div>
          <div style={{ display: 'flex', gap: 8, marginTop: 8, alignItems: 'center', flexWrap: 'wrap' }}>
            {a.status === 'En cours' && !a.approvalRequestedAt &&
              <button className="btn ghost small" onClick={() => askApproval(a)}>Demander l'approbation</button>}
            {a.changeReference
              ? <span style={{ fontSize: 'var(--fs-sm)' }}>Correctif : <Link to={'/changes/' + a.changeId}><b>{a.changeReference}</b></Link></span>
              : !['Terminée', 'Annulée'].includes(a.status) &&
                <button className="btn ghost small" onClick={() => createChange(a)}>Créer un changement</button>}
            {isManager && <button className="btn ghost small danger" style={{ marginLeft: 'auto' }} onClick={() => setDeleting(a)}
              aria-label={`Supprimer l'action ${a.title}`}>Supprimer</button>}
          </div>
        </div>
      ))}
      {p.actions.length === 0 && !showForm &&
        <EmptyState plain title="Aucune action corrective pour l’instant"
          action={<button className="btn" onClick={() => setShowForm(true)}>+ Nouvelle action corrective</button>}>
          Une action corrective supprime la cause du problème ; une erreur connue doit en porter au moins une.</EmptyState>}
      {deleting && <DeleteDialog reference={`Action « ${deleting.title} »`}
        impacts={deleting.raci.length ? [{ label: 'affectations RACI', count: deleting.raci.length }] : []}
        note={deleting.changeReference ? `Le changement ${deleting.changeReference} n'est pas supprimé.` : undefined}
        onConfirm={() => api.actions.remove(deleting.id).then(() => { setDeleting(null); onSaved() })} onClose={() => setDeleting(null)} />}
    </>
  )
}
