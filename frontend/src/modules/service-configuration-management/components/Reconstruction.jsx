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
    api.configurationItems.addRestorationTest(ci.id, test)
      .then(s => { setSheet(s); setTest({ testedOn: todayIso(), result: 'Réussi', comment: '' }); setMsg({ ok: true, text: 'Test de restauration enregistré.' }) })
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
        <h3 className="card-title">Fiche de reconstruction</h3>
        <Notice msg={msg} />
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
          <dl className="small">
            <div><dt className="muted" style={{ display: 'inline' }}>Durée de reconstruction : </dt><dd style={{ display: 'inline', margin: 0 }}>{sheet.rebuildHours != null ? `${String(sheet.rebuildHours).replace('.', ',')} h` : '—'}</dd></div>
            <div><dt className="muted" style={{ display: 'inline' }}>Site de secours : </dt><dd style={{ display: 'inline', margin: 0 }}>{sheet.recoverySite || '—'}</dd></div>
            <div><dt className="muted" style={{ display: 'inline' }}>Procédure : </dt><dd style={{ display: 'inline', margin: 0 }}>{!sheet.procedure ? '—'
              : sheet.procedure.hidden ? <i>{sheet.procedure.title}</i>
                : <Link to={'/knowledge/' + sheet.procedure.id}>{sheet.procedure.reference} {sheet.procedure.title}</Link>}</dd></div>
            <div><dt className="muted" style={{ display: 'inline' }}>Automatisation : </dt><dd style={{ display: 'inline', margin: 0 }}>{sheet.automation ? `${sheet.automation}${sheet.automationTool ? ` (${sheet.automationTool})` : ''}` : '—'}</dd></div>
            <div><dt className="muted" style={{ display: 'inline' }}>Niveau de confiance : </dt><dd style={{ display: 'inline', margin: 0 }}>{sheet.confidence || '—'}</dd></div>
          </dl>
          {sheet.canEdit && <button className="btn ghost small" onClick={() => setF(form(sheet))}>Modifier la fiche</button>}
        </>}
      </div>

      <div className="card" style={{ marginTop: 16 }}>
        <h3 className="card-title">Tests de restauration ({sheet.tests.length})</h3>
        <p className="muted small">Dernier test réussi : {sheet.lastSuccessfulTest ? calendarFr(sheet.lastSuccessfulTest) : 'aucun'}.</p>
        {sheet.tests.length > 0 && (
          <DataTable wrap={false} style={{ marginBottom: 12 }} rows={sheet.tests} columns={[
            { h: 'Date du test', v: t => calendarFr(t.testedOn) },
            { h: 'Résultat', cell: 'status', v: t => t.result },
            { h: 'Commentaire', cell: 'wide', v: t => t.comment },
            { h: 'Enregistré par', cell: 'wide', v: t => <>{t.recordedByDisplayName}, {dateTimeFr(t.recordedAt)}</> },
          ]} />)}
        {sheet.canRecordTest && (
          <form onSubmit={record} className="toolbar" aria-label="Enregistrer un test de restauration">
            <input type="date" aria-label="Date du test" value={test.testedOn} max={todayIso()} onChange={e => setTest({ ...test, testedOn: e.target.value })} />
            <select aria-label="Résultat" value={test.result} onChange={e => setTest({ ...test, result: e.target.value })}>
              <option>Réussi</option><option>Échoué</option>
            </select>
            <input aria-label="Commentaire" placeholder="Commentaire (facultatif)" maxLength={1000} value={test.comment} onChange={e => setTest({ ...test, comment: e.target.value })} />
            <button className="btn ghost small" type="submit">Enregistrer le test</button>
          </form>)}
      </div>
    </>
  )
}
