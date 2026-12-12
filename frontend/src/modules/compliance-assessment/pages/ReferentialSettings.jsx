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
export const LEVELS = [[2, 'Géré'], [3, 'Défini'], [4, 'Maîtrisé et mesuré'], [5, 'Optimisé']]

const toBase64 = (file) => new Promise((resolve, reject) => {
  const reader = new FileReader()
  reader.onload = () => resolve(String(reader.result).split(',')[1] ?? '')
  reader.onerror = () => reject(new Error('Fichier illisible.'))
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
    <div className="card" style={{ marginBottom: 16 }}>
      <h3 style={{ marginBottom: 6 }}>Importer une structure</h3>
      <p className="muted small card-help" style={{ marginBottom: 10 }}>
        Pour suivre une nouvelle version du ReCyF ou l'adapter à l'organisation : un fichier CSV (UTF-8, séparateur « ; » ou
        « , ») ou un classeur XLSX (première feuille), une ligne par exigence, avec les colonnes <b>Code</b>, <b>Objectif</b> (numéro),
        <b> Titre de l'objectif</b>, <b>Pilier</b> (Gouvernance, Protection, Défense ou Résilience), <b>Thématique</b>,
        <b> Cibles</b> (« EI/EE » ou « EE ») et, facultatives, <b>Mesures ISO</b>, <b>Texte</b> et <b>Niveau</b> (2 à 5).
        L'export ci-dessus donne ce format. Une seule ligne fautive refuse le fichier entier. La structure importée devient la
        version en vigueur ; les évaluations validées gardent les exigences qu'elles ont évaluées.
      </p>
      <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap', alignItems: 'end' }}>
        <label className="small">Libellé de la version
          <input value={version} maxLength={100} placeholder="Ex. : ReCyF 2.6" onChange={e => { setVersion(e.target.value); reset() }} />
        </label>
        <span className="file-choice" key={picker}>
          <FileButton label={file ? 'Changer de fichier' : 'Choisir un fichier'} inputLabel="Fichier"
            accept=".csv,.xlsx,text/csv,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"
            onFile={f => { setFile(f); reset() }} />
          <span className="muted small">{file ? file.name : 'Aucun fichier choisi.'}</span>
        </span>
        <button className="btn ghost" disabled={busy || !file || !version.trim()} onClick={() => send(true)}>
          {busy && !report ? 'Vérification…' : 'Vérifier'}</button>
        {report?.preview && (
          <button className="btn" disabled={busy} onClick={() => send(false)}>Enregistrer la version « {report.version} »</button>
        )}
      </div>
      {failure && (
        <div style={{ marginTop: 12 }}>
          <Notice tone="error">{failure.message}</Notice>
          {failure.errors.length > 0 && (
            <ul className="small" aria-label="Lignes refusées">
              {failure.errors.map((e, i) => <li key={i}>Ligne {e.line} : {e.message}</li>)}
            </ul>
          )}
        </div>
      )}
      {report && (
        <div className={`banner ${report.preview ? '' : 'ok '}card`} style={{ marginTop: 12, marginBottom: 0, display: 'block' }}>
          <b>{report.preview ? 'Fichier vérifié, rien n\'est encore enregistré' : `Version « ${report.version} » en vigueur`}</b> :
          {' '}{report.objectives} objectif(s), {report.requirements} exigence(s) — {report.added} nouvelle(s),
          {' '}{report.updated} déjà connue(s), {report.retired} retirée(s) de la structure en vigueur ; {report.withText} avec
          texte, {report.withLevel} avec niveau{!report.hasLevel && ' (colonne Niveau absente : niveaux actuels gardés)'}.
          {report.preview && report.sample?.length > 0 && (
            <DataTable wrap={false} style={{ marginTop: 8 }} rows={report.sample} rowKey={r => r.code} columns={[
              { h: 'Exigence', v: r => <b>{r.code}</b> },
              { h: 'Objectif', v: r => r.objective },
              { h: 'Pilier', v: r => r.pillar },
              { h: 'Thématique', cell: 'wide', v: r => r.theme },
              { h: 'Cibles', v: r => r.targets },
              { h: 'Niveau', v: r => r.level },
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
    title: 'Revenir à la structure embarquée ?',
    body: `Le ReCyF fourni avec S-Aloha (${ref.embeddedVersion}) redevient la version en vigueur ; les exigences absentes en sont retirées. Les évaluations validées gardent les exigences qu'elles ont évaluées.`,
    confirmLabel: 'Revenir à l\'embarquée'
  }).then(ok => ok && api.compliance.restoreEmbedded().then(load).catch(e => setError(e.message)))

  const setLevel = (r, value) => {
    setLevelError('')
    api.compliance.setLevel(r.id, value === '' ? null : Number(value)).then(load).catch(e => setLevelError(`${r.code} : ${e.message}`))
  }

  if (!ref) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const imported = ref.source === 'Importée'
  return (
    <>
      <h1 className="page-title">Référentiel NIS 2</h1>
      <p className="page-sub">{ref.version} — {ref.objectives.length} objectifs de sécurité, {ref.requirements} exigences.</p>
      {error && <Notice tone="error">{error}</Notice>}

      <div className="card" style={{ marginBottom: 16 }}>
        <h3 style={{ marginBottom: 6 }}>Version en vigueur</h3>
        <p style={{ marginBottom: 10 }}>
          {imported
            ? <>Structure <b>importée</b> : « {ref.version} »{ref.importedAt && <>, le {dateTimeFr(ref.importedAt)}</>}{ref.importedBy && <> par {ref.importedBy}</>}.</>
            : <>Structure <b>embarquée</b>, fournie avec S-Aloha : {ref.version}.</>}
          {' '}{ref.withLevel}/{ref.requirements} exigence(s) ont un niveau : la maturité d'une évaluation se calcule par
          niveaux quand toutes ses exigences en ont un, sinon par seuils de score.
        </p>
        {ref.newerEmbedded && (
          <Notice tone="warn">
            S-Aloha fournit une structure embarquée plus récente ({ref.embeddedVersion}) que celle connue à l'import :
            revenir à la structure embarquée pour l'adopter, ou importer la vôtre à jour.
          </Notice>
        )}
        {isAdmin && (
          <div style={{ display: 'flex', gap: 8, flexWrap: 'wrap' }}>
            <button className="btn ghost" onClick={exportStructure}>Exporter la structure (CSV)</button>
            {imported && <button className="btn ghost" onClick={restore}>Revenir à la structure embarquée</button>}
          </div>
        )}
      </div>

      {isAdmin && <StructureImport onSaved={() => load()} />}

      <div className="card" style={{ marginBottom: 16 }}>
        <h3 style={{ marginBottom: 6 }}>Texte des exigences</h3>
        <p style={{ marginBottom: 10 }}>
          <b>{ref.withText}</b> exigence(s) sur {ref.requirements} ont leur texte
          {ref.lastImport && <> · dernier import le {dateTimeFr(ref.lastImport)}</>}.
        </p>
        <p className="muted small card-help" style={{ marginBottom: 12 }}>
          S-Aloha fournit la structure du référentiel (objectifs, identifiants, cibles, et n° des mesures ISO 27002
          correspondantes selon la table de correspondance de l'ANSSI, sans leurs intitulés). Le texte des exigences est publié par l'<a href={ANSSI_URL} target="_blank" rel="noreferrer">ANSSI</a>,
          dont la réutilisation commerciale est soumise à autorisation : importez-le depuis un fichier CSV (séparateur « ; »
          ou « , ») comportant une colonne « Référence » (ou « Code ») et une colonne « Contenu » (ou « Texte »).
          Un import ultérieur met à jour les textes modifiés sans toucher aux réponses des évaluations.
        </p>
        {isAdmin
          ? <label className="btn ghost" style={{ display: 'inline-flex', cursor: busy ? 'wait' : 'pointer' }}>
              {busy ? 'Import en cours…' : 'Importer un fichier CSV'}
              <input type="file" accept=".csv,text/csv" hidden disabled={busy}
                onChange={e => { importFile(e.target.files[0]); e.target.value = '' }} />
            </label>
          : <p className="muted small">L'import est réservé aux administrateurs.</p>}
        {report && (
          <div className="banner ok card" style={{ marginTop: 12, marginBottom: 0, display: 'block' }}>
            <b>Import terminé</b> : {report.updated} texte(s) mis à jour, {report.unchanged} inchangé(s),
            {' '}{report.withoutText} exigence(s) encore sans texte.
            {report.unknown.length > 0 && <div className="small" style={{ marginTop: 4 }}>
              Identifiants inconnus ignorés ({report.unknown.length}) : {report.unknown.join(', ')}</div>}
          </div>
        )}
      </div>

      {levelError && <Notice tone="error">{levelError}</Notice>}
      {ref.objectives.map(o => {
        const isOpen = open === o.id
        return (
          <div key={o.id} className="card" style={{ marginBottom: 8, padding: 0 }}>
            <button className="obj-toggle" style={{ padding: '12px 16px' }} aria-expanded={isOpen} onClick={() => setOpen(isOpen ? null : o.id)}>
              <span><b>{o.id}. {o.title}</b> <span className="muted small">· {o.pillar}</span></span>
              <span className="muted small">{o.requirements.filter(r => r.text).length}/{o.requirements.length} avec texte
                {' · '}{o.requirements.filter(r => r.level).length}/{o.requirements.length} avec niveau</span>
            </button>
            {isOpen && (
              <DataTable wrap={false} rows={o.requirements} columns={[
                { h: 'Exigence', style: { whiteSpace: 'nowrap' }, v: r => <b>{r.code}</b> },
                { h: 'Thématique', v: r => r.theme },
                { h: 'Cibles', v: r => [r.forImportant && 'EI', r.forEssential && 'EE'].filter(Boolean).join(', ') },
                { h: 'ISO 27002', className: 'small', v: r => r.isoControls.split(' ').filter(Boolean).map(c => c.replace('27002:2022-', '')).join(', ') },
                { h: 'Niveau', v: r => isAdmin
                  ? <select aria-label={`Niveau de ${r.code}`} value={r.level ?? ''} onChange={e => setLevel(r, e.target.value)}>
                      <option value="">—</option>
                      {LEVELS.map(([n, name]) => <option key={n} value={n}>{n} {name}</option>)}
                    </select>
                  : LEVELS.find(([n]) => n === r.level)?.join(' ') },
                { h: 'Texte', className: 'small', cell: 'wide', style: { whiteSpace: 'pre-line' }, v: r => r.text || <span className="muted">non importé</span> },
              ]} />
            )}
          </div>
        )
      })}
    </>
  )
}
