// Rapport d'exercice, imprimable (SCM-11) : ce qu'un auditeur attend d'un exercice — scénario et objectifs, participants
// et présences, plan d'exécution et issue de chaque étape, mesures par service, constats et suites, retour d'expérience.
// Après une conduite : qui a prononcé chaque reprise et à quel titre, le temps de validation, la courbe de rétablissement
// (SCM-25, lue du tableau de conduite, figé à la fin de l'opération) et le journal de l'opération.
import React, { useEffect, useState } from 'react'
import { Link, useParams } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr, dateTimeFr, numberFr } from '../../../core/fields'
import DataTable from '../../../core/components/DataTable'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { LineChart } from '../../../core/pages/reporting/charts'
import { measured } from '../config'
import { hours } from './ExercisePlan'

/** Écart d'un temps de reprise mesuré à son RTO cible, en mots. */
export const gapToRto = s => (s.recoveryHours == null || s.rtoHours == null ? null
  : s.recoveryHours > s.rtoHours ? `RTO cible dépassé de ${numberFr(Math.round((s.recoveryHours - s.rtoHours) * 10) / 10)} h` : 'Dans le RTO cible')

/** Qui a prononcé la reprise d'un service, à quel titre, complète ou non ; ou pourquoi il n'a pas été repris. */
export const recoveryOf = s => (s.notRecovered ? `Non repris : ${s.notRecoveredReason}`
  : !s.recoveredAt ? null
    : `${s.recoveredByDisplayName} (${s.recoveredAs}), le ${dateTimeFr(s.recoveredAt)}${s.partial ? `, partielle : ${s.recoveryComment}` : ''}${s.enteredAfterwards ? ', saisie après coup' : ''}`)

/** Instant d'un point de la courbe, en heures écoulées depuis le départ : « T0 », « T0 + 5,5 h ». */
export const sinceStart = startedAt => at => {
  const elapsed = Math.round((new Date(at) - new Date(startedAt)) / 360000) / 10
  return elapsed <= 0 ? 'T0' : `T0 + ${hours(elapsed)}`
}

export default function ExerciseReport() {
  const { id } = useParams()
  const [data, setData] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => {
    let live = true
    api.exercises.get(id)
      .then(async e => ({
        e, findings: await api.exercises.findings(id), plan: measured(e) ? await api.exercises.plan(id) : null,
        log: e.startedAt ? await api.exercises.log(id) : [],
        curve: e.startedAt ? (await api.exercises.conduct(id)).table.curve : [],
      }))
      .then(d => live && setData(d), x => live && setError(x.message))
    return () => { live = false }
  }, [id])
  if (!data) return error ? <Notice tone="error">{error}</Notice> : <Loading lines={6} />
  const { e, findings, plan, log, curve } = data
  const conducted = !!e.startedAt
  const done = ['Réalisé', 'Clos'].includes(e.status)

  return (
    <article className="exercise-report" aria-label="Rapport d’exercice">
      <p className="no-print">
        <Link to={'/continuity/exercises/' + e.id}>← {e.reference}</Link>{' '}
        <button type="button" className="btn small" onClick={() => window.print()}>Imprimer</button>
      </p>
      <h1 className="page-title">Rapport d’exercice : {e.title}</h1>
      <p className="page-sub">{e.reference} · {e.type}, {e.format} · {e.scenarioKind} · statut : {e.status}</p>
      {!done && <Notice tone="warn">L’exercice n’est pas encore réalisé : ce rapport est provisoire.</Notice>}
      <dl className="record-fields">
        <div><dt>Organisateur</dt><dd>{e.ownerDisplayName || e.ownerId}</dd></div>
        <div><dt>Date prévue</dt><dd>{calendarFr(e.plannedOn)}</dd></div>
        <div><dt>Réalisé le</dt><dd>{e.performedOn ? calendarFr(e.performedOn) : '—'}</dd></div>
        <div><dt>Durée</dt><dd>{hours(e.durationHours) ?? '—'}</dd></div>
        <div><dt>Résultat</dt><dd>{e.result ?? '—'}</dd></div>
        {conducted && <div><dt>Départ (T0)</dt><dd>{dateTimeFr(e.startedAt)}{e.startEnteredAfterwards && ' (saisi après coup)'}</dd></div>}
        {e.endedAt && <div><dt>Fin de l’opération</dt><dd>{dateTimeFr(e.endedAt)}</dd></div>}
      </dl>

      <h2 className="card-title">Scénario</h2>
      <p className="pre-line">{e.scenario || '—'}</p>
      <h2 className="card-title">Objectifs</h2>
      <p className="pre-line">{e.objectives || '—'}</p>

      <h2 className="card-title">Participants</h2>
      <DataTable compact cards={false} label="Participants" rows={e.participants} rowKey={p => p.principalType + p.principalId} empty="Aucun participant." columns={[
        { h: 'Participant', rowHeader: true, v: p => p.principalDisplayName },
        { h: 'Présence', v: p => (p.present === true ? 'Présent' : p.present === false ? 'Absent' : 'Non notée') },
      ]} />

      {e.services.length > 0 && <>
        <h2 className="card-title">Services visés</h2>
        <DataTable compact cards={false} label="Services visés" rows={e.services} columns={[
          { h: 'Service', rowHeader: true, v: s => <>{s.reference} {s.title}</> },
          { h: 'Criticité', v: s => s.criticality },
          { h: 'RTO cible', v: s => hours(s.rtoHours) },
          { h: 'Temps de reprise mesuré', v: s => hours(s.recoveryHours) },
          { h: 'Perte de données constatée', v: s => hours(s.dataLossHours) },
          { h: 'Écarts', v: s => (s.gaps?.length ? <ul className="issue-list">{s.gaps.map(g => <li key={g}>{g}</li>)}</ul> : gapToRto(s)) },
          conducted && { h: 'Reprise prononcée', v: s => recoveryOf(s) },
          conducted && { h: 'Validation', v: s => s.validationMinutes != null && `${s.validationMinutes} min` },
        ]} />
      </>}

      {conducted && <>
        <h2 className="card-title">Courbe de rétablissement</h2>
        {curve.length > 1
          ? <LineChart title="Part des services visés repris, pondérée par leur criticité" first="Depuis le départ" unit=" %"
              label={sinceStart(e.startedAt)} days={curve.map(p => ({ date: p.at, share: p.share }))}
              series={[{ key: 'share', label: 'Services repris', slot: 1 }]} />
          : <p className="muted">Aucune reprise prononcée : la courbe part de T0 et n’a pas encore monté.</p>}
      </>}

      {plan && <>
        <h2 className="card-title">Plan d’exécution</h2>
        <DataTable compact cards={false} label="Plan d’exécution" rows={plan.steps} empty="Aucun plan dressé." columns={[
          { h: 'Vague', v: s => s.wave },
          { h: 'Étape', rowHeader: true, v: s => s.title },
          { h: 'Durée prévue', v: s => hours(s.plannedHours) },
          { h: 'Intervenant', v: s => s.assigneeDisplayName },
          { h: 'Durée mesurée', v: s => s.measuredHours != null && <>{hours(s.measuredHours)}{s.durationReview && ` (${s.durationReview.toLowerCase()})`}</> },
          { h: 'Issue', v: s => <>{s.status}{s.exclusionReason && ` (${s.exclusionReason})`}{s.testRecorded === false && ' — test de restauration non enregistré'}</> },
        ]} />
      </>}

      {conducted && <>
        <h2 className="card-title">Journal de l’opération</h2>
        <DataTable compact cards={false} label="Journal de l’opération" rows={log} empty="Aucune entrée." columns={[
          { h: 'Instant', v: l => <>{dateTimeFr(l.at)}{l.enteredAfterwards && ' (après coup)'}</> },
          { h: 'Nature', v: l => l.kind },
          { h: 'Entrée', rowHeader: true, v: l => l.text },
          { h: 'Auteur', v: l => (l.automatic ? 'Tafarina' : l.authorDisplayName || l.author) },
        ]} />
      </>}

      <h2 className="card-title">Constats et suites</h2>
      <DataTable compact cards={false} label="Constats et suites" rows={findings} empty="Aucun constat." columns={[
        { h: 'Constat', rowHeader: true, v: f => f.text },
        { h: 'Gravité', v: f => f.severity },
        { h: 'Suite', v: f => (!f.followUp ? 'Sans suite' : f.followUp === 'Accepté' ? `Accepté : ${f.acceptanceReason}` : `${f.followUp} ${f.linkedReference}`) },
        { h: 'Relevé par', v: f => f.createdByDisplayName || f.createdBy },
      ]} />

      <h2 className="card-title">Retour d’expérience</h2>
      <p className="pre-line">{e.feedback || '—'}</p>
      <p className="muted small">Rapport établi depuis Tafarina le {dateTimeFr(new Date().toISOString())}.</p>
    </article>
  )
}
