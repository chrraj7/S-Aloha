import React, { useEffect, useRef, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { hrefOf } from '../../../core/itemTypes'
import { dateTimeFr } from '../../../core/fields'
import { SCORE_LABELS } from '../config'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Loading from '../../../core/components/Loading'

const NA = 'na'
const valueOf = (r) => (r.notApplicable ? NA : r.score ?? '')
const isAnswered = (r) => r.notApplicable || (r.score !== null && r.score !== undefined)

/** NIS-25, CAR-19 : types des preuves calculées (état de la découverte, de la résilience), sans enregistrement visé. */
const DISCOVERY = 'discovery'
const RESILIENCE = 'resilience'
const COMPUTED = [DISCOVERY, RESILIENCE]

/**
 * NIS-08 : preuves d'une réponse — enregistrements désignés par leur référence
 * (changement, article, CI…) ; pièces jointes à venir avec SOC-25. NIS-25 : sur une exigence de
 * recensement, de cartographie ou de maintien en condition, l'état de la découverte du
 * périmètre, figé à sa date ; le joindre de nouveau le remplace.
 */
function Evidence({ assessmentId, req, readOnly }) {
  const [items, setItems] = useState(req.evidence ?? [])
  const [reference, setReference] = useState('')
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const add = () => api.assessments.addEvidence(assessmentId, req.id, reference.trim())
    .then(x => { setItems(l => [...l, x]); setReference(''); setError('') }).catch(e => setError(e.message))
  // Joindre un état calculé : il remplace l'état du même type déjà joint.
  const join = (type, call) => {
    setBusy(true)
    call(assessmentId, req.id)
      .then(x => { setItems(l => [...l.filter(y => y.targetType !== type), x]); setError('') })
      .catch(e => setError(e.message)).finally(() => setBusy(false))
  }
  const discovery = () => join(DISCOVERY, api.assessments.addDiscoveryEvidence)
  const resilience = () => join(RESILIENCE, api.assessments.addResilienceEvidence)
  // #943 : le retrait d'une preuve se confirme, la preuve nommée.
  const remove = x => confirmAction({ title: x.reference ? `Retirer la preuve ${x.reference} « ${x.title} » ?` : `Retirer la preuve « ${x.title} » ?`,
    confirmLabel: 'Retirer', danger: true })
    .then(ok => ok && api.assessments.removeEvidence(assessmentId, x.id)
      .then(() => setItems(l => l.filter(y => y.id !== x.id))).catch(e => setError(e.message)))
  if (readOnly && items.length === 0) return null
  const joined = items.some(x => x.targetType === DISCOVERY)
  const joinedResilience = items.some(x => x.targetType === RESILIENCE)
  return (
    <div className="evidence">
      {items.map(x => x.hidden
        // PER-08 : preuve d'un autre périmètre, comptée mais ni décrite, ni liée, ni retirable.
        ? <span className="chip muted evidence-hidden" key={x.id}>{x.title}</span>
        : COMPUTED.includes(x.targetType) ? (
        <details key={x.id} className="evidence-computed">
          <summary>
            <span className="chip">{x.title}
              {!readOnly && <button onClick={e => { e.preventDefault(); remove(x) }} title="Retirer"
                aria-label={`Retirer la preuve ${x.reference}`}>×</button>}
            </span>
          </summary>
          <p className="small evidence-content">{x.content}</p>
        </details>)
        : (
        <span className="chip" key={x.id} title={x.title}>
          <Link to={hrefOf(x.targetType, x.targetId)}>{x.reference}</Link>
          {!readOnly && <button onClick={() => remove(x)} title="Retirer" aria-label={`Retirer la preuve ${x.reference}`}>×</button>}
        </span>))}
      {!readOnly && (
        <div className="evidence-add">
          <input value={reference} onChange={e => setReference(e.target.value)} placeholder="Preuve : CHG-…, KB-…, CI-…"
            aria-label={`Preuve ${req.code}`} onKeyDown={e => e.key === 'Enter' && reference.trim() && add()} />
          <button className="btn ghost small" onClick={add} disabled={!reference.trim()}>Ajouter</button>
          {req.discoveryEvidence && (
            <button className="btn ghost small" onClick={discovery} disabled={busy}
              title={joined ? "Remplace l'état joint par celui du jour" : "Ajoute l'état de la découverte du périmètre, figé à la date du jour"}>
              Joindre l'état de la découverte
            </button>)}
          {req.resilienceEvidence && (
            <button className="btn ghost small" onClick={resilience} disabled={busy}
              title={joinedResilience ? "Remplace l'état joint par celui du jour" : "Ajoute l'état de la résilience du périmètre (cartographie, reconstruction, tests de restauration), figé à la date du jour"}>
              Joindre l'état de la résilience
            </button>)}
        </div>)}
      {error && <div className="error small evidence-error" role="alert">{error}</div>}
    </div>
  )
}

/** Une exigence : identifiant, mesures ISO, texte importé, réponse, justification et preuves. */
function RequirementRow({ assessmentId, req, readOnly, onSaved }) {
  const [value, setValue] = useState(valueOf(req))
  const [justification, setJustification] = useState(req.justification)
  const [state, setState] = useState({ error: '', saved: req.updatedBy ? `${req.updatedBy}, ${dateTimeFr(req.updatedAt)}` : '' })

  const save = (v = value, j = justification) => {
    if (v === '' && !j) return
    api.assessments.answer(assessmentId, req.id, {
      score: v === NA || v === '' ? null : Number(v), notApplicable: v === NA, justification: j
    }).then(res => { setState({ error: '', saved: `${res.updatedBy}, ${dateTimeFr(res.updatedAt)}` }); onSaved(res) })
      .catch(e => setState(s => ({ ...s, error: e.message })))
  }

  return (
    <tr id={'req-' + req.id}>
      <td className="req-code">
        <b>{req.code}</b>
        {req.isoControls && <div className="muted small" title="Mesures ISO 27002:2022 correspondantes, selon la table de correspondance de l'ANSSI">
          ISO {req.isoControls.split(' ').map(c => c.replace('27002:2022-', '')).join(', ')}</div>}
      </td>
      <td className="req-statement">
        {req.text
          ? <p className="req-text">{req.text}</p>
          : <p className="muted small flush">Texte de l'exigence non importé : un administrateur l'importe depuis Paramétrage → Référentiel NIS 2.</p>}
        {state.error && <Notice tone="error" className="req-error">{state.error}</Notice>}
      </td>
      <td className="req-answer">
        <select id={'answer-' + req.id} value={value} disabled={readOnly} aria-label={`Réponse ${req.code}`}
          onChange={e => { setValue(e.target.value); save(e.target.value) }}>
          <option value="">— Sans réponse —</option>
          {SCORE_LABELS.map((l, i) => <option key={i} value={i}>{l}</option>)}
          <option value={NA}>Non applicable</option>
        </select>
        <textarea rows={2} className="req-justification" value={justification} disabled={readOnly}
          placeholder={value === NA ? 'Justification obligatoire' : 'Constat, preuve…'}
          aria-label={`Justification ${req.code}`}
          onChange={e => setJustification(e.target.value)} onBlur={() => justification !== req.justification && save()} />
        {state.saved && <div className="muted small">{state.saved}</div>}
        <Evidence assessmentId={assessmentId} req={req} readOnly={readOnly} />
      </td>
    </tr>
  )
}

/**
 * Questionnaire d'une évaluation, par objectif de sécurité puis thématique
 * (NIS-01, NIS-04). Chaque réponse est enregistrée aussitôt saisie. Constat 61 de l'audit du
 * 2026-11-30 : plusieurs objectifs ouverts à la fois, « Sans réponse seulement » et « Exigence
 * suivante sans réponse » pour finir.
 */
export default function Questionnaire({ assessment, onChanged }) {
  const [q, setQ] = useState(null)
  const [error, setError] = useState('')
  const [open, setOpen] = useState(() => new Set())
  // Exigences sans réponse au moment du filtre : une exigence répondue reste à l'écran, le temps de sa justification.
  const [only, setOnly] = useState(null)
  const [jump, setJump] = useState(null)
  const cursor = useRef(null)
  useEffect(() => {
    if (jump === null) return
    const row = document.getElementById('req-' + jump)
    row?.scrollIntoView?.({ block: 'center' })
    document.getElementById('answer-' + jump)?.focus()
    setJump(null)
  }, [jump])
  const readOnly = assessment.status === 'Validée'
  const load = () => api.assessments.questionnaire(assessment.id).then(setQ).catch(e => setError(e.message))
  useEffect(() => { load() }, [assessment.id])
  if (error) return <Notice tone="error">{error}</Notice>
  if (!q) return <Loading />

  const all = q.objectives.flatMap(o => o.themes.flatMap(t => t.requirements))
  const answered = (rs) => rs.filter(isAnswered).length
  const objectiveOf = id => q.objectives.find(o => o.themes.some(t => t.requirements.some(r => r.id === id)))
  const toggle = id => setOpen(prev => { const next = new Set(prev); if (next.has(id)) next.delete(id); else next.add(id); return next })
  const shown = r => !only || only.has(r.id)
  const filter = on => setOnly(on ? new Set(all.filter(r => !isAnswered(r)).map(r => r.id)) : null)
  // L'exigence sans réponse qui suit la dernière atteinte, en reprenant au début ; son objectif s'ouvre.
  const next = () => {
    const from = all.findIndex(r => r.id === cursor.current)
    const target = [...all.slice(from + 1), ...all.slice(0, from + 1)].find(r => !isAnswered(r))
    if (!target) return
    cursor.current = target.id
    const o = objectiveOf(target.id)
    setOpen(prev => new Set(prev).add(o.id))
    if (only && !only.has(target.id)) setOnly(prev => new Set(prev).add(target.id))
    setJump(target.id)
  }
  const left = all.length - answered(all)
  const onSaved = (res) => {
    // Compteurs à jour sans recharger le questionnaire (saisie en cours ailleurs).
    setQ(prev => ({ ...prev, objectives: prev.objectives.map(o => ({ ...o, themes: o.themes.map(t => ({
      ...t, requirements: t.requirements.map(r => r.id === res.requirementId ? { ...r, ...res } : r) })) })) }))
    if (res.assessmentStatus !== assessment.status) onChanged()
  }

  return (
    <div className="card">
      <p className="muted small questionnaire-summary">
        {answered(all)} réponse(s) sur {all.length} exigences applicables à une {assessment.entityCategory.toLowerCase()} · {q.referentialVersion}
        {readOnly && ' · Évaluation validée : lecture seule.'}
      </p>
      <progress className="questionnaire-progress" max={all.length || 1} value={answered(all)}
        aria-label={`${answered(all)} réponses sur ${all.length}`} />
      <div className="questionnaire-tools">
        {!readOnly && <button type="button" className="btn small" onClick={next} disabled={left === 0}>
          {left === 0 ? 'Toutes les exigences ont une réponse' : `Exigence suivante sans réponse (${left})`}</button>}
        <label className="questionnaire-only">
          <input type="checkbox" checked={!!only} onChange={e => filter(e.target.checked)} /> Sans réponse seulement</label>
        <button type="button" className="btn ghost small" onClick={() => setOpen(new Set(q.objectives.map(o => o.id)))}>Tout déplier</button>
        <button type="button" className="btn ghost small" onClick={() => setOpen(new Set())}>Tout replier</button>
      </div>
      {q.objectives.map(o => {
        const rs = o.themes.flatMap(t => t.requirements)
        const isOpen = open.has(o.id)
        const themes = o.themes.map(t => ({ ...t, requirements: t.requirements.filter(shown) })).filter(t => t.requirements.length > 0)
        if (only && themes.length === 0) return null
        return (
          <div key={o.id} className="questionnaire-objective">
            <button className="obj-toggle" aria-expanded={isOpen} onClick={() => toggle(o.id)}>
              <span><b>{o.id}. {o.title}</b> <span className="muted small">· {o.pillar}</span></span>
              <span className="muted small">{answered(rs)}/{rs.length}</span>
            </button>
            {isOpen && themes.map(t => (
              <div key={t.theme} className="questionnaire-theme">
                <h4>{t.theme}</h4>
                <table>
                  <thead><tr><th>Exigence</th><th>Énoncé</th><th>Réponse</th></tr></thead>
                  <tbody>{t.requirements.map(r =>
                    <RequirementRow key={r.id} assessmentId={assessment.id} req={r} readOnly={readOnly} onSaved={onSaved} />)}</tbody>
                </table>
              </div>
            ))}
          </div>
        )
      })}
      {only && only.size === 0 && <p className="muted">Toutes les exigences ont une réponse.</p>}
    </div>
  )
}
