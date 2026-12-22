// Brouillons assistés d'un exercice (SCM-50, SCM-51) : scénario d'un exercice Planifié, point de situation d'une opération
// En cours, retour d'expérience d'un exercice Réalisé. À la demande seulement, pour qui mène l'exercice ; le brouillon,
// vu de son seul demandeur, se relit, se retouche, puis s'accepte par les routes de la pratique, ou s'écarte.
import React, { useCallback, useEffect, useState } from 'react'
import { api } from '../../../api'
import Markdown from '../../../core/components/Markdown'
import Notice from '../../../core/components/Notice'
import { useFeatures } from '../../../core/features'
import { exercisePayload } from '../config'
import useLeads from '../pages/useLeads'

const DRAFTING = 'assisted-drafting'
const ACTIVE = ['Demandée', 'En cours']

/** Chaque tâche : son champ, l'état de l'exercice qu'elle demande, et ses libellés. */
export const EXERCISE_TASKS = {
  'exercise-scenario': {
    field: 'scenario', title: 'Scénario assisté', ask: 'Préparer le scénario', accept: 'Remplir le scénario et les objectifs',
    eligible: e => e.status === 'Planifié' && e.format !== 'Activation réelle',
    sources: 'Préparé depuis les services visés, leur niveau de préparation, leurs composants critiques et les constats des exercices précédents.',
  },
  'situation-report': {
    field: 'situationReport', title: 'Point de situation assisté', ask: 'Préparer un point de situation', accept: 'Inscrire au journal', max: 2000,
    eligible: e => e.status === 'En cours' && !!e.startedAt,
    sources: 'Préparé depuis l’avancement, les étapes en retard ou en échec, la reprise projetée de chaque service et les dernières entrées du journal.',
  },
  'exercise-feedback': {
    field: 'feedback', title: 'Retour d’expérience assisté', ask: 'Préparer le retour d’expérience', accept: 'Garder ce retour d’expérience', max: 8000,
    eligible: e => e.status === 'Réalisé',
    sources: 'Préparé depuis les mesures, les écarts, le journal et les constats de l’exercice.',
  },
}

const Assisted = () => <span className="c-pill" title="Fonctionnalité assistée">Assisté</span>

/** Un brouillon de scénario (valeur de la proposition, JSON) sous la forme du formulaire de relecture. */
const scenarioForm = after => {
  try {
    const s = JSON.parse(after)
    return { scenario: s.scenario ?? '', objectives: s.objectives ?? '' }
  } catch { return { scenario: '', objectives: '' } }
}

/** SCM-51 : la relecture. Le brouillon se retouche, puis s'accepte, se refait ou s'écarte, par son seul demandeur. */
function Review({ task, draft, exercise, config, onDone, onRedo }) {
  const spec = EXERCISE_TASKS[task]
  const [form, setForm] = useState(() => (task === 'exercise-scenario' ? scenarioForm(draft.after) : { text: draft.after }))
  const [preview, setPreview] = useState(false)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const set = patch => setForm(f => ({ ...f, ...patch }))
  const run = action => { setBusy(true); setError(''); return action().catch(e => setError(e.message)).finally(() => setBusy(false)) }

  const accept = () => run(async () => {
    if (task === 'exercise-scenario')
      await config.api.applyProposal(exercise.id, draft.id, { ...exercisePayload(config, exercise), scenario: form.scenario, objectives: form.objectives })
    else if (task === 'situation-report')
      await api.exercises.addLog(exercise.id, { kind: 'Point de situation', text: form.text }, draft.id)
    else await api.exercises.saveFeedback(exercise.id, form.text, draft.id)
    onDone()
  })
  const reject = () => run(() => config.api.rejectProposal(exercise.id, draft.id).then(onDone))
  const redo = () => run(() => config.api.rejectProposal(exercise.id, draft.id).then(onRedo))
  const replaces = task === 'exercise-scenario' && ((exercise.scenario ?? '').trim() !== '' || (exercise.objectives ?? '').trim() !== '')

  return (
    <div className="draft-review">
      {draft.changed && <Notice tone="warn">L’exercice a changé depuis ce brouillon : il n’a pas été recalculé. Le refaire, ou l’accepter tel quel.</Notice>}
      {replaces && <Notice tone="warn">Le scénario et les objectifs déjà saisis seront remplacés par ce brouillon.</Notice>}
      {error && <Notice tone="error">{error}</Notice>}
      <p className="small muted">{spec.sources} Les dates, les heures, les durées et les nombres du brouillon figurent dans ces sources ; le reste est à relire.</p>
      {task === 'exercise-scenario' ? <>
        <div className="field"><label htmlFor={`draft-scenario-${draft.id}`}>Scénario</label>
          <textarea id={`draft-scenario-${draft.id}`} rows={12} maxLength={8000} value={form.scenario} onChange={e => set({ scenario: e.target.value })} /></div>
        <div className="field"><label htmlFor={`draft-objectives-${draft.id}`}>Objectifs</label>
          <textarea id={`draft-objectives-${draft.id}`} rows={5} maxLength={2000} value={form.objectives} onChange={e => set({ objectives: e.target.value })} /></div>
      </> : <>
        {task === 'exercise-feedback' && (
          <div className="toolbar" role="group" aria-label="Affichage du brouillon">
            <button type="button" className={preview ? 'btn ghost small' : 'btn small'} aria-pressed={!preview} onClick={() => setPreview(false)}>Modifier</button>
            <button type="button" className={preview ? 'btn small' : 'btn ghost small'} aria-pressed={preview} onClick={() => setPreview(true)}>Aperçu</button>
          </div>)}
        {preview
          ? <Markdown source={form.text} empty={<p className="muted">—</p>} />
          : <div className="field"><label htmlFor={`draft-text-${draft.id}`}>{task === 'situation-report' ? 'Point de situation' : 'Retour d’expérience'}</label>
            <textarea id={`draft-text-${draft.id}`} rows={task === 'situation-report' ? 6 : 14} maxLength={spec.max} value={form.text}
              onChange={e => set({ text: e.target.value })} /></div>}
      </>}
      <div className="toolbar">
        <button type="button" className="btn" disabled={busy} onClick={accept}>{spec.accept}</button>
        <button type="button" className="btn ghost" disabled={busy} onClick={redo}>Refaire</button>
        <button type="button" className="btn ghost" disabled={busy} onClick={reject}>Écarter</button>
      </div>
      {task === 'situation-report' && <p className="small muted">L’entrée s’inscrit au journal sous votre nom, de nature « Point de situation » ; elle ne se modifie plus ensuite.</p>}
      {task === 'exercise-feedback' && <p className="small muted">Le retour d’expérience est gardé sur l’exercice ; la clôture le reprend, et vous pouvez encore le retoucher d’ici là.</p>}
    </div>
  )
}

/**
 * La rédaction assistée sur un exercice, pour l'une de ses trois tâches. Rien ne s'affiche à qui ne mène pas l'exercice,
 * ni quand l'exercice n'est pas dans l'état voulu, ni quand l'Admin ne propose pas la tâche (un brouillon déjà là reste
 * à décider). La demande se relit toutes les 3 secondes ; on peut quitter la page, le brouillon attend sur la fiche.
 */
export default function ExerciseDraft({ task, exercise, config, onChanged }) {
  const spec = EXERCISE_TASKS[task]
  const leads = useLeads(exercise)
  // OPT-04 : coupée, la rédaction assistée n'a pas de routes (404) ; seules les propositions déjà là se lisent encore.
  const drafting = useFeatures().has(DRAFTING)
  const [state, setState] = useState({ draft: undefined, request: null, offered: false, usual: null })
  const [error, setError] = useState('')
  const [open, setOpen] = useState(false)

  const load = useCallback(() => Promise.all([
    Promise.resolve().then(() => config.api.proposals(exercise.id)).catch(() => []),
    drafting ? Promise.resolve().then(() => api.assistedDrafting.list('exercise', exercise.id)).catch(() => []) : [],
    drafting ? Promise.resolve().then(() => api.assistedDrafting.settings()).catch(() => null) : null,
  ]).then(([proposals, requests, settings]) => setState({
    draft: (proposals ?? []).find(p => p.feature === DRAFTING && p.field === spec.field) ?? null,
    request: (requests ?? []).find(r => r.task === task) ?? null,
    offered: (settings?.tasks ?? []).includes(task),
    usual: settings?.usualSeconds?.[task] ?? null,
  })), [config, exercise.id, spec.field, task, drafting])

  useEffect(() => { if (leads) load() }, [leads, load, exercise.updatedAt])
  const waiting = ACTIVE.includes(state.request?.status) && !state.draft
  useEffect(() => {
    if (!waiting) return undefined
    const timer = setTimeout(load, 3000)
    return () => clearTimeout(timer)
  }, [waiting, state, load])

  const request = () => {
    setError('')
    return api.assistedDrafting.request(task, 'exercise', exercise.id)
      .then(r => setState(s => ({ ...s, request: r }))).catch(e => setError(e.message))
  }
  const done = () => { setOpen(false); onChanged?.(); load() }

  if (!leads || state.draft === undefined) return null
  const { draft, request: last, offered, usual } = state
  const eligible = spec.eligible(exercise)
  if (!draft && !(eligible && (offered || ACTIVE.includes(last?.status)))) return null
  return (
    <section className="card gap-above" aria-label={spec.title}>
      <h3 className="card-title tight">{spec.title} <Assisted /></h3>
      {error && <Notice tone="error">{error}</Notice>}
      {draft
        ? (open
          ? <Review task={task} draft={draft} exercise={exercise} config={config} onDone={done} onRedo={() => { done(); if (eligible) request() }} />
          : <p className="small">Un brouillon vous attend{draft.changed ? ' (l’exercice a changé depuis)' : ''}.{' '}
            <button type="button" className="btn small" onClick={() => setOpen(true)}>Relire le brouillon</button></p>)
        : waiting
          ? <p className="small" role="status">En préparation…{usual ? ` D’habitude, environ ${usual < 60 ? `${usual} s` : `${Math.round(usual / 60)} min`}.` : ''}
            {' '}Vous pouvez quitter la page : le brouillon vous attendra ici.</p>
          : <>
            {last?.status === 'En échec' && <Notice tone="error">La préparation a échoué : {last.reason}</Notice>}
            <button type="button" className="btn ghost" onClick={request}>{last?.status === 'En échec' ? 'Réessayer' : spec.ask}</button>
          </>}
    </section>
  )
}
