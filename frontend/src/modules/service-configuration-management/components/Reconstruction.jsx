// CAR-15, CAR-17 : l'onglet « Reconstruction » d'un CI — sa fiche de reconstruction, ses tests de restauration.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr, dateTimeFr, todayIso } from '../../../core/fields'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

const AUTOMATIONS = ['None', 'Partial', 'Full']
const CONFIDENCES = ['Low', 'Medium', 'High']

const form = s => ({
  rebuildHours: s.rebuildHours != null ? String(s.rebuildHours).replace('.', ',') : '', recoverySite: s.recoverySite ?? '',
  procedure: s.procedure && !s.procedure.hidden ? s.procedure.reference : '',
  automation: s.automation ?? '', automationTool: s.automationTool ?? '', confidence: s.confidence ?? '',
})

export default function Reconstruction({ ci }) {
  const [sheet, setSheet] = useState(null)
  const [f, setF] = useState(null)
  const [test, setTest] = useState({ testedOn: todayIso(), result: 'Successful', comment: '' })
  const [msg, setMsg] = useState(null)
  useEffect(() => { api.configurationItems.reconstruction(ci.id).then(setSheet).catch(e => setMsg({ ok: false, text: e.message })) }, [ci.id])
  if (!sheet) return msg ? <Notice msg={msg} /> : <Loading />

  // La procédure se désigne par la référence de l'article (KB-…), cherchée dans le registre des connaissances ;
  // un article d'un autre périmètre déjà retenu, non affiché, est gardé tel quel.
  const procedureId = async () => {
    const ref = f.procedure.trim().toUpperCase()
    if (!ref) return sheet.procedure?.hidden ? sheet.procedureArticleId : null
    const hit = (await api.knowledge.list({ q: ref })).find(a => a.reference.toUpperCase() === ref)
    if (!hit) throw new Error(`No visible knowledge article has the reference “${f.procedure.trim()}”.`)
    return hit.id
  }
  const save = () => procedureId().then(procedureArticleId => api.configurationItems.saveReconstruction(ci.id, {
    rebuildHours: f.rebuildHours === '' ? null : Number(String(f.rebuildHours).replace(',', '.')),
    recoverySite: f.recoverySite, procedureArticleId,
    automation: f.automation, automationTool: f.automationTool, confidence: f.confidence,
  })).then(s => { setSheet(s); setF(null); setMsg({ ok: true, text: 'Rebuild sheet saved.' }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  const record = e => {
    e.preventDefault()
    api.configurationItems.addRestorationTest(ci.id, test)
      .then(s => { setSheet(s); setTest({ testedOn: todayIso(), result: 'Successful', comment: '' }); setMsg({ ok: true, text: 'Restoration test recorded.' }) })
      .catch(err => setMsg({ ok: false, text: err.message }))
  }
  const field = (key, label, input) => <div className="field"><label htmlFor={'rec-' + key}>{label}</label>{input}</div>
  const choice = (key, options) => (
    <select id={'rec-' + key} value={f[key]} onChange={e => setF({ ...f, [key]: e.target.value })}>
      <option value="">—</option>{options.map(o => <option key={o}>{o}</option>)}
    </select>)

  return (
    <>
      <div className="card">
        <h3 className="card-title">Rebuild sheet</h3>
        <Notice msg={msg} />
        {sheet.complete
          ? <Notice tone="ok">Complete sheet: duration, procedure and restoration test successful within the last 12 months.</Notice>
          : <Notice tone="warn">Incomplete sheet: missing {sheet.missing.join(', ')}.</Notice>}
        {f ? <>
          <div className="row3">
            {field('rebuildHours', 'Rebuild duration (hours)', <input id="rec-rebuildHours" inputMode="decimal" value={f.rebuildHours} onChange={e => setF({ ...f, rebuildHours: e.target.value })} />)}
            {field('recoverySite', 'Recovery site', <input id="rec-recoverySite" maxLength={150} value={f.recoverySite} onChange={e => setF({ ...f, recoverySite: e.target.value })} />)}
            {field('procedure', 'Procedure (article reference)', <input id="rec-procedure" placeholder="KB-2026-0012" value={f.procedure} onChange={e => setF({ ...f, procedure: e.target.value })} />)}
            {field('automation', 'Automation', choice('automation', AUTOMATIONS))}
            {f.automation && f.automation !== 'None' && field('automationTool', 'Automation tool', <input id="rec-automationTool" maxLength={100} value={f.automationTool} onChange={e => setF({ ...f, automationTool: e.target.value })} />)}
            {field('confidence', 'Confidence level', choice('confidence', CONFIDENCES))}
          </div>
          <button className="btn" onClick={save}>Save</button>{' '}
          <button className="btn ghost" onClick={() => setF(null)}>Cancel</button>
        </> : <>
          <dl className="record-fields">
            <div><dt>Rebuild duration</dt><dd>{sheet.rebuildHours != null ? `${String(sheet.rebuildHours).replace('.', ',')} h` : '—'}</dd></div>
            <div><dt>Recovery site</dt><dd>{sheet.recoverySite || '—'}</dd></div>
            <div><dt>Procedure</dt><dd>{!sheet.procedure ? '—'
              : sheet.procedure.hidden ? <i>{sheet.procedure.title}</i>
                : <Link to={'/knowledge/' + sheet.procedure.id}>{sheet.procedure.reference} {sheet.procedure.title}</Link>}</dd></div>
            <div><dt>Automation</dt><dd>{sheet.automation ? `${sheet.automation}${sheet.automationTool ? ` (${sheet.automationTool})` : ''}` : '—'}</dd></div>
            <div><dt>Confidence level</dt><dd>{sheet.confidence || '—'}</dd></div>
          </dl>
          {sheet.canEdit && <button className="btn ghost small" onClick={() => setF(form(sheet))}>Edit the sheet</button>}
        </>}
      </div>

      <div className="card gap-above">
        <h3 className="card-title">Restoration tests ({sheet.tests.length})</h3>
        <p className="muted small">Last successful test: {sheet.lastSuccessfulTest ? calendarFr(sheet.lastSuccessfulTest) : 'none'}.</p>
        {sheet.tests.length > 0 && (
          <DataTable wrap={false} className="gap-below-md" rows={sheet.tests} columns={[
            { h: 'Test date', v: t => calendarFr(t.testedOn) },
            { h: 'Outcome', cell: 'status', v: t => t.result },
            { h: 'Comment', cell: 'wide', v: t => t.comment },
            { h: 'Recorded by', cell: 'wide', v: t => <>{t.recordedByDisplayName}, {dateTimeFr(t.recordedAt)}</> },
          ]} />)}
        {sheet.canRecordTest && (
          <form onSubmit={record} className="form-grid record-test" aria-label="Record a restoration test">
            <div className="field"><label htmlFor="rec-test-date">Test date</label>
              <input id="rec-test-date" type="date" value={test.testedOn} max={todayIso()} onChange={e => setTest({ ...test, testedOn: e.target.value })} /></div>
            <div className="field"><label htmlFor="rec-test-result">Outcome</label>
              <select id="rec-test-result" value={test.result} onChange={e => setTest({ ...test, result: e.target.value })}>
                <option>Successful</option><option>Failed</option>
              </select></div>
            <div className="field full"><label htmlFor="rec-test-comment">Comment (optional)</label>
              <input id="rec-test-comment" maxLength={1000} value={test.comment} onChange={e => setTest({ ...test, comment: e.target.value })} /></div>
            <div className="full"><button className="btn ghost small" type="submit">Record the test</button></div>
          </form>)}
      </div>
    </>
  )
}
