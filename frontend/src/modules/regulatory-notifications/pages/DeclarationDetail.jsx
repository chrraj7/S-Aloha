import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import RecordDetail from '../../../core/components/RecordDetail'
import { dateTimeFr } from '../../../core/fields'
import { IconBox } from '../../../core/components/icons'
import { declarationConfig, remaining } from '../config'

/** Statut atteint par l'envoi de chaque étape légale (DRG-05). */
const STEP_STATUS = { 'Alerte précoce': 'Alerte précoce envoyée', Notification: 'Notification envoyée', 'Rapport final': 'Rapport final envoyé' }
const SIX_HOURS = 6 * 3600 * 1000
/** Rubriques de l'API (RegulatoryNotification.Rubrics) et leur champ. */
const RUBRIC_KEYS = {
  'Malveillance supposée': 'suspectedMalicious', 'Effets transfrontières': 'crossBorderImpact', Gravité: 'severity', Impact: 'impact',
  'Indicateurs de compromission': 'compromiseIndicators', 'Nature de la violation': 'breachNature', 'Catégories de données': 'personalDataCategories',
  'Nombre de personnes': 'dataSubjectsCount', 'Conséquences probables': 'likelyConsequences', 'Mesures prises': 'measuresTaken',
}

/** L'heure qui avance : le temps restant se recalcule chaque minute. */
function useNow() {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const t = setInterval(() => setNow(Date.now()), 60000)
    return () => clearInterval(t)
  }, [])
  return now
}

/**
 * Constat 65 : le temps restant avant la prochaine échéance légale, dans l'en-tête. Ambre sous
 * 6 h, rouge une fois dépassée (DRG-11).
 */
export function Countdown({ r }) {
  const now = useNow()
  if (!r.nextStep || !r.nextDueAt) return null
  const left = new Date(r.nextDueAt).getTime() - now
  const tone = left < 0 ? 'is-late' : left < SIX_HOURS ? 'is-soon' : ''
  return (
    <p className={'countdown ' + tone} role="status">
      <b>{r.nextStep} à {r.authority}</b> : {left < 0 ? `échéance dépassée de ${remaining(left)}` : `reste ${remaining(left)}`}
      <span className="muted small"> · avant le {dateTimeFr(r.nextDueAt)}</span>
    </p>
  )
}

/**
 * DRG-10, DRG-11 (constats 64 à 66) : frise des étapes légales sous l'en-tête. Chaque étape dit
 * son état ; l'étape suivante propose « Marquer comme envoyée… », qui ouvre la boîte de l'étape
 * (date d'envoi, aperçu du contenu figé). Les contenus déjà envoyés se relisent tels quels.
 */
function Timeline({ r, ui }) {
  const now = useNow()
  return (
    <section className="card declaration-steps" aria-labelledby="etapes-legales">
      <h2 className="card-title" id="etapes-legales">Étapes légales</h2>
      <p className="muted small">
        Incident <Link to={'/incidents/' + r.incidentId}><b>{r.incidentReference}</b> {r.incidentTitle}</Link>
      </p>
      <ol className="timeline">
        {r.steps.map(s => {
          const target = STEP_STATUS[s.step]
          const late = !s.sentAt && new Date(s.dueAt).getTime() < now
          const state = s.sentAt ? (s.late ? 'Envoyée en retard' : 'Envoyée') : late ? 'Échéance dépassée' : 'À envoyer'
          return (
            <li key={s.step} className={'timeline-step' + (s.sentAt ? ' is-done' : late ? ' is-late' : '')}>
              <span className="timeline-dot" aria-hidden="true" />
              <div>
                <b>{s.step}</b> <span className={'badge ' + (s.sentAt ? (s.late ? 't-wait' : 't-done') : late ? 't-bad' : 't-new')}>{state}</span>
                <div className="small muted">
                  Échéance : {dateTimeFr(s.dueAt)}{s.sentAt && <> · envoyée le {dateTimeFr(s.sentAt)}</>}
                  {!s.sentAt && !late && <> · reste {remaining(new Date(s.dueAt).getTime() - now)}</>}
                </div>
                {!s.sentAt && target && ui?.can(target) && (
                  <button type="button" className="btn small" onClick={() => ui.step(target)}>Marquer comme envoyée…</button>)}
              </div>
            </li>)
        })}
      </ol>
      {r.sentVersions.length > 0 && <>
        <h3 className="form-heading">Contenu envoyé</h3>
        {r.sentVersions.map(v => (
          <details key={v.step + v.sentAt}>
            <summary>{v.step} — {dateTimeFr(v.sentAt)}</summary>
            <dl className="small" style={{ margin: '6px 0 10px' }}>
              <dt>Résumé</dt><dd>{v.summary ?? '—'}</dd>
              <dt>Impact</dt><dd>{v.impact ?? '—'}</dd>
              <dt>Mesures prises</dt><dd>{v.measuresTaken ?? '—'}</dd>
            </dl>
          </details>))}
      </>}
    </section>
  )
}

/**
 * DRG-08 (constat 63) : rubriques attendues par le régime, encore vides, en liste à cocher ;
 * chacune mène à son champ.
 */
export function Rubrics({ r, ui }) {
  if (!r.missingRubrics?.length) return null
  const keyOf = label => RUBRIC_KEYS[label] ?? declarationConfig.fields.find(fd => fd.label === label)?.key
  return (
    <section className="notice warn rubrics" aria-labelledby="rubriques">
      <b id="rubriques">Contenu attendu ({r.regime}) avant l’envoi à {r.authority}</b>
      <ul className="rubrics-list">
        {r.missingRubrics.map(label => {
          const key = keyOf(label)
          return (
            <li key={label}>
              <IconBox size={13} className="inline-icon" />{' '}
              {key && ui ? <button type="button" className="link-button" onClick={() => ui.edit(key)}>{label}</button> : label}
            </li>)
        })}
      </ul>
    </section>
  )
}

// Fiche cible : le temps restant dans l'en-tête, puis la frise et les rubriques à compléter, avant les onglets.
const config = { ...declarationConfig, headline: r => <Countdown r={r} /> }

export default function DeclarationDetail() {
  return <RecordDetail config={config} urgent={(r, reload, ui) => <><Timeline r={r} ui={ui} /><Rubrics r={r} ui={ui} /></>} />
}
