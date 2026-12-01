import React, { useEffect, useRef, useState } from 'react'
import { noteVisit } from '../navMemory'
import { useUnsavedGuard } from '../unsavedGuard'
import { Link, useNavigate, useParams } from 'react-router-dom'
import { api, getUser } from '../../api'
import RecordForm, { applies, isRequired, toForm, toPayload } from './RecordForm'
import StatusBadge from './StatusBadge'
import LinkedItems from './LinkedItems'
import { dateFr } from '../fields'
import useTransitions from '../useTransitions'
import StatusField, { forceOptions } from './StatusField'
import History, { labelsOf } from './History'
import Comments from './Comments'
import Attachments from './Attachments'
import DeleteDialog from './DeleteDialog'
import PerimeterSelect from './PerimeterSelect'
import usePerimeters, { perimeterName } from '../usePerimeters'
import Notice from './Notice'
import RecordActions, { nextSteps } from './RecordActions'
import RecordBlocks from './RecordBlocks'
import useManagerOn from '../useManagerOn'

/**
 * Édition : statut + champs. Recréé (clé) quand on change d'enregistrement, pas à chaque
 * rechargement : la saisie en cours survit aux actions des encadrés, qui rechargent la fiche
 * (chantier F15, constat 39). Les champs modifiés gardent la valeur saisie, les autres prennent
 * celle de l'enregistrement rechargé.
 */
/** SOC-15 : statuts de clôture des pratiques (avec ceux sans transition sortante). */
const CLOSED = ['Clos', 'Close', 'Rejeté', 'Rejetée', 'Annulée', 'Réalisée', 'Abandonnée', 'Retiré']

function Editor({ config, record, onSaved }) {
  const role = getUser()?.role
  const perimeters = usePerimeters()
  // PER-06 : gestionnaire du périmètre de l'enregistrement (ADR-0014 D4 : le rôle par
  // périmètre prime sur le rôle AD) ; tant que la liste n'est pas chargée, le rôle AD.
  const here = perimeters.find(p => p.id === record.perimeterId)?.role
  const isManager = ['Admin', 'Manager'].includes(here ?? role)
  const [perimeterId, setPerimeterId] = useState(record.perimeterId)
  const movedByUser = useRef(false)
  const move = id => { movedByUser.current = true; setPerimeterId(id) }
  // PER-07 : déplacer vers un périmètre dont on est aussi gestionnaire.
  const targets = perimeters.filter(p => ['Admin', 'Manager'].includes(p.role))
  const readOnly = config.managerOnly && !isManager
  const [f, setF] = useState(() => ({ ...toForm(config.fields, record), status: record.status }))
  // Champs modifiés par l'utilisateur depuis le dernier enregistrement.
  // L'état sert au rendu, la référence à la mise à jour : toujours exacte, même si une saisie
  // précède l'effet (frappe rapide juste après l'affichage).
  const [touched, setTouchedState] = useState({})
  const touchedRef = useRef({})
  const setTouched = next => { touchedRef.current = next; setTouchedState(next) }
  // Ne se met à jour que sur un enregistrement rechargé, jamais au montage : la valeur initiale
  // vient déjà de cet enregistrement.
  const synced = useRef(record)
  useEffect(() => {
    if (synced.current === record) return
    synced.current = record
    setF(prev => {
      const next = { ...toForm(config.fields, record), status: record.status }
      for (const k of Object.keys(touchedRef.current)) next[k] = prev[k]
      return next
    })
    if (!movedByUser.current) setPerimeterId(record.perimeterId)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [record])
  const [msg, setMsg] = useState(null)
  const nav = useNavigate()
  const graph = useTransitions(config.api.transitions)
  const [reason, setReason] = useState('')
  const [deleting, setDeleting] = useState(null)   // aperçu SOC-14 de la suppression
  const merge = patch => setF(prev => ({ ...prev, ...patch }))
  // Saisie de l'utilisateur : le champ est marqué modifié.
  const edit = patch => { setTouched({ ...touchedRef.current, ...Object.fromEntries(Object.keys(patch).map(k => [k, true])) }); merge(patch) }
  // Non enregistré : un champ saisi diffère de l'enregistrement (revenir à la valeur d'origine ne compte pas).
  const base = { ...toForm(config.fields, record), status: record.status }
  const unsaved = Object.keys(touched).some(k => f[k] !== base[k]) || perimeterId !== record.perimeterId
  useUnsavedGuard(unsaved)
  const force = forceOptions(graph, record.status, f.status, reason)
  // SOC-15 : un enregistrement terminé se modifie par un gestionnaire ; un User peut seulement
  // le rouvrir (statut), si la pratique le permet.
  const finished = !!graph && (CLOSED.includes(record.status) || (graph[record.status] ?? []).length === 0)
  const locked = finished && !isManager
  // F15, constat 38 (en partie) : les étapes suivantes en boutons, qui choisissent le statut ; les
  // champs qu'exige le statut choisi sont annoncés. Le bouton « Enregistrer » reste l'action.
  const nextSteps = (graph?.[record.status] ?? [])
    .filter(s => s !== record.status && config.statuses.some(x => x.value === s && (!x.manager || isManager)))
  const shown = config.fields.filter(x => (!x.show || x.show(record)) && applies(x, f, record))
  const needed = f.status !== record.status ? shown.filter(x => x.requiredIn?.includes(f.status) && isRequired(x, f) && !f[x.key]) : []

  // `config.keep(record)` : champs que le formulaire ne montre pas mais que la
  // modification doit renvoyer tels quels (business case d'un projet, édité dans
  // son onglet) — sans quoi l'API les effacerait.
  const save = () => config.api.update(record.id, { ...(config.keep?.(record) ?? {}), ...toPayload(config.fields, f), status: f.status,
    perimeterId: perimeterId !== record.perimeterId ? perimeterId : null }, force)
    .then(saved => {
      setTouched({})
      movedByUser.current = false
      // L'API peut ramener le statut en arrière (article retouché, changement modifié).
      setMsg({ ok: true, text: saved.status === f.status ? 'Modifications enregistrées.'
        : `Modifications enregistrées. Statut repassé à « ${saved.status} » : une nouvelle validation d'un gestionnaire est requise.` })
      onSaved()
    })
    .catch(e => setMsg({ ok: false, text: e.message }))
  // SOC-14 : la confirmation rappelle la référence et ce qui part avec la suppression.
  const askRemove = () => config.api.deletion(record.id).then(setDeleting).catch(e => setMsg({ ok: false, text: e.message }))
  const remove = () => config.api.remove(record.id).then(() => nav(config.basePath))

  return (
    <div className="card">
      <Notice msg={msg} />
      {locked && <div className="notice" role="note">
        Enregistrement {record.status.toLowerCase()} : seul un gestionnaire le modifie.
        {(graph[record.status] ?? []).length > 0 ? ' Pour le reprendre, le rouvrir (statut).' : ''}
      </div>}
      {!readOnly && !locked && nextSteps.length > 0 && (
        <div className="step-shortcuts" role="group" aria-label="Étapes suivantes">
          <span className="muted small">Passer à :</span>
          {nextSteps.map(s => (
            <button key={s} type="button" className={'btn small' + (f.status === s ? '' : ' ghost')} aria-pressed={f.status === s}
              onClick={() => edit({ status: f.status === s ? record.status : s })}>{s}</button>))}
        </div>)}
      {needed.length > 0 && <div className="notice" role="status">
        À renseigner pour « {f.status} » : {needed.map(x => x.label).join(', ')}.</div>}
      <StatusField statuses={config.statuses} current={record.status} value={f.status}
        onChange={status => edit({ status })} graph={graph} isManager={isManager} isAdmin={role === 'Admin'}
        disabled={readOnly} reason={reason} onReason={setReason} />
      {isManager && targets.some(p => p.id === record.perimeterId) &&
        <PerimeterSelect perimeters={targets} value={perimeterId} onChange={move} disabled={readOnly} />}
      {/* Un champ porteur de show(record) ne s'affiche que s'il s'applique ; sa valeur repart telle quelle. */}
      <RecordForm fields={config.fields.filter(x => !x.show || x.show(record))} form={f} onChange={edit} isManager={isManager} record={record}
        disabled={readOnly || (locked && f.status === record.status)} />
      <div style={{ display: 'flex', gap: 10 }}>
        {!readOnly && <button className="btn" onClick={save} disabled={!f.title || (force && !reason.trim()) || (locked && f.status === record.status)}>Enregistrer</button>}
        {unsaved && !readOnly && <span className="muted small" role="status" style={{ alignSelf: 'center' }}>Modifications non enregistrées.</span>}
        {role === 'Admin' && <button className="btn danger" style={{ marginLeft: 'auto' }} onClick={askRemove}>Supprimer</button>}
      </div>
      {deleting && <DeleteDialog reference={deleting.reference} title={deleting.title} impacts={deleting.impacts}
        onConfirm={remove} onClose={() => setDeleting(null)} />}
    </div>
  )
}

/**
 * Fiche d'un enregistrement : en-tête (référence, statut, badges du module),
 * puis les onglets communs, dans l'ordre de docs/reference/frontend.md
 * § Navigation cible : Informations → onglet propre à la pratique → Liens.
 *
 * - `urgent(record, reload)` : ce qui presse, rendu au-dessus du formulaire de l'onglet
 *   Informations (panne probable et suggestions du tri, propositions de la CMDB assistée,
 *   échéances légales ; chantier F15, constats 40, 49, 57, 64) ;
 * - `children(record, reload)` : complément de l'onglet Informations, sous le formulaire
 *   (action liée à l'enregistrement, ex. « Ouvrir un problème lié ») ;
 * - `tab = { label, render(record, reload) }` : l'onglet propre à la pratique
 *   (relations et impact d'un CI, accords d'un service, conflits d'un changement) ;
 *   une liste `[{ label, render }, …]` quand la pratique en a plusieurs (évaluation
 *   NIS 2 : Questionnaire, Synthèse), dans l'ordre donné.
 * - `aside(record, reload)` : colonne de contexte de l'onglet Informations (suggestions du tri,
 *   même panne, cause sous-jacente, cas similaires ; F15, constat 50).
 *
 * Fiche cible (F15, étape 6), pratique par pratique, `config.readView` : en-tête d'action
 * (étapes en boutons nommés, « ⋯ Plus »), ce qui presse sous l'en-tête, informations en lecture
 * par blocs avec « Modifier » par bloc (`config.blocks`), colonne de contexte. Sans lui, le
 * formulaire d'édition. `config.defaultTab` : libellé (ou liste de libellés, par préférence) de l'onglet propre ouvert d'abord
 * (Lecture d'un article, Questionnaire d'une évaluation, Tableau d'un projet ; constats 41, 58,
 * 60, 70).
 */
export default function RecordDetail({ config, children, tab, urgent, aside }) {
  const { id } = useParams()
  const [r, setR] = useState(null)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)
  const [chosen, setCurrent] = useState(null)
  const [notice, setNotice] = useState(null)
  const [dialog, setDialog] = useState(null)
  const [focus, setFocus] = useState(null)
  const graph = useTransitions(config.readView ? config.api.transitions : null)
  const isManager = useManagerOn(r?.perimeterId)
  const perimeters = usePerimeters()
  const load = () => config.api.get(id).then(x => { setR(x); setVersion(v => v + 1) }).catch(e => setError(e.message))
  // F15, constat 43 : les onglets communs disent ce qu'ils contiennent ; un compte manquant n'affiche rien.
  const [counts, setCounts] = useState({})
  useEffect(() => {
    if (!r || !config.linkType) return undefined
    let live = true
    const count = (fn, of) => Promise.resolve().then(fn).then(of).catch(() => undefined)
    Promise.all([
      count(() => api.links.list(config.linkType, r.id), d => d.length),
      count(() => api.comments.list(config.linkType, r.id), d => d.comments.length),
      count(() => api.attachments.list(config.linkType, r.id), d => (d.enabled ? d.items.length : undefined)),
    ]).then(([links, comments, attachments]) => { if (live) setCounts({ links, comments, attachments }) })
    return () => { live = false }
  }, [r?.id, version, chosen])
  // Une autre fiche (lien suivi depuis l'onglet Liens) s'ouvre sur son onglet par défaut.
  useEffect(() => { setCurrent(null); setNotice(null); setDialog(null); load() }, [id])
  // NAV-06 : la fiche ouverte passe en tête des récents de l'espace Pilotage.
  useEffect(() => { if (r) noteVisit({ href: `${config.basePath}/${r.id}`, reference: r.reference, title: r.title }) }, [r?.id])
  if (error) return <Notice tone="error">{error}</Notice>
  if (!r) return <p>Chargement…</p>

  const meta = [perimeters.length > 1 && `Périmètre : ${perimeterName(perimeters, r.perimeterId)}`,
    ...(config.meta?.(r) ?? [])].filter(Boolean)
  // `tab` : objet, liste, ou fonction de l'enregistrement (onglets d'un projet selon ses composants).
  const practice = tab ? [].concat(typeof tab === 'function' ? tab(r) : tab) : []
  const tabs = [['infos', 'Informations'], ...practice.map((t, i) => ['practice-' + i, t.label]),
    config.linkType && ['links', 'Liens'], config.linkType && ['comments', 'Commentaires'], config.linkType && ['attachments', 'Pièces jointes'],
    config.linkType && ['history', 'Historique']].filter(Boolean)
  // Le premier des onglets préférés que la fiche a (un projet sans tableau s'ouvre sur son backlog).
  const defaultTab = [].concat(config.defaultTab ?? []).map(l => practice.findIndex(t => t.label === l)).find(i => i >= 0)
  const current = chosen ?? (defaultTab !== undefined ? 'practice-' + defaultTab : 'infos')
  const target = !!config.readView
  // SOC-15 : un enregistrement terminé se modifie par un gestionnaire ; un User peut seulement le rouvrir.
  const finished = !!graph && (CLOSED.includes(r.status) || (graph[r.status] ?? []).length === 0)
  const editable = !(config.managerOnly && !isManager) && !(finished && !isManager)
  const changed = (saved, text, failed) => { setNotice({ ok: !failed, text }); if (!failed) load() }
  // Pour les encadrés de la fiche cible : ouvrir une étape (frise d'une déclaration), aller à un champ
  // (rubrique manquante, constat 63).
  const allowed = target ? nextSteps(config, graph, r, isManager) : []
  const ui = {
    can: s => allowed.includes(s),
    step: s => setDialog({ kind: 'step', target: s }),
    edit: key => { setCurrent('infos'); setFocus({ key, at: Date.now() }) },
  }
  const context = aside?.(r, load, ui)
  return (
    <>
      <p style={{ marginBottom: 8 }}><Link to={config.basePath}>← {config.title}</Link></p>
      <h1 className="page-title">{r.reference} — {r.title}</h1>
      <p className="page-sub">
        <StatusBadge statuses={config.statuses} status={r.status} />{' '}
        {config.badges?.(r)}{' '}
        Créé par {r.createdByDisplayName} le {dateFr(r.createdAt)}
        {meta.map(m => <React.Fragment key={m}> · {m}</React.Fragment>)}
      </p>
      {target && config.headline?.(r)}
      {target && <RecordActions config={config} record={r} graph={graph} onChanged={changed} dialog={dialog} setDialog={setDialog} />}
      {target && <Notice msg={notice} />}
      {/* F15, constat 42 : les règles de la pratique, repliées ; on les ouvre au besoin. */}
      {config.help && <details className="record-help"><summary>Règles de la pratique</summary><p>{config.help}</p></details>}
      {/* Fiche cible : ce qui presse sous l'en-tête, avant les onglets (constats 40, 49, 64). */}
      {target && urgent?.(r, load, ui)}
      {target && !editable && finished && <p className="muted small">Enregistrement {r.status.toLowerCase()} : seul un gestionnaire le modifie.</p>}

      <div className="tabs" role="tablist">
        {tabs.map(([k, l]) => (
          <button key={k} role="tab" aria-selected={current === k}
            className={current === k ? 'on' : ''} onClick={() => setCurrent(k)}>
            {l}{counts[k] > 0 && <span className="tab-badge">{counts[k]}</span>}</button>))}
      </div>

      {/* Gardé monté sur les autres onglets : la saisie en cours n'est pas perdue en changeant d'onglet. */}
      {target ? (
        <div hidden={current !== 'infos'} className={context ? 'record-layout has-aside' : 'record-layout'}>
          <div className="record-main">
            <RecordBlocks key={r.id} config={config} record={r} editable={editable} isManager={isManager} onSaved={load} focus={focus} />
            {children?.(r, load, ui)}
          </div>
          {context && <aside className="record-aside" aria-label="Contexte">{context}</aside>}
        </div>
      ) : (
        <div hidden={current !== 'infos'}>
          {urgent?.(r, load)}
          <Editor key={r.id} config={config} record={r} onSaved={load} />
          {children?.(r, load)}
          {context}
        </div>
      )}
      {practice.map((t, i) => current === 'practice-' + i && <React.Fragment key={i}>{t.render(r, load)}</React.Fragment>)}
      {current === 'links' && <LinkedItems type={config.linkType} id={r.id} hint={config.linkHint} refreshKey={version} />}
      {current === 'comments' && <Comments type={config.linkType} id={r.id} />}
      {current === 'attachments' && <Attachments type={config.linkType} id={r.id} perimeterId={r.perimeterId} />}
      {current === 'history' && <History type={config.linkType} id={r.id} labels={labelsOf(config.fields)} refreshKey={version} />}
    </>
  )
}
