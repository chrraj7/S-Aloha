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

const METHODS = { FIVE_WHYS: '5 Whys', ISHIKAWA: 'Ishikawa (6M)', FTA: 'Fault tree analysis (FTA)' }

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
  if (article === undefined || !(p.status === 'Known error' || article)) return null

  const create = async () => {
    try {
      const a = await api.knowledge.create({
        title: p.title, articleType: 'Known error', perimeterId: p.perimeterId,
        description: `Known error documented from problem ${p.reference}.`,
        content: `## Symptoms\n\n${p.description || '—'}\n\n## Workaround\n\n${p.knownErrorWorkaround || '—'}\n\n## Problem\n\n${p.reference}`,
        keywords: [p.category, p.affectedService].filter(Boolean).join(', ')
      })
      await api.links.create({ fromType: 'problem', fromId: p.id, toReference: a.reference })
      nav('/knowledge/' + a.id)
    } catch (e) { setError(e.message) }
  }
  return (
    <div className="card gap-above">
      <h3 className="card-title tight">Known error article</h3>
      {error && <Notice tone="error">{error}</Notice>}
      {article
        ? <p className="small">Documented in <Link to={'/knowledge/' + article.id}><b>{article.reference}</b></Link> — {article.title} ({article.status}).</p>
        : <>
          <p className="card-hint">
            Publish the known error in the knowledge base: support applies the workaround without waiting for the fix.</p>
          <button className="btn ghost" onClick={create}>Create the known error article</button>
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
        title: p.title, changeType: 'Normal', risk: 'Medium', perimeterId: p.perimeterId,
        description: `${p.description ? p.description + '\n\n' : ''}Fix for problem ${p.reference}.`
      })
      await api.links.create({ fromType: 'problem', fromId: p.id, toReference: c.reference })
      nav('/changes/' + c.id)
    } catch (e) { setError(e.message) }
  }
  return (
    <div className="card gap-above">
      <h3 className="card-title tight">Fix</h3>
      <p className="card-hint">
        Implement the fix through a change, linked to this problem.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <button className="btn ghost" onClick={create}>Create a change</button>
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
    <RecordDetail config={toAction ? { ...config, defaultTab: 'Corrective actions' } : config}
      tab={r => [
        { label: 'Root-cause analysis', render: (p, reload) => <Rca p={p} onSaved={reload} /> },
        // Le compte par la pastille commune des onglets, plus dans le libellé.
        { label: 'Corrective actions', count: r.actions.length, render: (p, reload) => <ActionsTab p={p} onSaved={reload} /> },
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
    .then(a => { setCurrent(a); setMsg('Conclusion kept as the problem\'s root cause.'); onSaved() }).catch(e => setMsg(e.message))

  const save = async () => {
    const dto = { method: current.method, dataJson: JSON.stringify(data), conclusion: data.rootCause || null }
    try {
      const saved = current.id
        ? await api.analyses.update(p.id, current.id, dto)
        : await api.analyses.create(p.id, dto)
      setCurrent(saved); setMsg('Analysis saved.'); onSaved()
    } catch (e) { setMsg(e.message) }
  }

  return (
    <div className="card">
      <div className="rca-methods">
        {p.analyses.map(a => (
          <button key={a.id} className={'btn small ' + (current?.id === a.id ? '' : 'ghost')} onClick={() => open(a)}>
            {METHODS[a.method]} — {dateFr(a.createdAt)}
          </button>
        ))}
        <span className="rca-starts">
          {Object.entries(METHODS).map(([k, l]) =>
            <button key={k} className="btn ghost small" onClick={() => start(k)}>+ {l}</button>)}
        </span>
      </div>

      {!current && <p className="secondary">
        Choose a root-cause analysis method to start an analysis.</p>}

      {current && (
        <>
          <h3 className="card-title">{METHODS[current.method]}</h3>
          <Notice tone="ok">{msg}</Notice>
          {current.method === 'FIVE_WHYS' && <FiveWhys data={data} onChange={setData} />}
          {current.method === 'ISHIKAWA' && <Ishikawa data={data} onChange={setData} />}
          {current.method === 'FTA' && <FtaTree data={data} onChange={setData} />}
          <div className="actions gap-above">
            <button className="btn" onClick={save}>Save the analysis</button>
            {isManager && current.id && current.conclusion && !['Resolved', 'Closed'].includes(p.status) && (
              current.validatedAt
                ? <span className="badge t-done" title={`Validated by ${current.validatedBy}`}>Root cause kept</span>
                : <button className="btn ghost" onClick={validate}>Validate as root cause</button>)}
            {isManager && current.id && <button className="btn ghost danger push-right" onClick={() => setDeleting(true)}>Delete the analysis</button>}
          </div>
          {deleting && <DeleteDialog reference={`${METHODS[current.method]} of ${dateFr(current.createdAt)}`}
            note="The problem's validated root cause is not changed." onConfirm={remove} onClose={() => setDeleting(false)} />}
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
        title: a.title, changeType: 'Normal', risk: 'Medium', perimeterId: p.perimeterId,
        description: `${a.description ? a.description + '\n\n' : ''}Fix for the action “${a.title}” of problem ${p.reference}.`
      })
      await api.actions.setChange(a.id, c.reference)
      nav('/changes/' + c.id)
    } catch (e) { setMsg(e.message) }
  }

  return (
    <>
      {msg && <Notice tone="error">{msg}</Notice>}
      {(showForm || p.actions.length > 0) && <button className="btn gap-below" onClick={() => setShowForm(v => !v)}>
        {showForm ? 'Close' : '+ New corrective action'}
      </button>}

      {showForm && (
        <div className="card action-form">
          <div className="field"><label htmlFor={fid + '-12'}>Title</label>
            <input id={fid + '-12'} value={f.title} onChange={e => setF({ ...f, title: e.target.value })} /></div>
          <div className="field"><label htmlFor={fid + '-13'}>Description</label>
            <textarea id={fid + '-13'} rows={3} value={f.description} onChange={e => setF({ ...f, description: e.target.value })} /></div>
          <div className="field field-date"><label htmlFor={fid + '-14'}>Due date</label>
            <input id={fid + '-14'} type="date" value={f.dueDate} onChange={e => setF({ ...f, dueDate: e.target.value })} /></div>
          <span className="field-label">RACI matrix</span>
          <RaciEditor value={f.raci} onChange={raci => setF({ ...f, raci })} />
          <button className="btn action-form-submit" onClick={submit} disabled={!f.title}>Create the action</button>
        </div>
      )}

      {p.actions.map(a => (
        <div className="card action-card" key={a.id} id={'action-' + a.id} tabIndex={-1}>
          <div className="action-head">
            <b className="action-title">{a.title}</b>
            <select className="action-status" value={a.status} onChange={e => setStatus(a, e.target.value)} aria-label={`Status of the action ${a.title}`}>
              <option>To do</option><option>In progress</option><option>Done</option><option>Cancelled</option>
            </select>
          </div>
          <p className="action-desc">
            {a.description} {a.dueDate && <> — <span className={overdue(a) ? 'action-due is-late' : 'action-due'}>Due: {calendarFr(a.dueDate)}</span>
              {overdue(a) && <span className="badge t-bad">late</span>}</>}
          </p>
          {a.approvalRequestedAt && a.status === 'In progress' &&
            <p className="action-approval"><IconClock size={14} className="inline-icon" /> Approval requested on {dateFr(a.approvalRequestedAt)}: the approver (A) declares it done.</p>}
          <div>
            {a.raci.map(r => (
              <span className="chip" key={r.id}>
                <span className={'badge ' + r.role}>{r.role}</span>
                <AssigneeIcon type={r.assigneeType} /> {r.assigneeDisplayName}
              </span>
            ))}
          </div>
          <div className="action-foot">
            {a.status === 'In progress' && !a.approvalRequestedAt &&
              <button className="btn ghost small" onClick={() => askApproval(a)}>Ask for approval</button>}
            {a.changeReference
              ? <span className="small">Fix: <Link to={'/changes/' + a.changeId}><b>{a.changeReference}</b></Link></span>
              : !['Done', 'Cancelled'].includes(a.status) &&
                <button className="btn ghost small" onClick={() => createChange(a)}>Create a change</button>}
            {isManager && <button className="btn ghost small danger push-right" onClick={() => setDeleting(a)}
              aria-label={`Delete the action ${a.title}`}>Delete</button>}
          </div>
        </div>
      ))}
      {p.actions.length === 0 && !showForm &&
        <EmptyState plain title="No corrective action yet"
          action={<button className="btn" onClick={() => setShowForm(true)}>+ New corrective action</button>}>
          A corrective action removes the cause of the problem; a known error must carry at least one.</EmptyState>}
      {deleting && <DeleteDialog reference={`Action “${deleting.title}”`}
        impacts={deleting.raci.length ? [{ label: 'affectations RACI', count: deleting.raci.length }] : []}
        note={deleting.changeReference ? `The change ${deleting.changeReference} is not deleted.` : undefined}
        onConfirm={() => api.actions.remove(deleting.id).then(() => { setDeleting(null); onSaved() })} onClose={() => setDeleting(null)} />}
    </>
  )
}
