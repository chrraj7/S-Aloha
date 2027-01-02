// Fiche d'un exercice, onglet « Constats et clôture » (SCM-04, SCM-07, SCM-08) : les constats, la suite donnée à chacun
// — une amélioration proposée, un problème ou un changement relié, ou l'acceptation d'un constat Mineur — puis la clôture,
// avec le retour d'expérience.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateFr } from '../../../core/fields'
import { hrefOf } from '../../../core/itemTypes'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import { frozen } from '../config'
import useLeads from './useLeads'
import ExerciseDraft from '../components/ExerciseDraft'

/** La suite d'un constat, telle qu'elle se lit. */
function FollowUp({ finding: f }) {
  if (!f.followUp) return <span className="badge t-wait">Sans suite</span>
  if (f.followUp === 'Accepté') return <><span className="badge t-closed">Accepté</span> <span className="small">{f.acceptanceReason}</span></>
  return <><span className="badge t-progress">{f.followUp}</span> <Link to={hrefOf(f.linkedType, f.linkedId)}>{f.linkedReference}</Link></>
}

/** Donner sa suite à un constat : proposer une amélioration, relier un enregistrement existant, accepter un Mineur. */
function Decide({ exercise, finding: f, busy, act }) {
  const [mode, setMode] = useState(null)
  const [text, setText] = useState('')
  const update = dto => act(() => api.exercises.updateFinding(exercise.id, f.id, dto)).then(() => { setMode(null); setText('') })
  if (f.followUp) return <button type="button" className="btn ghost small danger" disabled={busy} onClick={() => update({ accepted: false })}>Retirer la suite</button>
  if (mode) return (
    <form className="inline-form" onSubmit={e => { e.preventDefault(); update(mode === 'link' ? { linkedReference: text } : { accepted: true, acceptanceReason: text }) }}>
      <input required value={text} onChange={e => setText(e.target.value)} aria-label={mode === 'link' ? 'Référence à relier' : 'Motif de l’acceptation'}
        placeholder={mode === 'link' ? 'PRB-2027-0004, CHG-…, AMI-…' : 'Motif de l’acceptation'} />
      <button className="btn small" disabled={busy}>{mode === 'link' ? 'Relier' : 'Accepter'}</button>
      <button type="button" className="btn ghost small" onClick={() => setMode(null)}>Annuler</button>
    </form>)
  return (
    <div className="step-actions">
      <button type="button" className="btn small" disabled={busy} onClick={() => act(() => api.exercises.proposeImprovement(exercise.id, f.id), 'Amélioration proposée au registre d’amélioration continue.')}>Proposer une amélioration</button>
      <button type="button" className="btn ghost small" disabled={busy} onClick={() => setMode('link')}>Relier un problème ou un changement</button>
      {f.severity === 'Mineur' && <button type="button" className="btn ghost small" disabled={busy} onClick={() => setMode('accept')}>Accepter</button>}
      <button type="button" className="btn ghost small danger" disabled={busy} onClick={() => confirmAction({
        title: 'Retirer ce constat ?', body: f.text, confirmLabel: 'Retirer le constat', danger: true,
      }).then(ok => ok && act(() => api.exercises.removeFinding(exercise.id, f.id)))}>Retirer</button>
    </div>)
}

export default function ExerciseFindings({ exercise, config, onChanged }) {
  const leads = useLeads(exercise)
  const [findings, setFindings] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [draft, setDraft] = useState({ text: '', severity: 'Mineur' })
  const [feedback, setFeedback] = useState(exercise.feedback ?? '')
  // SCM-51 : le retour d'expérience gardé avant la clôture (un brouillon accepté) remplit le formulaire de clôture.
  useEffect(() => { setFeedback(exercise.feedback ?? '') }, [exercise.feedback])
  const load = () => api.exercises.findings(exercise.id).then(setFindings).catch(e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { load() }, [exercise.id])   // eslint-disable-line react-hooks/exhaustive-deps

  const act = (call, done) => {
    setBusy(true); setMsg(null)
    return call().then(() => { setMsg(done ? { ok: true, text: done } : null); return load() })
      .catch(e => setMsg({ ok: false, text: e.message })).finally(() => setBusy(false))
  }
  if (!findings) return msg ? <Notice msg={msg} /> : <Loading />
  const isFrozen = frozen(exercise)
  const open = findings.filter(f => !f.followUp).length
  const add = e => { e.preventDefault(); act(() => api.exercises.addFinding(exercise.id, draft)).then(() => setDraft({ text: '', severity: 'Mineur' })) }
  const close = e => {
    e.preventDefault()
    // La clôture fige l'exercice : elle se confirme.
    confirmAction({
      title: 'Clore l’exercice ?', confirmLabel: 'Clore l’exercice',
      body: 'Un exercice clos ne se modifie plus : ni ses informations, ni ses constats, ni son retour d’expérience.',
    }).then(ok => {
      if (!ok) return
      setBusy(true); setMsg(null)
      api.exercises.close(exercise.id, feedback).then(onChanged).catch(x => setMsg({ ok: false, text: x.message })).finally(() => setBusy(false))
    })
  }

  return (
    <section aria-label="Constats et clôture">
      <Notice msg={msg} />
      {findings.length === 0 && <p className="muted">Aucun constat.</p>}
      <ul className="finding-list">
        {findings.map(f => (
          <li key={f.id} className="card">
            <p><span className={'badge ' + (f.severity === 'Majeur' ? 't-bad' : 't-wait')}>{f.severity}</span> {f.text}</p>
            <p className="muted small">Par {f.createdByDisplayName || f.createdBy}, le {dateFr(f.createdAt)}</p>
            <p><FollowUp finding={f} /></p>
            {leads && !isFrozen && <Decide exercise={exercise} finding={f} busy={busy} act={act} />}
          </li>))}
      </ul>
      {!isFrozen && (
        <form className="inline-form gap-above" onSubmit={add} aria-label="Ajouter un constat">
          <input required maxLength={500} aria-label="Constat" value={draft.text} onChange={e => setDraft({ ...draft, text: e.target.value })}
            placeholder="Ce que l’exercice a montré : un écart, un manque, une surprise…" />
          <select aria-label="Gravité" value={draft.severity} onChange={e => setDraft({ ...draft, severity: e.target.value })}>
            <option>Mineur</option><option>Majeur</option>
          </select>
          <button className="btn ghost small" disabled={busy}>Ajouter le constat</button>
        </form>)}
      {exercise.status === 'Clos' && (
        <div className="card gap-above"><h3 className="card-title">Retour d’expérience</h3><p className="pre-line">{exercise.feedback}</p></div>)}
      {config && <ExerciseDraft task="exercise-feedback" exercise={exercise} config={config} onChanged={onChanged} />}
      {exercise.status === 'Réalisé' && leads && (
        <form className="card gap-above" onSubmit={close} aria-label="Clôture">
          <h3 className="card-title">Clore l’exercice</h3>
          <p className="muted small card-help">
            Ce qui a marché, ce qui a manqué, ce qui change. Chaque constat doit avoir sa suite ; clos, l’exercice est figé.
            {open > 0 && <> {open > 1 ? `${open} constats n’ont` : 'Un constat n’a'} pas encore de suite.</>}
          </p>
          <div className="field"><label htmlFor="exe-retex">Retour d’expérience *</label>
            <textarea id="exe-retex" rows={4} required value={feedback} onChange={e => setFeedback(e.target.value)} /></div>
          <button className="btn" disabled={busy || open > 0}>Clore l’exercice</button>
        </form>)}
    </section>
  )
}
