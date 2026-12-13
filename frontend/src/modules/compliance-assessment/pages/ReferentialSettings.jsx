import React, { useEffect, useState } from 'react'
import { api, getUser } from '../../../api'
import { dateTimeFr } from '../../../core/fields'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import DataTable from '../../../core/components/DataTable'
import FileButton from '../../../core/components/FileButton'

const ANSSI_URL = 'https://cyber.gouv.fr/'

/** NIS-27 : niveaux d'une exigence, sur l'échelle de maturité (1 Initial est le plancher). */
export const LEVELS = [[2, 'Managed'], [3, 'Defined'], [4, 'Controlled and measured'], [5, 'Optimised']]

const toBase64 = (file) => new Promise((resolve, reject) => {
  const reader = new FileReader()
  reader.onload = () => resolve(String(reader.result).split(',')[1] ?? '')
  reader.onerror = () => reject(new Error('Unreadable file.'))
  reader.readAsDataURL(file)
})

function download(name, text) {
  const a = document.createElement('a')
  a.href = URL.createObjectURL(new Blob([text], { type: 'text/csv;charset=utf-8' }))
  a.download = name
  a.click()
  URL.revokeObjectURL(a.href)
}

/**
 * NIS-26 : import d'une structure complète (CSV ou XLSX), en deux temps — vérifier (aperçu,
 * lignes refusées), puis enregistrer. Tout ou rien.
 */
function StructureImport({ onSaved }) {
  const [file, setFile] = useState(null)
  const [version, setVersion] = useState('')
  const [report, setReport] = useState(null)
  const [failure, setFailure] = useState(null)
  const [busy, setBusy] = useState(false)
  const [picker, setPicker] = useState(0)

  const send = async (preview) => {
    setBusy(true); setFailure(null)
    if (preview) setReport(null)
    try {
      const r = await api.compliance.importStructure({ fileName: file.name, content: await toBase64(file), version, preview })
      setReport(r)
      if (!preview) { setFile(null); setVersion(''); setPicker(p => p + 1); onSaved(r) }
    } catch (e) { setReport(null); setFailure({ message: e.message, errors: e.body?.errors ?? [] }) } finally { setBusy(false) }
  }
  const reset = () => { setReport(null); setFailure(null) }

  return (
    <div className="card gap-below">
      <h3 className="setting-title">Import a structure</h3>
      <p className="muted small card-help para-gap">
        To follow a new version of the ReCyF or adapt it to the organisation: a CSV file (UTF-8, separator “;” or “,”) or an XLSX workbook (first sheet), one line per requirement, with the columns <b>Code</b>, <b>Objective</b> (number),
        <b> Objective title</b>, <b>Pillar</b> (Governance, Protection, Defence or Resilience), <b>Theme</b>,
        <b> Targets</b> (“EI/EE” or “EE”) and, optional, <b>ISO controls</b>, <b>Text</b> and <b>Level</b> (2 to 5). The export above gives this format; the French headers and pillar names of the ANSSI structure are read too. A single faulty line refuses the whole file. The imported structure becomes the version in force; validated assessments keep the requirements they assessed.
      </p>
      <div className="import-row">
        <label className="small">Version label
          <input value={version} maxLength={100} placeholder="E.g.: ReCyF 2.6" onChange={e => { setVersion(e.target.value); reset() }} />
        </label>
        <span className="file-choice" key={picker}>
          <FileButton label={file ? 'Change file' : 'Choose a file'} inputLabel="File"
            accept=".csv,.xlsx,text/csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            onFile={f => { setFile(f); reset() }} />
          <span className="muted small">{file ? file.name : 'No file chosen.'}</span>
        </span>
        <button className="btn ghost" disabled={busy || !file || !version.trim()} onClick={() => send(true)}>
          {busy && !report ? 'Checking…' : 'Check'}</button>
        {report?.preview && (
          <button className="btn" disabled={busy} onClick={() => send(false)}>Save the version “{report.version}”</button>
        )}
      </div>
      {failure && (
        <div className="import-failure">
          <Notice tone="error">{failure.message}</Notice>
          {failure.errors.length > 0 && (
            <ul className="small" aria-label="Refused lines">
              {failure.errors.map((e, i) => <li key={i}>Line {e.line}: {e.message}</li>)}
            </ul>
          )}
        </div>
      )}
      {report && (
        <div className={`banner ${report.preview ? '' : 'ok '}card report-banner`}>
          <b>{report.preview ? 'File checked, nothing is saved yet' : `Version “${report.version}” in force`}</b>:
          {' '}{report.objectives} objective(s), {report.requirements} requirement(s) — {report.added} new,
          {' '}{report.updated} already known, {report.retired} removed from the structure in force; {report.withText} with text, {report.withLevel} with a level{!report.hasLevel && ' (Level column absent: current levels kept)'}.
          {report.preview && report.sample?.length > 0 && (
            <DataTable wrap={false} className="report-sample" rows={report.sample} rowKey={r => r.code} columns={[
              { h: 'Requirement', v: r => <b>{r.code}</b> },
              { h: 'Objective', v: r => r.objective },
              { h: 'Pillar', v: r => r.pillar },
              { h: 'Theme', cell: 'wide', v: r => r.theme },
              { h: 'Targets', v: r => r.targets },
              { h: 'Level', v: r => r.level },
            ]} />
          )}
        </div>
      )}
    </div>
  )
}

/**
 * Paramétrage → Référentiel NIS 2 (Admin). La structure du ReCyF est fournie avec S-Aloha ;
 * le texte des exigences, dont la réutilisation commerciale est soumise à l'autorisation de
 * l'ANSSI, est importé ici (NIS-21, ADR-0012). L'Admin peut aussi importer une structure
 * complète qui remplace l'embarquée, l'exporter, y revenir (NIS-26), et régler le niveau de
 * chaque exigence (NIS-27, ADR-0028).
 */
export default function ReferentialSettings() {
  const [ref, setRef] = useState(null)
  const [error, setError] = useState('')
  const [report, setReport] = useState(null)
  const [busy, setBusy] = useState(false)
  const [open, setOpen] = useState(null)
  const [levelError, setLevelError] = useState('')
  const isAdmin = getUser()?.role === 'Admin'
  const load = () => api.compliance.referential().then(setRef).catch(e => setError(e.message))
  useEffect(() => { load() }, [])

  const importFile = async (file) => {
    if (!file) return
    setBusy(true); setReport(null); setError('')
    try {
      setReport(await api.compliance.importText(await file.text()))
      await load()
    } catch (e) { setError(e.message) } finally { setBusy(false) }
  }

  const exportStructure = () => api.compliance.exportStructure()
    .then(x => download(`referentiel-nis2-${x.version.replace(/[^\w.-]+/g, '-')}.csv`, x.csv))
    .catch(e => setError(e.message))

  const restore = () => confirmAction({
    title: 'Back to the built-in structure?',
    body: `The ReCyF provided with S-Aloha (${ref.embeddedVersion}) becomes the version in force again; requirements absent from it are removed. Validated assessments keep the requirements they assessed.`,
    confirmLabel: 'Back to the built-in one'
  }).then(ok => ok && api.compliance.restoreEmbedded().then(load).catch(e => setError(e.message)))

  const setLevel = (r, value) => {
    setLevelError('')
    api.compliance.setLevel(r.id, value === '' ? null : Number(value)).then(load).catch(e => setLevelError(`${r.code}: ${e.message}`))
  }

  if (!ref) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const imported = ref.source === 'Imported'
  return (
    <>
      <h1 className="page-title">NIS 2 framework</h1>
      <p className="page-sub">{ref.version} — {ref.objectives.length} security objectives, {ref.requirements} requirements.</p>
      {error && <Notice tone="error">{error}</Notice>}

      <div className="card gap-below">
        <h3 className="setting-title">Version in force</h3>
        <p className="para-gap">
          {imported
            ? <>Structure <b>imported</b>: “{ref.version}”{ref.importedAt && <>, on {dateTimeFr(ref.importedAt)}</>}{ref.importedBy && <> by {ref.importedBy}</>}.</>
            : <>Structure <b>built in</b>, provided with S-Aloha: {ref.version}.</>}
          {' '}{ref.withLevel}/{ref.requirements} requirement(s) have a level: an assessment's maturity is computed by levels when all its requirements have one, otherwise by score thresholds.
        </p>
        {ref.newerEmbedded && (
          <Notice tone="warn">
            S-Aloha provides a more recent built-in structure ({ref.embeddedVersion}) than the one known at import: go back to the built-in structure to adopt it, or import your own up-to-date version.
          </Notice>
        )}
        {isAdmin && (
          <div className="version-actions">
            <button className="btn ghost" onClick={exportStructure}>Export the structure (CSV)</button>
            {imported && <button className="btn ghost" onClick={restore}>Back to the built-in structure</button>}
          </div>
        )}
      </div>

      {isAdmin && <StructureImport onSaved={() => load()} />}

      <div className="card gap-below">
        <h3 className="setting-title">Requirement texts</h3>
        <p className="para-gap">
          <b>{ref.withText}</b> requirement(s) out of {ref.requirements} have their text
          {ref.lastImport && <> · last import on {dateTimeFr(ref.lastImport)}</>}.
        </p>
        <p className="muted small card-help tab-intro">
          S-Aloha provides the structure of the framework (objectives, identifiers, targets, and the numbers of the corresponding ISO 27002 controls according to the ANSSI mapping table, without their titles). The text of the requirements is published by<a href={ANSSI_URL} target="_blank" rel="noreferrer">ANSSI</a>, whose commercial reuse requires authorisation: import it from a CSV file (separator “;” or “,”) with a column “Reference” (or “Code”) and a column “Content” (or “Text”); the French headers of the ANSSI file are read too. A later import updates the changed texts without touching the assessments' answers.
        </p>
        {isAdmin
          ? <label className={'btn ghost file-pick' + (busy ? ' is-busy' : '')}>
              {busy ? 'Import in progress…' : 'Import a CSV file'}
              <input type="file" accept=".csv,text/csv" hidden disabled={busy}
                onChange={e => { importFile(e.target.files[0]); e.target.value = '' }} />
            </label>
          : <p className="muted small">Import is reserved for administrators.</p>}
        {report && (
          <div className="banner ok card report-banner">
            <b>Import completed</b>: {report.updated} text(s) updated, {report.unchanged} unchanged,
            {' '}{report.withoutText} requirement(s) still without text.
            {report.unknown.length > 0 && <div className="small report-unknown">
              Unknown identifiers ignored ({report.unknown.length}): {report.unknown.join(', ')}</div>}
          </div>
        )}
      </div>

      {levelError && <Notice tone="error">{levelError}</Notice>}
      {ref.objectives.map(o => {
        const isOpen = open === o.id
        return (
          <div key={o.id} className="card obj-card">
            <button className="obj-toggle" aria-expanded={isOpen} onClick={() => setOpen(isOpen ? null : o.id)}>
              <span><b>{o.id}. {o.title}</b> <span className="muted small">· {o.pillar}</span></span>
              <span className="muted small">{o.requirements.filter(r => r.text).length}/{o.requirements.length} with text
                {' · '}{o.requirements.filter(r => r.level).length}/{o.requirements.length} with a level</span>
            </button>
            {isOpen && (
              <DataTable wrap={false} rows={o.requirements} columns={[
                { h: 'Requirement', style: { whiteSpace: 'nowrap' }, v: r => <b>{r.code}</b> },
                { h: 'Theme', v: r => r.theme },
                { h: 'Targets', v: r => [r.forImportant && 'EI', r.forEssential && 'EE'].filter(Boolean).join(', ') },
                { h: 'ISO 27002', className: 'small', v: r => r.isoControls.split(' ').filter(Boolean).map(c => c.replace('27002:2022-', '')).join(', ') },
                { h: 'Level', v: r => isAdmin
                  ? <select aria-label={`Level of ${r.code}`} value={r.level ?? ''} onChange={e => setLevel(r, e.target.value)}>
                      <option value="">—</option>
                      {LEVELS.map(([n, name]) => <option key={n} value={n}>{n} {name}</option>)}
                    </select>
                  : LEVELS.find(([n]) => n === r.level)?.join(' ') },
                { h: 'Text', className: 'small', cell: 'wide', style: { whiteSpace: 'pre-line' }, v: r => r.text || <span className="muted">not imported</span> },
              ]} />
            )}
          </div>
        )
      })}
    </>
  )
}
