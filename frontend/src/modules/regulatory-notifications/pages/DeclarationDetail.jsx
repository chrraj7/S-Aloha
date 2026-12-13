import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import RecordDetail from '../../../core/components/RecordDetail'
import { dateTimeFr } from '../../../core/fields'
import { IconBox } from '../../../core/components/icons'
import { declarationConfig, remaining } from '../config'

/** Status reached by the submission of each legal step (DRG-05). */
const STEP_STATUS = { 'Early warning': 'Early warning sent', Notification: 'Notification sent', 'Final report': 'Final report sent' }
const SIX_HOURS = 6 * 3600 * 1000
/** API sections (RegulatoryNotification.Rubrics) and their field. */
const RUBRIC_KEYS = {
  'Suspected malicious act': 'suspectedMalicious', 'Cross-border effects': 'crossBorderImpact', Severity: 'severity', Impact: 'impact',
  'Indicators of compromise': 'compromiseIndicators', 'Nature of the breach': 'breachNature', 'Categories of data': 'personalDataCategories',
  'Number of people': 'dataSubjectsCount', 'Likely consequences': 'likelyConsequences', 'Measures taken': 'measuresTaken',
}

/** The time that moves on: the time remaining is recomputed every minute. */
function useNow() {
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const t = setInterval(() => setNow(Date.now()), 60000)
    return () => clearInterval(t)
  }, [])
  return now
}

/**
 * Finding 65: the time remaining before the next legal deadline, in the header. Amber under
 * 6 h, red once passed (DRG-11).
 */
export function Countdown({ r }) {
  const now = useNow()
  if (!r.nextStep || !r.nextDueAt) return null
  const left = new Date(r.nextDueAt).getTime() - now
  const tone = left < 0 ? 'is-late' : left < SIX_HOURS ? 'is-soon' : ''
  return (
    <p className={'countdown ' + tone} role="status">
      <b>{r.nextStep} to {r.authority}</b>: {left < 0 ? `deadline passed by ${remaining(left)}` : `remaining ${remaining(left)}`}
      <span className="muted small"> · before {dateTimeFr(r.nextDueAt)}</span>
    </p>
  )
}

/**
 * DRG-10, DRG-11 (findings 64 to 66): timeline of the legal steps below the header. Each step states
 * its state; the next step offers "Mark as sent…", which opens the step's dialog
 * (sending date, preview of the frozen content). The contents already sent can be read again as they are.
 */
function Timeline({ r, ui }) {
  const now = useNow()
  return (
    <section className="card declaration-steps" aria-labelledby="etapes-legales">
      <h2 className="card-title" id="etapes-legales">Legal steps</h2>
      <p className="muted small">
        Incident <Link to={'/incidents/' + r.incidentId}><b>{r.incidentReference}</b> {r.incidentTitle}</Link>
      </p>
      <ol className="timeline">
        {r.steps.map(s => {
          const target = STEP_STATUS[s.step]
          const late = !s.sentAt && new Date(s.dueAt).getTime() < now
          const state = s.sentAt ? (s.late ? 'Sent late' : 'Sent') : late ? 'Deadline passed' : 'To send'
          return (
            <li key={s.step} className={'timeline-step' + (s.sentAt ? ' is-done' : late ? ' is-late' : '')}>
              <span className="timeline-dot" aria-hidden="true" />
              <div>
                <b>{s.step}</b> <span className={'badge ' + (s.sentAt ? (s.late ? 't-wait' : 't-done') : late ? 't-bad' : 't-new')}>{state}</span>
                <div className="small muted">
                  Due: {dateTimeFr(s.dueAt)}{s.sentAt && <> · sent on {dateTimeFr(s.sentAt)}</>}
                  {!s.sentAt && !late && <> · remaining {remaining(new Date(s.dueAt).getTime() - now)}</>}
                </div>
                {!s.sentAt && target && ui?.can(target) && (
                  <button type="button" className="btn small" onClick={() => ui.step(target)}>Mark as sent…</button>)}
              </div>
            </li>)
        })}
      </ol>
      {r.sentVersions.length > 0 && <>
        <h3 className="form-heading">Content sent</h3>
        {r.sentVersions.map(v => (
          <details key={v.step + v.sentAt}>
            <summary>{v.step} — {dateTimeFr(v.sentAt)}</summary>
            <dl className="small sent-version">
              <dt>Summary</dt><dd>{v.summary ?? '—'}</dd>
              <dt>Impact</dt><dd>{v.impact ?? '—'}</dd>
              <dt>Measures taken</dt><dd>{v.measuresTaken ?? '—'}</dd>
            </dl>
          </details>))}
      </>}
    </section>
  )
}

/**
 * DRG-08 (finding 63): sections expected by the regime, still empty, as a checklist;
 * each leads to its field.
 */
export function Rubrics({ r, ui }) {
  if (!r.missingRubrics?.length) return null
  const keyOf = label => RUBRIC_KEYS[label] ?? declarationConfig.fields.find(fd => fd.label === label)?.key
  return (
    <section className="notice warn rubrics" aria-labelledby="sections">
      <b id="sections">Expected content ({r.regime}) before sending to {r.authority}</b>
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

// Target record: the time remaining in the header, then the timeline and the sections to complete, before the tabs.
const config = { ...declarationConfig, headline: r => <Countdown r={r} /> }

export default function DeclarationDetail() {
  return <RecordDetail config={config} urgent={(r, reload, ui) => <><Timeline r={r} ui={ui} /><Rubrics r={r} ui={ui} /></>} />
}
