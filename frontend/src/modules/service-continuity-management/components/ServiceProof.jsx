// Fiche d'un service, encadré « Continuité » (SCM-20, SCM-34, SCM-37) : son niveau de préparation et ce qui lui manque,
// sa dernière épreuve avec ses écarts, et la preuve à confirmer quand un changement ou un incident majeur est survenu
// depuis.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr, dateTimeFr, numberFr } from '../../../core/fields'
import { hrefOf } from '../../../core/itemTypes'
import Notice from '../../../core/components/Notice'

const LEVEL_TONE = ['t-bad', 't-wait', 't-wait', 't-progress', 't-done', 't-done']
const hours = h => (h == null ? '—' : `${numberFr(h)} h`)

export default function ServiceProof({ service }) {
  const [p, setP] = useState(null)
  const [reason, setReason] = useState('')
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  useEffect(() => { api.services.continuityProof(service.id).then(setP).catch(() => setP(null)) }, [service.id, service.updatedAt])
  // Un service qui n'est pas En service n'a pas de niveau de préparation.
  if (!p || service.status !== 'En service') return null
  const confirm = e => {
    e.preventDefault()
    setBusy(true); setMsg(null)
    api.services.confirmProof(service.id, reason).then(v => { setP(v); setReason(''); setMsg({ ok: true, text: 'Preuve maintenue.' }) })
      .catch(x => setMsg({ ok: false, text: x.message })).finally(() => setBusy(false))
  }
  const proof = p.lastProof
  return (
    <section className="card gap-above" aria-label="Continuité">
      <h3 className="card-title">Continuité</h3>
      <p>Niveau de préparation : <span className={'badge ' + LEVEL_TONE[p.level]}>{p.level} · {p.levelName}</span>
        {p.toConfirm && <span className="badge t-wait trailing">preuve à confirmer</span>}</p>
      {p.missing.length > 0 && <>
        <p className="muted small">Ce qui manque pour le niveau suivant :</p>
        <ul className="issue-list">{p.missing.map(m => <li key={m}>{m}</li>)}</ul>
      </>}
      {proof ? (
        <>
          <p className="gap-above-sm">
            Dernière épreuve : {calendarFr(proof.performedOn)}, {proof.format}
            {proof.exerciseId && <> (<Link to={'/continuity/exercises/' + proof.exerciseId}>{proof.reference}</Link>)</>}
            {proof.notRecovered ? ' — service non repris' : <> — repris en {hours(proof.recoveryHours)}{!proof.complete && ', reprise partielle'}, {hours(proof.dataLossHours)} de données perdues</>}.
          </p>
          {proof.gaps.length > 0 && <ul className="issue-list">{proof.gaps.map(g => <li key={g}>{g}</li>)}</ul>}
        </>
      ) : <p className="muted small gap-above-sm">Aucune épreuve : aucune reprise de ce service n’a été réalisée à un format mesuré.</p>}
      {p.toConfirm && (
        <div className="notice warn gap-above-sm" role="status">
          Depuis cette épreuve :
          <ul className="issue-list">{p.causes.map(c => (
            <li key={c.type + c.id}>{c.type === 'change' ? 'changement mis en œuvre' : 'incident majeur'}{' '}
              <Link to={hrefOf(c.type, c.id)}>{c.reference}</Link> {c.title}, le {dateTimeFr(c.at)}</li>))}
          </ul>
          Le service garde son niveau ; la preuve est à confirmer, par une nouvelle épreuve ou par une attestation.
        </div>)}
      <Notice msg={msg} />
      {p.toConfirm && p.canConfirm && (
        <form className="inline-form gap-above-sm" onSubmit={confirm} aria-label="Preuve maintenue">
          <input required maxLength={500} aria-label="Motif pour maintenir la preuve" value={reason} onChange={e => setReason(e.target.value)}
            placeholder="Pourquoi l’épreuve vaut encore" />
          <button className="btn ghost small" disabled={busy}>Attester : preuve maintenue</button>
        </form>)}
      {p.confirmation && !p.toConfirm && (
        <p className="muted small">Preuve maintenue le {dateTimeFr(p.confirmation.confirmedAt)} par {p.confirmation.by} : {p.confirmation.reason}</p>)}
    </section>
  )
}
