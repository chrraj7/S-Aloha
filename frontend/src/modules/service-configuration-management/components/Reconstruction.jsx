// CAR-15, CAR-17 : l'onglet « Reconstruction » d'un CI — sa fiche de reconstruction, ses tests de restauration.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr, dateTimeFr, todayIso } from '../../../core/fields'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

const AUTOMATIONS = ['Aucune', 'Partielle', 'Complète']
const CONFIDENCES = ['Faible', 'Moyen', 'Élevé']

const form = s => ({
  rebuildHours: s.rebuildHours != null ? String(s.rebuildHours).replace('.', ',') : '', recoverySite: s.recoverySite ?? '',
  procedure: s.procedure && !s.procedure.hidden ? s.procedure.reference : '',
  automation: s.automation ?? '', automationTool: s.automationTool ?? '', confidence: s.confidence ?? '',
})

export default function Reconstruction({ ci }) {
  const [sheet, setSheet] = useState(null)
  const [f, setF] = useState(null)
  const [test, setTest] = useState({ testedOn: todayIso(), result: 'Réussi', comment: '' })
  const [msg, setMsg] = useState(null)
  const [recording, setRecording] = useState(false) // #1018 : un double-clic n'enregistre le test qu'une fois
  useEffect(() => { api.configurationItems.reconstruction(ci.id).then(setSheet).catch(e => setMsg({ ok: false, text: e.message })) }, [ci.id])
  if (!sheet) return msg ? <Notice msg={msg} /> : <Loading />

  // La procédure se désigne par la référence de l'article (KB-…), cherchée dans le registre des connaissances ;
  // un article d'un autre périmètre déjà retenu, non affiché, est gardé tel quel.
  const procedureId = async () => {
    const ref = f.procedure.trim().toUpperCase()
    if (!ref) return sheet.procedure?.hidden ? sheet.procedureArticleId : null
    const hit = (await api.knowledge.list({ q: ref })).find(a => a.reference.toUpperCase() === ref)
    if (!hit) throw new Error(`Aucun article de connaissance visible ne porte la référence « ${f.procedure.trim()} ».`)
    return hit.id
  }
  const save = () => procedureId().then(procedureArticleId => api.configurationItems.saveReconstruction(ci.id, {
    rebuildHours: f.rebuildHours === '' ? null : Number(String(f.rebuildHours).replace(',', '.')),
    recoverySite: f.recoverySite, procedureArticleId,
    automation: f.automation, automationTool: f.automationTool, confidence: f.confidence,
  })).then(s => { setSheet(s); setF(null); setMsg({ ok: true, text: 'Fiche de reconstruction enregistrée.' }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  const record = e => {
    e.preventDefault()
    if (recording) return
    setRecording(true)
    api.configurationItems.addRestorationTest(ci.id, test)
      .then(s => { setSheet(s); setTest({ testedOn: todayIso(), result: 'Réussi', comment: '' }); setMsg({ ok: true, text: 'Test de restauration enregistré.' }) })
      .catch(err => setMsg({ ok: false, text: err.message }))
      .finally(() => setRecording(false))
  }
  // SCM-17 : une durée mesurée en exercice, loin de la durée prévue, se retient comme durée de reconstruction ou s'écarte.
  const review = (d, retain) => api.exercises.reviewDuration(d.exerciseId, d.stepId, retain)
    .then(() => api.configurationItems.reconstruction(ci.id)).then(s => { setSheet(s); setMsg({ ok: true, text: retain ? 'Durée mesurée retenue.' : 'Durée mesurée écartée.' }) })
    .catch(e => setMsg({ ok: false, text: e.message }))
  const field = (key, label, input) => <div className="field"><label htmlFor={'rec-' + key}>{label}</label>{input}</div>
  const choice = (key, options) => (
    <select id={'rec-' + key} value={f[key]} onChange={e => setF({ ...f, [key]: e.target.value })}>
      <option value="">—</option>{options.map(o => <option key={o}>{o}</option>)}
    </select>)

  return (
    <>
      <div className="card">
        <h3 className="card-title">Fiche de reconstruction</h3>
        <Notice msg={msg} />
        {(sheet.durationsToReview ?? []).map(d => (
          <div key={d.stepId} className="notice warn" role="status">
            {String(d.measuredHours).replace('.', ',')} h mesurées, à revoir : l’exercice{' '}
            <Link to={'/continuity/exercises/' + d.exerciseId}>{d.exerciseReference}</Link> a reconstruit ce CI en {String(d.measuredHours).replace('.', ',')} h,
            pour {String(d.plannedHours).replace('.', ',')} h prévues.{' '}
            {sheet.canEdit && <>
              <button type="button" className="btn small" onClick={() => review(d, true)}>Retenir cette durée</button>{' '}
              <button type="button" className="btn ghost small" onClick={() => review(d, false)}>Écarter</button>
            </>}
          </div>))}
        {sheet.complete
          ? <Notice tone="ok">Fiche complète : durée, procédure et test de restauration réussi depuis moins de 12 mois.</Notice>
          : <Notice tone="warn">Fiche incomplète : il manque {sheet.missing.join(', ')}.</Notice>}
        {f ? <>
          <div className="row3">
            {field('rebuildHours', 'Durée de reconstruction (heures)', <input id="rec-rebuildHours" inputMode="decimal" value={f.rebuildHours} onChange={e => setF({ ...f, rebuildHours: e.target.value })} />)}
            {field('recoverySite', 'Site de secours', <input id="rec-recoverySite" maxLength={150} value={f.recoverySite} onChange={e => setF({ ...f, recoverySite: e.target.value })} />)}
            {field('procedure', 'Procédure (référence de l’article)', <input id="rec-procedure" placeholder="KB-2026-0012" value={f.procedure} onChange={e => setF({ ...f, procedure: e.target.value })} />)}
            {field('automation', 'Automatisation', choice('automation', AUTOMATIONS))}
            {f.automation && f.automation !== 'Aucune' && field('automationTool', 'Outil d’automatisation', <input id="rec-automationTool" maxLength={100} value={f.automationTool} onChange={e => setF({ ...f, automationTool: e.target.value })} />)}
            {field('confidence', 'Niveau de confiance', choice('confidence', CONFIDENCES))}
          </div>
          <button className="btn" onClick={save}>Enregistrer</button>{' '}
          <button className="btn ghost" onClick={() => setF(null)}>Annuler</button>
        </> : <>
          <dl className="record-fields">
            <div><dt>Durée de reconstruction</dt><dd>{sheet.rebuildHours != null ? `${String(sheet.rebuildHours).replace('.', ',')} h` : '—'}</dd></div>
            <div><dt>Site de secours</dt><dd>{sheet.recoverySite || '—'}</dd></div>
            <div><dt>Procédure</dt><dd>{!sheet.procedure ? '—'
              : sheet.procedure.hidden ? <i>{sheet.procedure.title}</i>
                : <Link to={'/knowledge/' + sheet.procedure.id}>{sheet.procedure.reference} {sheet.procedure.title}</Link>}</dd></div>
            <div><dt>Automatisation</dt><dd>{sheet.automation ? `${sheet.automation}${sheet.automationTool ? ` (${sheet.automationTool})` : ''}` : '—'}</dd></div>
            <div><dt>Niveau de confiance</dt><dd>{sheet.confidence || '—'}</dd></div>
          </dl>
          {sheet.canEdit && <button className="btn ghost small" onClick={() => setF(form(sheet))}>Modifier la fiche</button>}
        </>}
      </div>

      <div className="card gap-above">
        <h3 className="card-title">Tests de restauration ({sheet.tests.length})</h3>
        <p className="muted small">Dernier test réussi : {sheet.lastSuccessfulTest ? calendarFr(sheet.lastSuccessfulTest) : 'aucun'}.</p>
        {sheet.tests.length > 0 && (
          <DataTable wrap={false} className="gap-below-md" rows={sheet.tests} columns={[
            { h: 'Date du test', v: t => calendarFr(t.testedOn) },
            { h: 'Résultat', cell: 'status', v: t => t.result },
            { h: 'Commentaire', cell: 'wide', v: t => t.comment },
            { h: 'Enregistré par', cell: 'wide', v: t => <>{t.recordedByDisplayName}, {dateTimeFr(t.recordedAt)}</> },
          ]} />)}
        {sheet.canRecordTest && (
          <form onSubmit={record} className="form-grid record-test" aria-label="Enregistrer un test de restauration">
            <div className="field"><label htmlFor="rec-test-date">Date du test</label>
              <input id="rec-test-date" type="date" value={test.testedOn} max={todayIso()} onChange={e => setTest({ ...test, testedOn: e.target.value })} /></div>
            <div className="field"><label htmlFor="rec-test-result">Résultat</label>
              <select id="rec-test-result" value={test.result} onChange={e => setTest({ ...test, result: e.target.value })}>
                <option>Réussi</option><option>Échoué</option>
              </select></div>
            <div className="field full"><label htmlFor="rec-test-comment">Commentaire (facultatif)</label>
              <input id="rec-test-comment" maxLength={1000} value={test.comment} onChange={e => setTest({ ...test, comment: e.target.value })} /></div>
            <div className="full"><button className="btn ghost small" type="submit" disabled={recording}>Enregistrer le test</button></div>
          </form>)}
      </div>
    </>
  )
}
