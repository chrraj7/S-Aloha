import React, { useEffect, useState } from 'react'
import { noteVisit } from '../navMemory'
import { Link, useParams } from 'react-router-dom'
import { api } from '../../api'
import StatusBadge from './StatusBadge'
import LinkedItems from './LinkedItems'
import { dateFr } from '../fields'
import useTransitions from '../useTransitions'
import History, { labelsOf } from './History'
import Comments from './Comments'
import Attachments from './Attachments'
import usePerimeters, { perimeterName } from '../usePerimeters'
import Notice from './Notice'
import RecordActions, { nextSteps } from './RecordActions'
import RecordBlocks from './RecordBlocks'
import useManagerOn from '../useManagerOn'
import Tabs, { useTabs } from './Tabs'
import Loading from './Loading'

/** SOC-15 : statuts de clôture des pratiques (avec ceux sans transition sortante). */
const CLOSED = ['Clos', 'Close', 'Rejeté', 'Rejetée', 'Annulée', 'Réalisée', 'Abandonnée', 'Retiré']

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
 * Fiche cible (F15, étape 6) : en-tête d'action (étapes en boutons nommés, « ⋯ Plus »), ce qui
 * presse sous l'en-tête, informations en lecture par blocs avec « Modifier » par bloc
 * (`config.blocks`), colonne de contexte. `config.defaultTab` : libellé (ou liste de libellés,
 * par préférence) de l'onglet propre ouvert d'abord
 * (Lecture d'un article, Questionnaire d'une évaluation, Tableau d'un projet ; constats 41, 58,
 * 60, 70).
 */
export default function RecordDetail({ config, children, tab, urgent, aside }) {
  const { id } = useParams()
  const [r, setR] = useState(null)
  const [error, setError] = useState('')
  const [version, setVersion] = useState(0)
  const [chosen, setCurrent] = useState(null)
  const tabIds = useTabs()
  const [notice, setNotice] = useState(null)
  const [dialog, setDialog] = useState(null)
  const [focus, setFocus] = useState(null)
  const graph = useTransitions(config.api.transitions)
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
  if (!r) return <Loading page />

  const meta = [perimeters.length > 1 && `Périmètre : ${perimeterName(perimeters, r.perimeterId)}`,
    ...(config.meta?.(r) ?? [])].filter(Boolean)
  // `tab` : objet, liste, ou fonction de l'enregistrement (onglets d'un projet selon ses composants).
  const practice = tab ? [].concat(typeof tab === 'function' ? tab(r) : tab) : []
  const tabs = [['infos', 'Informations'], ...practice.map((t, i) => ['practice-' + i, t.label]),
    config.linkType && ['links', 'Liens'], config.linkType && ['comments', 'Commentaires'], config.linkType && ['attachments', 'Pièces jointes'],
    config.linkType && ['history', 'Historique']].filter(Boolean)
  // Un onglet de la pratique dit son compte par la même pastille que les onglets communs (`count`).
  const tabCounts = { ...counts, ...Object.fromEntries(practice.map((t, i) => ['practice-' + i, t.count])) }
  // Le premier des onglets préférés que la fiche a (un projet sans tableau s'ouvre sur son backlog).
  const defaultTab = [].concat(config.defaultTab ?? []).map(l => practice.findIndex(t => t.label === l)).find(i => i >= 0)
  const current = chosen ?? (defaultTab !== undefined ? 'practice-' + defaultTab : 'infos')
  // SOC-15 : un enregistrement terminé se modifie par un gestionnaire ; un User peut seulement le rouvrir.
  const finished = !!graph && (CLOSED.includes(r.status) || (graph[r.status] ?? []).length === 0)
  const editable = !(config.managerOnly && !isManager) && !(finished && !isManager)
  const changed = (saved, text, failed) => { setNotice({ ok: !failed, text }); if (!failed) load() }
  // Pour les encadrés de la fiche cible : ouvrir une étape (frise d'une déclaration), aller à un champ
  // (rubrique manquante, constat 63).
  const allowed = nextSteps(config, graph, r, isManager)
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
        {/* F15, constat 59 : chaque élément de l'en-tête reste d'un seul tenant (jamais coupé dans une date). */}
        <span className="meta-item">Créé par {r.createdByDisplayName} le {dateFr(r.createdAt)}</span>
        {meta.map(m => <React.Fragment key={m}> · <span className="meta-item">{m}</span></React.Fragment>)}
      </p>
      {config.headline?.(r)}
      <RecordActions config={config} record={r} graph={graph} onChanged={changed} dialog={dialog} setDialog={setDialog} />
      <Notice msg={notice} />
      {/* F15, constat 42 : les règles de la pratique, repliées ; on les ouvre au besoin. */}
      {config.help && <details className="record-help"><summary>Règles de la pratique</summary><p>{config.help}</p></details>}
      {/* Fiche cible : ce qui presse sous l'en-tête, avant les onglets (constats 40, 49, 64). */}
      {urgent?.(r, load, ui)}
      {!editable && finished && <p className="muted small">Enregistrement {r.status.toLowerCase()} : seul un gestionnaire le modifie.</p>}

      {/* Constat 90 : motif ARIA « Tabs » (panneaux reliés, flèches du clavier). */}
      <Tabs ids={tabIds} label="Onglets de la fiche" current={current} onSelect={setCurrent}
        tabs={tabs.map(([k, l]) => ({ id: k, label: l,
          // L'espace sépare le libellé du compte dans le nom lu : « Liens 6 », pas « Liens6 ».
          content: <>{l}{tabCounts[k] > 0 && <>{' '}<span className="tab-badge">{tabCounts[k]}</span></>}</> }))} />

      {/* Gardé monté sur les autres onglets : un bloc en cours de saisie n'est pas perdu en changeant d'onglet. */}
      <div {...tabIds.panel('infos')} hidden={current !== 'infos'} className={context ? 'record-layout has-aside' : 'record-layout'}>
        <div className="record-main">
          <RecordBlocks key={r.id} config={config} record={r} editable={editable} isManager={isManager} onSaved={load} focus={focus} />
          {children?.(r, load, ui)}
        </div>
        {context && <aside className="record-aside" aria-label="Contexte">{context}</aside>}
      </div>
      {practice.map((t, i) => current === 'practice-' + i && <div key={i} {...tabIds.panel(current)}>{t.render(r, load)}</div>)}
      {current === 'links' && <div {...tabIds.panel(current)}><LinkedItems type={config.linkType} id={r.id} hint={config.linkHint} refreshKey={version} /></div>}
      {current === 'comments' && <div {...tabIds.panel(current)}><Comments type={config.linkType} id={r.id} /></div>}
      {current === 'attachments' && <div {...tabIds.panel(current)}><Attachments type={config.linkType} id={r.id} perimeterId={r.perimeterId} /></div>}
      {current === 'history' && <div {...tabIds.panel(current)}><History type={config.linkType} id={r.id} labels={labelsOf(config.fields)} refreshKey={version} /></div>}
    </>
  )
}
