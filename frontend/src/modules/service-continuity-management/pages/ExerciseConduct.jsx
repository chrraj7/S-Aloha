// Fiche d'un exercice, onglet « Conduite » (SCM-13 à SCM-18, SCM-25, SCM-26) : démarrer l'opération, faire avancer les
// étapes, prononcer la reprise des services, tenir le journal, terminer. Le tableau se relit toutes les 15 secondes tant
// que la page est à l'écran ; une opération menée sur le papier s'y reporte après coup.
import React, { useCallback, useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { api, getUser } from '../../../api'
import { dateTimeFr, dayOf, fromZonedInput, numberFr, timeFr, toZonedInput, zoneLabel } from '../../../core/fields'
import useLive from '../../../core/useLive'
import DataTable from '../../../core/components/DataTable'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import { Kpi } from '../../../core/pages/reporting/charts'
import { frozen } from '../config'
import useLeads from './useLeads'
import { hours } from './ExercisePlan'
import { RESULTS } from './ExerciseRealization'
import ExerciseDraft from '../components/ExerciseDraft'

export const PERIOD_MS = 15_000
const STATE_TONE = { tenable: 't-done', 'en risque': 't-wait', 'dépassé': 't-bad', 'à valider': 't-progress', repris: 't-done', 'non repris': 't-closed', 'sans RTO cible': 't-closed' }
const KINDS = ['Décision', 'Fait marquant', 'Difficulté', 'Point de situation']
const plural = (n, one, many) => `${n} ${n > 1 ? many : one}`

/**
 * Prononcer la reprise d'un service, ou y renoncer (SCM-14). L'API dit qui en a l'autorité. À quatre yeux (SCM-27, #829),
 * l'organisateur (`barred`) le lit au lieu d'ouvrir une saisie qu'on lui refuserait ; « Non repris » lui reste.
 */
function Recovery({ exercise, service, busy, act, barred = false }) {
  const [mode, setMode] = useState(null)
  const [f, setF] = useState({ dataLossHours: '', comment: '', reason: '' })
  // Le bouton qui ouvre le formulaire disparaît : le foyer passe au premier champ, puis revient au bouton d'origine
  // (le foyer retomberait sinon sur la page, et un lecteur d'écran n'annoncerait rien).
  const openers = { recover: useRef(null), renounce: useRef(null) }
  const first = useRef(null)
  const last = useRef(null)
  useEffect(() => {
    if (mode) first.current?.focus()
    else if (last.current) { openers[last.current].current?.focus(); last.current = null }
  }, [mode])
  const close = () => { last.current = mode; setMode(null) }
  if (!mode) return (
    <div className="step-actions">
      {barred
        ? <span className="muted small">À quatre yeux : la reprise se prononce par un autre que l’organisateur.</span>
        : <button type="button" className="btn small" disabled={busy} ref={openers.recover} onClick={() => setMode('recover')}>Prononcer la reprise</button>}
      <button type="button" className="btn ghost small" disabled={busy} ref={openers.renounce} onClick={() => setMode('renounce')}>Non repris</button>
    </div>)
  const send = e => {
    e.preventDefault()
    act(() => api.exercises.recover(exercise.id, service.id, mode === 'recover'
      ? { dataLossHours: Number(f.dataLossHours), comment: f.comment || null } : { notRecovered: true, reason: f.reason })).then(close)
  }
  return (
    <form className="inline-form" onSubmit={send}>
      {mode === 'recover' ? <>
        <input ref={first} type="number" required min="0" step="0.1" aria-label={`Perte de données constatée de ${service.title}, en heures`} placeholder="Perte de données (h)"
          value={f.dataLossHours} onChange={e => setF({ ...f, dataLossHours: e.target.value })} />
        <input aria-label={`Commentaire sur la reprise de ${service.title}`} placeholder="Ce qui reste, si la reprise est partielle" value={f.comment} onChange={e => setF({ ...f, comment: e.target.value })} />
      </> : <input ref={first} required aria-label={`Motif pour ne pas reprendre ${service.title}`} placeholder="Motif" value={f.reason} onChange={e => setF({ ...f, reason: e.target.value })} />}
      <button className="btn small" disabled={busy}>{mode === 'recover' ? 'Reprise prononcée' : 'Marquer non repris'}</button>
      <button type="button" className="btn ghost small" onClick={close}>Annuler</button>
    </form>)
}

/** Les étapes d'un état, avec le geste qui les fait avancer (SCM-13). */
function Steps({ title, hint, steps, gestures, exercise, can, busy, act, late = [] }) {
  if (steps.length === 0) return null
  return (
    <section className="card" aria-label={title}>
      <h3 className="card-title">{title} <span className="tab-badge">{steps.length}</span></h3>
      {hint && <p className="muted small">{hint}</p>}
      <DataTable compact label={title} rows={steps} columns={[
        { h: 'Vague', v: s => s.wave },
        { h: 'Étape', cell: 'title', v: s => <>
          {s.hidden ? <span className="muted">{s.title}</span> : s.title}
          {late.some(l => l.id === s.id) && <span className="badge t-bad trailing">en retard</span>}
          {s.beforePrerequisites && <span className="badge t-wait trailing">avant ses prérequis</span>}
          {s.failedPrerequisites.length > 0 && <span className="badge t-bad trailing" title={s.failedPrerequisites.join(', ')}>prérequis en échec</span>}
          {s.attempts > 1 && <span className="muted small"> · tentative {s.attempts}</span>}
        </> },
        { h: 'Durée prévue', fold: true, v: s => hours(s.plannedHours) },
        { h: 'Depuis', fold: true, v: s => s.startedAt && timeFr(s.startedAt) },
        { h: 'Intervenant', v: s => s.assigneeDisplayName },
        { h: 'Gestes', hidden: true, cell: 'actions', v: s => can(s) && (
          <div className="step-actions">{gestures.map(([gesture, label, tone]) => (
            <button key={gesture} type="button" className={'btn small' + (tone ? ' ' + tone : '')} disabled={busy}
              aria-label={`${label} : ${s.title}`} onClick={() => act(() => api.exercises.stepGesture(exercise.id, s.id, gesture))}>{label}</button>))}
          </div>) },
      ]} />
    </section>)
}

/** SCM-18 : ce qui se saisit après coup par qui mène l'exercice — T0, et les instants d'une étape. */
function Afterwards({ exercise, steps, busy, act }) {
  const [t0, setT0] = useState({ startedAt: toZonedInput(exercise.startedAt), reason: '' })
  const [st, setSt] = useState({ stepId: '', startedAt: '', endedAt: '', outcome: 'Faite' })
  return (
    <details className="card">
      <summary className="card-title">Saisir après coup</summary>
      <p className="muted small card-help">
        Pour une opération menée sur le papier : les instants se reportent ici, entre le départ et maintenant, à l’{zoneLabel()}. Ils sont marqués « saisi après coup ».
      </p>
      <form className="inline-form" aria-label="Corriger le départ" onSubmit={e => {
        e.preventDefault(); act(() => api.exercises.correctStart(exercise.id, { startedAt: fromZonedInput(t0.startedAt), reason: t0.reason }), 'Départ corrigé.')
      }}>
        <label>Départ (T0) <input type="datetime-local" required value={t0.startedAt} onChange={e => setT0({ ...t0, startedAt: e.target.value })} /></label>
        <input required aria-label="Motif de la correction du départ" placeholder="Motif" value={t0.reason} onChange={e => setT0({ ...t0, reason: e.target.value })} />
        <button className="btn ghost small" disabled={busy}>Corriger le départ</button>
      </form>
      {steps.length > 0 && (
        <form className="inline-form gap-above" aria-label="Instants d’une étape" onSubmit={e => {
          e.preventDefault()
          act(() => api.exercises.stepTimes(exercise.id, Number(st.stepId), { startedAt: fromZonedInput(st.startedAt), endedAt: fromZonedInput(st.endedAt), outcome: st.outcome }), 'Instants enregistrés.')
        }}>
          <select required aria-label="Étape" value={st.stepId} onChange={e => setSt({ ...st, stepId: e.target.value })}>
            <option value="">— Étape —</option>{steps.map(s => <option key={s.id} value={s.id}>{s.wave}. {s.title}</option>)}
          </select>
          <label>Début <input type="datetime-local" required value={st.startedAt} onChange={e => setSt({ ...st, startedAt: e.target.value })} /></label>
          <label>Fin <input type="datetime-local" required value={st.endedAt} onChange={e => setSt({ ...st, endedAt: e.target.value })} /></label>
          <select aria-label="Issue" value={st.outcome} onChange={e => setSt({ ...st, outcome: e.target.value })}><option>Faite</option><option>En échec</option></select>
          <button className="btn ghost small" disabled={busy}>Enregistrer les instants</button>
        </form>)}
    </details>)
}

const keyOf = p => `${p.principalType}:${p.principalId}`

export default function ExerciseConduct({ exercise, config, onChanged }) {
  const leads = useLeads(exercise)
  const me = (getUser()?.username ?? '').toLowerCase()
  const load = useCallback(() => (exercise.startedAt ? api.exercises.conduct(exercise.id) : Promise.resolve(null)), [exercise.id, exercise.startedAt])
  const { data, readAt, error, busy: reading, read } = useLive(load, PERIOD_MS)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [entry, setEntry] = useState({ kind: 'Fait marquant', text: '' })
  const [added, setAdded] = useState('')
  const [result, setResult] = useState('')
  // SCM-04 : la présence se note à la fin de l'opération ; chacun est présent tant qu'on ne le décoche pas.
  const [absent, setAbsent] = useState({})

  /** Un geste, puis la relecture du tableau ; la fiche n'est rechargée que quand son statut change (`reload`). */
  const act = (call, done, reload = false) => {
    setBusy(true); setMsg(null)
    return call().then(() => { setMsg(done ? { ok: true, text: done } : null); return reload ? onChanged() : read() })
      .catch(e => setMsg({ ok: false, text: e.message })).finally(() => setBusy(false))
  }

  if (!exercise.startedAt) return (
    <section aria-label="Conduite">
      <Notice msg={msg} />
      <p className="muted card-help">
        Démarrer fixe l’instant de départ et fige le plan : chaque étape se lance et se termine ensuite ici, et la reprise des services s’y prononce.
        Un exercice mené sans Tafarina s’enregistre plutôt dans l’onglet Réalisation.
      </p>
      {leads && <button type="button" className="btn" disabled={busy} onClick={() => confirmAction({
        title: 'Démarrer l’opération ?', body: 'L’instant de départ est fixé à maintenant, et le plan d’exécution est figé.', confirmLabel: 'Démarrer',
      }).then(ok => ok && act(() => api.exercises.start(exercise.id), null, true))}>Démarrer l’opération</button>}
    </section>)
  if (!data) return error ? <Notice tone="error">{error}</Notice> : <Loading lines={5} />

  const t = data.table
  const running = exercise.status === 'En cours'
  const open = !frozen(exercise)
  const can = s => running && (leads || (s.assigneeId ?? '').toLowerCase() === me)
  const all = [...t.ready, ...t.running, ...t.failed]
  const addStep = e => {
    e.preventDefault()
    // Une référence de CI ajoute une dépendance découverte ; tout autre texte, une action libre.
    const reference = /^CI-\d{4}-\d+$/i.test(added.trim()) ? added.trim().toUpperCase() : null
    const call = !reference ? () => api.exercises.addStep(exercise.id, { title: added })
      : () => api.configurationItems.list({ q: reference }).then(list => {
        const ci = list.find(c => c.reference === reference)
        if (!ci) throw new Error(`Aucun CI de référence ${reference} dans vos périmètres.`)
        return api.exercises.addStep(exercise.id, { configurationItemId: ci.id })
      })
    act(call, 'Étape ajoutée.').then(() => setAdded(''))
  }

  return (
    <section aria-label="Conduite" className="report-body">
      {error && <Notice tone="warn">Le serveur ne répond plus ({error}). Le tableau date de {timeFr(readAt)} : il n’est plus à jour.</Notice>}
      <Notice msg={msg} />
      <p className="muted small">
        <span role="status">Départ (T0) : {dateTimeFr(exercise.startedAt)}{exercise.startEnteredAfterwards && ' (saisi après coup)'}. Lu à {timeFr(readAt)}.</span>{' '}
        {running ? 'Relu toutes les 15 secondes tant que la page est à l’écran.' : 'L’opération est terminée : le tableau est celui de sa fin.'}{' '}
        <button type="button" className="btn ghost small" onClick={read} disabled={reading}>{reading ? 'Lecture…' : 'Relire maintenant'}</button>
      </p>
      <div className="kpi-row">
        <Kpi value={t.total ? `${t.done} / ${t.total}` : null} label="Étapes faites" sub={t.waves.map(w => `vague\u00a0${w.wave}\u00a0:\u00a0${w.done}/${w.total}`).join(' · ') || 'Sans plan d’exécution'} />
        <Kpi value={t.running.length} label="En cours" alert={t.late.length ? plural(t.late.length, 'en retard', 'en retard') : null} sub={plural(t.ready.length, 'étape prête', 'étapes prêtes')} />
        <Kpi value={t.failed.length} label="En échec" alert={t.failed.length ? 'À reprendre' : null} sub="Une étape en échec se reprend" />
        <Kpi value={t.curve.length ? t.curve[t.curve.length - 1].share : 0} suffix=" %" label="Services repris" sub="Pondérés par leur criticité" />
      </div>
      {t.services.length > 0 && (
        <section className="card" aria-label="Services visés">
          <h3 className="card-title">Services visés</h3>
          <DataTable label="Services visés" rows={t.services} columns={[
            { h: 'Service', cell: 'title', v: s => <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link> },
            { h: 'RTO cible', fold: true, v: s => hours(s.rtoHours) },
            { h: 'Écoulé', fold: true, v: s => (s.recoveryHours != null ? `repris en ${numberFr(s.recoveryHours)} h` : hours(s.elapsedHours)) },
            // Une reprise projetée un autre jour que la lecture (départ ancien, activation réelle) porte sa date.
            { h: 'Reprise projetée', v: s => s.projectedAt && <>{(dayOf(s.projectedAt) === dayOf(t.now ?? readAt ?? new Date()) ? timeFr : dateTimeFr)(s.projectedAt)}{s.incomplete && <span className="muted small"> · incomplète : une étape sans durée</span>}</> },
            { h: 'État', cell: 'status', v: s => <><span className={'badge ' + (STATE_TONE[s.state] ?? 't-closed')}>{s.state}</span>{s.partial && <span className="badge t-wait trailing">partielle</span>}</> },
            open && data.exercise.measured && { h: 'Reprise', hidden: true, cell: 'actions', v: s => !['repris', 'non repris'].includes(s.state) && <Recovery exercise={exercise} service={s} busy={busy} act={act} barred={!!data.exercise.organizerBarredFromRecovery} /> },
          ]} />
        </section>)}
      <Steps title="Étapes en cours" steps={t.running} late={t.late} gestures={[['finish', 'Terminer'], ['fail', 'En échec', 'ghost']]} exercise={exercise} can={can} busy={busy} act={act} />
      <Steps title="Étapes prêtes" hint="Leurs prérequis sont faits : elles peuvent se lancer." steps={t.ready} gestures={[['start', 'Lancer']]} exercise={exercise} can={can} busy={busy} act={act} />
      <Steps title="Étapes en échec" hint="Une étape en échec bloque celles qui en dépendent." steps={t.failed} gestures={[['start', 'Reprendre']]} exercise={exercise} can={can} busy={busy} act={act} />
      {running && leads && data.exercise.measured && (
        <form className="inline-form" onSubmit={addStep} aria-label="Ajouter une étape">
          <input required aria-label="Étape à ajouter" value={added} onChange={e => setAdded(e.target.value)} placeholder="Action libre, ou référence d’un CI absent du plan (CI-2027-0012)" />
          <button className="btn ghost small" disabled={busy}>Ajouter l’étape</button>
        </form>)}
      <section className="card" aria-label="Journal">
        <h3 className="card-title">Journal de l’opération</h3>
        <ul className="finding-list">
          {data.log.map(l => (
            <li key={l.id}><span className="mono small">{timeFr(l.at)}</span> <span className="badge t-closed">{l.kind}</span> {l.text}
              <span className="muted small"> — {l.automatic ? 'Tafarina' : l.authorDisplayName || l.author}{l.enteredAfterwards && ', saisi après coup'}</span></li>))}
        </ul>
        {open && (
          <form className="inline-form gap-above" aria-label="Écrire au journal" onSubmit={e => { e.preventDefault(); act(() => api.exercises.addLog(exercise.id, entry)).then(() => setEntry({ ...entry, text: '' })) }}>
            <select aria-label="Nature de l’entrée" value={entry.kind} onChange={e => setEntry({ ...entry, kind: e.target.value })}>{KINDS.map(k => <option key={k}>{k}</option>)}</select>
            <input required maxLength={2000} aria-label="Entrée du journal" value={entry.text} onChange={e => setEntry({ ...entry, text: e.target.value })} placeholder="Une décision, un fait marquant, une difficulté…" />
            <button className="btn ghost small" disabled={busy}>Inscrire au journal</button>
          </form>)}
      </section>
      {config && <ExerciseDraft task="situation-report" exercise={exercise} config={config} onChanged={read} />}
      {open && leads && <Afterwards exercise={exercise} steps={all} busy={busy} act={act} />}
      {running && leads && (
        <form className="card" aria-label="Fin de l’opération" onSubmit={e => {
          e.preventDefault()
          const presences = (exercise.participants ?? []).map(p => ({ principalType: p.principalType, principalId: p.principalId, present: absent[keyOf(p)] !== true }))
          // La fin fixe la réalisation et ses mesures : elle se confirme, comme le départ.
          confirmAction({
            title: 'Terminer l’opération ?', confirmLabel: 'Terminer l’opération',
            body: 'La date et la durée de la réalisation sont fixées, et les étapes restées à faire sont dites non réalisées. L’opération ne se rouvre pas.',
          }).then(ok => ok && act(() => api.exercises.finish(exercise.id, result, presences), null, true))
        }}>
          <h3 className="card-title">Terminer l’opération</h3>
          <p className="muted small card-help">Quand aucune étape n’est en cours et que chaque service visé est repris ou non repris. Les étapes restées à faire seront dites non réalisées.</p>
          <div className="inline-form">
            <select required aria-label="Résultat, au regard des objectifs" value={result} onChange={e => setResult(e.target.value)}>
              <option value="">— Résultat —</option>{RESULTS.map(r => <option key={r}>{r}</option>)}
            </select>
            <button className="btn" disabled={busy}>Terminer l’opération</button>
          </div>
          {(exercise.participants ?? []).length > 0 && (
            <fieldset className="field full checklist">
              <legend>Participants présents</legend>
              {exercise.participants.map(p => (
                <label key={keyOf(p)} className="check">
                  <input type="checkbox" checked={absent[keyOf(p)] !== true} onChange={e => setAbsent({ ...absent, [keyOf(p)]: !e.target.checked })} /> {p.principalDisplayName}
                </label>))}
            </fieldset>)}
        </form>)}
    </section>
  )
}
