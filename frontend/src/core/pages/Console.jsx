import React, { useEffect, useRef, useState } from 'react'
import { Link, useLocation, useNavigate } from 'react-router-dom'
import usePerimeters from '../usePerimeters'
import { api, getUser } from '../../api'
import { refreshFeatures, useFeatures } from '../features'
import { ITEM_TYPES, hrefOf } from '../itemTypes'
import Loading from '../components/Loading'
import { shortDateFr, weekdayFr, calendarShortFr } from '../fields'
import StatusBadge from '../components/StatusBadge'
import DataTable from '../components/DataTable'

// F15, constat 2 : lignes demandées par liste ; le total vient à part (`totals`).
const LIMIT = 5

const ROLE = {
  User: { label: 'Utilisateur', intro: 'Vos actions et les dossiers dont vous êtes responsable, du plus urgent au moins urgent.' },
  Manager: { label: 'Gestionnaire', intro: 'Ce qui est urgent, ce qui attend votre décision, puis ce qu’il faut relancer.' },
  Admin: { label: 'Administrateur', intro: 'Ce qui est urgent, ce qui attend votre décision, puis ce qu’il faut relancer.' },
}

const Chevron = () => (
  <svg className="row-chevron" width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor"
    strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden><path d="M9 6l6 6-6 6" /></svg>
)
const Check = () => (
  <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2"
    strokeLinecap="round" strokeLinejoin="round" aria-hidden><path d="M5 12.5l4.5 4.5L19 7.5" /></svg>
)

/**
 * Une liste du tableau de bord : titre, aide, lignes compactes cliquables. Masquée si vide — la
 * console ne montre que ce qui demande quelque chose. F15, constat 2 : la console demande cinq
 * lignes par liste ; `total` est le nombre réel, et « Voir les N » charge les listes entières.
 * #823 (option B) : entière, une liste s'arrête à 1 000 lignes côté serveur ; `onMore` vaut alors `null`
 * et la liste le dit (« Les 1 000 premières sur N »). Sans `onMore` (non défini), rien ne s'affiche.
 */
function List({ title, hint, tone, rows, render, onRow, total, onMore, pill }) {
  const n = total ?? rows.length
  if (n === 0) return null
  return (
    <section className={'c-list tone-' + tone}>
      <header>
        <h3>{title} <span className="c-count">{n}</span>{pill}</h3>
        {hint && <p>{hint}</p>}
      </header>
      <ul>
        {rows.map(r => (
          <li key={(r.type ?? '') + r.id}>
            <button type="button" onClick={() => onRow(r)}>
              {render(r)}
              <Chevron />
            </button>
          </li>
        ))}
      </ul>
      {n > rows.length && onMore && (
        <button type="button" className="c-more" onClick={onMore}>Voir les {n} →</button>)}
      {n > rows.length && onMore === null && (
        <p className="c-more c-capped">Les {count(rows.length)} premières sur {count(n)} : la suite se lit dans le registre.</p>)}
    </section>
  )
}

const count = n => n.toLocaleString('fr-FR')

/** Pastille d'un bloc qu'une fonctionnalité assistée alimente. */
const Assisted = () => <span className="c-pill" title="Fonctionnalité assistée">Assisté</span>

/** Contenu d'une ligne : référence, titre, puis métadonnées alignées à droite. */
const Row = ({ reference, title, meta }) => (
  <>
    <span className="row-ref">{reference}</span>
    <span className="row-title" title={typeof title === 'string' ? title : undefined}>{title}</span>
    <span className="row-meta">{meta}</span>
  </>
)

const Roles = ({ roles }) => roles.map(x => <span key={x} className={'badge ' + x}>{x}</span>)

/** Groupe de la console (Urgent, Décisions…) : n'apparaît que s'il a du contenu. */
function Group({ id, title, total, children }) {
  if (total === 0) return null
  return (
    <section className="c-group" id={id} aria-labelledby={id + '-t'}>
      <h2 id={id + '-t'}>{title}</h2>
      {children}
    </section>
  )
}

/** Console orientée action : ce qui requiert une intervention d'abord, le suivi ensuite. */
export default function Console() {
  const [c, setC] = useState(null)
  const [error, setError] = useState('')
  const [perimeter, setPerimeter] = useState('')
  // F15, constat 2 : cinq lignes par liste ; « Voir les N » charge les listes entières.
  const [whole, setWhole] = useState(false)
  // Relances : le motif dont la liste est dépliée sous le tableau.
  const [motif, setMotif] = useState(null)
  const perimeters = usePerimeters()
  const features = useFeatures()
  const nav = useNavigate()
  // Constat C3 : la tuile choisie s'inscrit dans l'adresse (#decisions) ; au retour d'une fiche,
  // la console rouvre sur ce groupe, une fois les listes arrivées (une seule fois par visite).
  const { hash } = useLocation()
  const restored = useRef(false)
  useEffect(() => {
    if (!c || restored.current) return
    restored.current = true
    if (hash) document.getElementById(decodeURIComponent(hash.slice(1)))?.scrollIntoView?.()
  }, [c, hash])
  // PER-09 : la console couvre mes périmètres ; avec plusieurs, on peut n'en regarder qu'un.
  useEffect(() => { api.console.get(perimeter, whole ? undefined : LIMIT).then(setC).catch(e => setError(e.message)) }, [perimeter, whole])
  // OPT-04 : l'ouverture de la console relit les fonctionnalités activées.
  useEffect(() => { refreshFeatures(true) }, [])
  if (error) return <div className="error" role="alert">{error}</div>
  if (!c) return <Loading />

  // Constat 6 : la date se calcule à l'affichage (un onglet ouvert la veille affiche aujourd'hui).
  const today = weekdayFr(new Date())
  const goP = r => nav('/problems/' + (r.problem ? r.problem.id : r.id))
  const goItem = r => nav(hrefOf(r.type, r.id))
  const m = c.management
  const role = ROLE[c.role] ?? ROLE.User
  const firstName = (getUser()?.displayName || '').split(' ')[0]
  // #823 : la console déjà entière ne se recharge plus ; une liste coupée à 1 000 lignes le dit.
  const more = whole ? null : () => setWhole(true)
  // Total réel d'une liste (`totals` quand la console est plafonnée), sinon sa longueur.
  const T = (k, rows) => c.totals?.[k] ?? rows?.length ?? 0
  const L = k => T(k, m?.[k])
  const P = k => T(k, c[k])

  const myOverdue = c.myActions.filter(a => a.overdue)
  const myTodo = c.myActions.filter(a => !a.overdue)
  const overdueN = c.totals?.myActionsOverdue ?? myOverdue.length
  const todoN = c.totals?.myActionsOpen ?? myTodo.length
  // CFG-40 : actifs découverts en attente de décision, regroupés par vue du sas.
  const st = m?.staging
  const staging = !st ? [] : [
    st.conflicts > 0 && { id: 'conflict', reference: 'Sas de staging', title: `${st.conflicts} actif(s) en conflit à arbitrer`, href: '/configuration/staging?view=conflict' },
    st.toReconcile > 0 && { id: 'open', reference: 'Sas de staging', title: `${st.toReconcile} actif(s) découvert(s) à rapprocher`,
      meta: st.unknown > 0 ? `dont ${st.unknown} inconnu(s)` : null, href: '/configuration/staging' },
  ].filter(Boolean)
  // Constat C12 : le sas compte ses actifs (une décision par actif), comme le compteur du menu
  // (NAV-04), et non ses vues.
  const stagingN = st ? st.toReconcile + st.conflicts : 0
  // CMA-03 : propositions de la CMDB assistée, par tâche (la fonctionnalité activée).
  const cmdb = m?.assistedCmdb
  const cmdbRows = cmdb ? [{ id: 'cmdb', reference: 'CMDB assistée', title: cmdb.tasks.map(t => `${t.label} ${t.count}`).join(' · ') }] : []

  // Les quatre temps de la console, dans l'ordre où l'on doit les traiter.
  const urgent = overdueN + L('probableOutages') + L('hostKeyChanges') + L('majorIncidents') + P('mySlaIncidents') + L('slaIncidents') + L('regulatory') + L('continuityUrgent')
  const decide = L('decisions') + L('toQualify') + stagingN + (cmdb?.total ?? 0)
  // NIS-23 : exigences du référentiel NIS 2 sans texte (Admin).
  const referential = m?.referentialWithoutText > 0
    ? [{ id: 'nis2', reference: 'Référentiel NIS 2', title: `${m.referentialWithoutText} exigence(s) encore sans texte : importer le texte de l’ANSSI`, href: '/settings/nis2' }] : []
  const work = todoN + P('myAssignments') + P('myProjectAlerts') + P('myChangeFollowUps') + P('myIncidentFollowUps') + P('myUnhelpfulArticles') + P('myFollowUpChecks') + P('myCisToVerify') + P('myRestorationTestsDue') + P('myContinuity')
  const follow = P('myProblems') + L('inAnalysisNoRootCause')

  const itemRow = r => <Row reference={r.reference}
    title={r.title}
    meta={<><span className="row-kind">{ITEM_TYPES[r.type]?.label ?? r.type}</span><span className="row-status">{r.status}</span></>} />

  // Constat 3 : les relances de l'équipe tiennent en un tableau, une ligne par motif ; une ligne
  // déplie sa liste dessous. Un motif sans élément n'a pas de ligne.
  const motifs = !m ? [] : [
    { k: 'overdueActions', title: 'Actions en retard, toutes équipes', hint: 'À relancer auprès des responsables (R).', onRow: goP,
      ref: r => r.problem.reference,
      render: r => <Row reference={r.problem.reference} title={r.title}
        meta={<><span className="row-who">{r.responsibles.join(', ') || '—'}</span><span className="row-date is-late">{calendarShortFr(r.dueDate)}</span></>} /> },
    { k: 'knownErrorsNoAction', title: 'Erreurs connues sans action corrective', hint: 'Une erreur connue doit porter au moins une action planifiée.', onRow: goP,
      render: r => <Row reference={r.reference} title={r.title} meta={<span className={'badge ' + r.priority}>{r.priority}</span>} /> },
    { k: 'reviewsDue', title: 'Revues échues', hint: 'Articles publiés et SLA en vigueur dont la date de revue est passée, évaluations à renouveler.' },
    // SLM-24
    { k: 'expiringAgreements', title: 'SLA expirant', hint: 'SLA en vigueur dont la fin de validité tombe dans les 30 jours : le renouveler ou le laisser expirer.' },
    // REQ-30
    { k: 'overdueRequests', title: 'Demandes en retard', hint: 'Échéance dépassée : relancer le responsable.' },
    // CSI-21
    { k: 'overdueImprovements', title: 'Améliorations en retard', hint: 'En cours, échéance dépassée : relancer le porteur, ou revoir l’échéance.' },
    // PRJ-34
    { k: 'projectAlerts', title: 'Projets à relancer', hint: 'Hors tolérance (délai, coût, fin prévue) ou jalons en retard.' },
    // NIS-23
    { k: 'referential', rows: referential, title: 'Référentiel NIS 2 incomplet', hint: 'Les évaluations portent sur des exigences dont le texte n’a pas été importé.',
      onRow: r => nav(r.href), render: r => <Row reference={r.reference} title={r.title} /> },
    // CHG-30, CHG-31
    { k: 'changeFollowUps', title: 'Changements à relancer', hint: 'Fin planifiée passée sans mise en œuvre, ou mis en œuvre depuis plus de 2 jours ouvrés sans clôture.' },
    // KB-13
    { k: 'unhelpfulArticles', title: 'Articles jugés peu utiles', hint: 'Trois « pas utile » de plus que d’« utile » : faire revoir l’article par son responsable.' },
    // PRB-32
    { k: 'idleProblems', title: 'Problèmes sans activité', hint: 'Ni analyse, ni action, ni modification depuis 30 jours : relancer le gestionnaire du problème, ou le clore.' },
    // INC-26
    { k: 'incidentFollowUps', title: 'Incidents en attente prolongée', hint: 'En attente depuis plus de 5 jours ouvrés : relancer l’utilisateur, le fournisseur ou le changement attendu.' },
    // CFG-62
    { k: 'agentsToFollow', title: 'Agents d’inventaire à suivre', hint: 'Silencieux depuis plus de 30 jours, ou d’une version antérieure à celle de Tafarina : vérifier le poste, ou révoquer l’agent.',
      render: r => <Row reference={r.reference} title={r.title} meta={r.status && <span className="row-status">{r.status}</span>} /> },
    // CFG-15
    { k: 'cisToVerify', title: 'CI à vérifier', hint: 'CI en service dont la fiche n’a pas été vérifiée depuis 12 mois : relancer le propriétaire, ou la vérifier.' },
    // CAR-17
    { k: 'restorationTestsDue', title: 'Tests de restauration à refaire', hint: 'CI dont un service dépend, sans test de restauration réussi depuis 12 mois : relancer le propriétaire.' },
    // SCM-21, SCM-22, SCM-37
    { k: 'continuityFollowUps', title: 'Continuité à relancer', hint: 'Services sans Reprise depuis 12 mois, périmètres sans exercice de crise, exercices et retours d’expérience en retard, preuves à confirmer.',
      render: r => <Row reference={r.reference} title={r.title} meta={<span className="row-status">{r.status}</span>} /> },
  ].map(x => ({ onRow: goItem, render: itemRow, ref: r => r.reference, ...x, rows: x.rows ?? m[x.k] ?? [] }))
    .map(x => ({ ...x, n: x.k === 'referential' ? x.rows.length : L(x.k) }))
    .filter(x => x.n > 0)
  const chase = motifs.reduce((sum, x) => sum + x.n, 0)
  const open = motifs.find(x => x.k === motif)

  const tiles = [
    // Constat C13 : l'Utilisateur ne voit ni pannes ni incidents majeurs, seulement ses retards et ses SLA en risque.
    { id: 'urgent', label: 'Urgent', caption: m ? 'Retards, pannes et incidents majeurs' : 'Mes retards et SLA en risque', n: urgent, tone: 'red' },
    m && { id: 'decisions', label: 'Décisions', caption: 'À autoriser, approuver, qualifier, rapprocher, décider', n: decide, tone: 'blue' },
    m && { id: 'relances', label: 'Relances', caption: motifs.length > 1 ? `${motifs.length} motifs` : 'Retards d’équipe, revues échues', n: chase, tone: 'amber' },
    { id: 'travail', label: 'Mon travail', caption: 'Actions et dossiers en cours', n: work, tone: 'emerald' },
  ].filter(Boolean)

  const triage = features.has('assisted-ticket-triage')
  const mcp = features.has('mcp-server')

  return (
    <>
      <header className="c-head">
        <p className="c-eyebrow">{today} · Console {role.label.toLowerCase()}</p>
        <h1 className="page-title" data-title="Ma console">{firstName ? `Bonjour, ${firstName}` : 'Ma console'}</h1>
        <p className="page-sub">{role.intro}</p>
        {perimeters.length > 1 && (
          <label className="c-perimeter">Périmètre{' '}
            <select value={perimeter} onChange={e => setPerimeter(e.target.value)}>
              <option value="">Tous mes périmètres</option>
              {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>
          </label>)}
      </header>

      <nav className="c-tiles" aria-label="Synthèse">
        {tiles.map(t => {
          const body = <><span className="c-tile-n">{t.n}</span><span className="c-tile-l">{t.label}</span><span className="c-tile-c">{t.caption}</span></>
          // Constat C4 : à zéro, la page n'a pas de groupe où mener ; la tuile reste un résumé lisible,
          // pas un lien inerte, désactivé, dans l'ordre de tabulation.
          if (t.n === 0) return <div key={t.id} className={'c-tile tone-' + t.tone + ' is-zero'}>{body}</div>
          return (
            <a key={t.id} href={'#' + t.id} className={'c-tile tone-' + t.tone}
              onClick={e => {
                e.preventDefault()
                nav({ hash: '#' + t.id }, { replace: true })
                document.getElementById(t.id)?.scrollIntoView?.({ behavior: 'smooth' })
              }}>
              {body}
            </a>)
        })}
      </nav>
      {/* Audit de design, A31 : le groupe « À suivre » est en bas de page, sans tuile ; ce lien y mène. */}
      {follow > 0 && (
        <p className="c-also">
          <a href="#suivi" onClick={e => {
            e.preventDefault()
            nav({ hash: '#suivi' }, { replace: true })
            document.getElementById('suivi')?.scrollIntoView?.({ behavior: 'smooth' })
          }}>À suivre ({follow})</a>
        </p>)}

      {/* Constat 5 : une console vide propose les gestes de départ. */}
      {urgent + decide + chase + work === 0 && (
        <div className="c-clear">
          <div className="c-clear-row">
            <span className="c-clear-icon"><Check /></span>
            <div>
              <b>Tout est à jour</b>
              <p>Aucune intervention ne vous est demandée pour le moment. Pour commencer :</p>
            </div>
          </div>
          <div className="c-start">
            <Link className="c-start-card" to="/incidents?nouveau=1"><b>Déclarer un incident {triage && <Assisted />}</b>
              <span>{triage ? 'Catégorie, service et groupe suggérés d’après les incidents résolus.' : 'Une panne, un service dégradé, un poste qui ne répond plus.'}</span></Link>
            <Link className="c-start-card" to="/requests/catalog"><b>Faire une demande</b><span>Depuis le catalogue : accès, matériel, logiciel.</span></Link>
            <Link className="c-start-card" to="/knowledge"><b>Chercher une solution</b><span>Articles, erreurs connues, incidents résolus.</span></Link>
            {mcp && <Link className="c-start-card" to="/preferences/tokens"><b>Interroger depuis votre assistant <Assisted /></b>
              <span>Créer un jeton d’accès pour le serveur MCP, en lecture seule.</span></Link>}
          </div>
        </div>
      )}

      <Group id="urgent" title="Urgent" total={urgent}>
        <List title="Mes actions en retard" tone="red" rows={myOverdue} total={overdueN} onMore={more} onRow={goP}
          hint="Échéance dépassée : à traiter ou à replanifier."
          render={r => <Row reference={r.problem.reference} title={r.title}
            meta={<><Roles roles={r.myRoles} /><span className="row-date is-late">{calendarShortFr(r.dueDate)}</span></>} />} />
        {/* TRI-07, constat 1 : pannes probables du tri assisté ; une ligne mène au parent proposé. */}
        {m && <List title="Pannes probables" tone="red" rows={m.probableOutages ?? []} total={L('probableOutages')} onMore={more} onRow={goItem}
          pill={<Assisted />} hint="Plusieurs incidents ouverts semblent liés : rattacher les enfants au parent, déclarer l’incident majeur si besoin."
          render={r => <Row reference={r.reference} title={r.title} meta={<span className="row-status">{r.status}</span>} />} />}
        {/* INC-24 : SLA en risque (moins de 25 % du délai) ou dépassé. */}
        <List title="Mes incidents : SLA en risque ou dépassé" tone="red" rows={c.mySlaIncidents ?? []} total={P('mySlaIncidents')} onMore={more} onRow={goItem}
          hint="Échéance de résolution proche ou passée : à traiter en priorité." render={itemRow} />
        {m && <List title="Incidents : SLA en risque ou dépassé" tone="red" rows={m.slaIncidents ?? []} total={L('slaIncidents')} onMore={more} onRow={goItem}
          hint="Périmètres que vous gérez : relancer le responsable, escalader." render={itemRow} />}
        {m && <List title="Incidents majeurs en cours" tone="red" rows={m.majorIncidents} total={L('majorIncidents')} onMore={more} onRow={goItem}
          hint="Coordonner le rétablissement et la communication." render={itemRow} />}
        {/* CFG-53, constat 75 : un signal de sécurité, pas un réglage ; l'Admin vérifie l'empreinte puis accepte. */}
        {m && <List title="Clés d’hôte et certificats changés" tone="red" rows={m.hostKeyChanges ?? []} total={L('hostKeyChanges')} onMore={more} onRow={goItem}
          hint="La découverte refuse la connexion : interception possible. Vérifier l’empreinte sur l’équipement avant de l’accepter."
          render={r => <Row reference={r.reference} title={r.title} meta={<span className="row-status">{r.status}</span>} />} />}
        {/* SCM-25, SCM-34 : activations réelles en cours, opérations dont un service est en risque ou a dépassé son RTO cible. */}
        {m && <List title="Continuité : opérations en cours" tone="red" rows={m.continuityUrgent ?? []} total={L('continuityUrgent')} onMore={more} onRow={goItem}
          hint="Activation réelle, ou service en risque ou au-delà de son RTO cible : ouvrir la conduite."
          render={r => <Row reference={r.reference} title={r.title} meta={<span className="row-status">{r.status}</span>} />} />}
        {/* INC-41, DRG-11 : incidents de sécurité à qualifier, échéances légales proches ou dépassées. */}
        {m && <List title="Déclarations réglementaires" tone="red" rows={m.regulatory ?? []} total={L('regulatory')} onMore={more} onRow={goItem}
          hint="Qualifier les incidents de sécurité ; envoyer l’alerte ou la notification avant l’échéance légale." render={itemRow} />}
      </Group>

      {m && <Group id="decisions" title="Décisions" total={decide}>
        <List title="En attente de votre décision" tone="blue" rows={m.decisions} total={L('decisions')} onMore={more} onRow={goItem}
          hint="Changements à autoriser, demandes à approuver, améliorations à valider." render={itemRow} />
        {/* CMA-03, constat 1 : propositions de la CMDB assistée, par tâche. */}
        <List title="CMDB assistée : propositions à décider" tone="blue" rows={cmdbRows} total={cmdb?.total ?? 0} onRow={() => nav('/configuration/assisted')}
          pill={<Assisted />} hint="Rien n’est appliqué sans vous : appliquer, corriger ou rejeter."
          render={r => <Row reference={r.reference} title={r.title} />} />
        <List title="Découverte : actifs à traiter" tone="blue" rows={staging} total={stagingN} onRow={r => nav(r.href)}
          hint="Rapprocher d’un CI, créer le CI ou ignorer : rien n’entre dans la CMDB sans votre décision."
          render={r => <Row reference={r.reference} title={r.title} meta={r.meta && <span className="row-status">{r.meta}</span>} />} />
        <List title="Problèmes à qualifier" tone="blue" rows={m.toQualify} total={L('toQualify')} onMore={more} onRow={goP}
          hint="Nouveaux problèmes : impact, urgence et catégorie à confirmer."
          render={r => <Row reference={r.reference} title={r.title}
            meta={<><span className={'badge ' + r.priority}>{r.priority}</span><span className="row-who">{r.createdByDisplayName}</span><span className="row-date">{shortDateFr(r.createdAt)}</span></>} />} />
      </Group>}

      {m && <Group id="relances" title="Relances" total={chase}>
        <DataTable wrap="c-table" caption="Relances, une ligne par motif" rows={motifs} rowKey={x => x.k}
          rowClass={x => (motif === x.k ? 'is-open' : undefined)} columns={[
            { h: 'Motif', rowHeader: true, cell: 'title', v: x => x.title },
            { h: 'Nombre', className: 'c-num', v: x => x.n },
            { h: 'Les plus anciens', className: 'row-ref', cell: 'wide', v: x => x.rows.slice(0, 3).map(x.ref).join(' · ') },
            { h: 'Détail', hidden: true, cell: 'actions', v: x => (
              <button type="button" className="btn ghost small" aria-expanded={motif === x.k}
                onClick={() => { if (x.n > x.rows.length) more?.(); setMotif(motif === x.k ? null : x.k) }}>
                {motif === x.k ? 'Replier' : `Voir les ${x.n}`}</button>) },
          ]} />
        {open && <List title={open.title} tone="amber" rows={open.rows} total={open.n} onMore={more} onRow={open.onRow}
          hint={open.hint} render={open.render} />}
      </Group>}

      <Group id="travail" title="Mon travail" total={work}>
        <List title="Mes actions en cours" tone="emerald" rows={myTodo} total={todoN} onMore={more} onRow={goP}
          render={r => <Row reference={r.problem.reference} title={r.title}
            meta={<><Roles roles={r.myRoles} /><span className="row-status">{r.status}</span>{r.dueDate && <span className="row-date">{calendarShortFr(r.dueDate)}</span>}</>} />} />
        <List title="Mes dossiers ouverts" tone="emerald" rows={c.myAssignments} total={P('myAssignments')} onMore={more} onRow={goItem}
          hint="Incidents, demandes, changements, améliorations et projets dont vous êtes responsable." render={itemRow} />
        {/* SCM-17, SCM-21, SCM-22, SCM-37 : mes étapes d'une opération en cours, mes exercices, mes services, mes durées à revoir. */}
        <List title="Continuité : ce qui me revient" tone="emerald" rows={c.myContinuity ?? []} total={P('myContinuity')} onMore={more} onRow={goItem}
          hint="Étapes d’une opération en cours, exercices à préparer ou en retard, services à exercer, preuves à confirmer, durées à revoir."
          render={r => <Row reference={r.reference} title={r.title} meta={<span className="row-status">{r.status}</span>} />} />
        {/* Constat 3 : les relances personnelles, sous un intertitre, au ton du groupe. */}
        {P('myProjectAlerts') + P('myChangeFollowUps') + P('myIncidentFollowUps') + P('myUnhelpfulArticles') + P('myFollowUpChecks') + P('myCisToVerify') + P('myRestorationTestsDue') > 0 &&
          <h3 className="c-subhead">À relancer moi-même</h3>}
        {/* PRJ-34 : relances du chef de projet. */}
        <List title="Mes projets à relancer" tone="emerald" rows={c.myProjectAlerts ?? []} total={P('myProjectAlerts')} onMore={more} onRow={goItem}
          hint="Vos projets hors tolérance ou à jalons en retard." render={itemRow} />
        {/* CHG-30, CHG-31 : relances du responsable d'un changement. */}
        <List title="Mes changements à relancer" tone="emerald" rows={c.myChangeFollowUps ?? []} total={P('myChangeFollowUps')} onMore={more} onRow={goItem}
          hint="Mettre en œuvre ou replanifier ; renseigner le résultat et clore." render={itemRow} />
        {/* INC-26 */}
        <List title="Mes incidents en attente prolongée" tone="emerald" rows={c.myIncidentFollowUps ?? []} total={P('myIncidentFollowUps')} onMore={more} onRow={goItem}
          hint="En attente depuis plus de 5 jours ouvrés : relancer, ou reprendre l’incident." render={itemRow} />
        {/* KB-13 */}
        <List title="Mes articles jugés peu utiles" tone="emerald" rows={c.myUnhelpfulArticles ?? []} total={P('myUnhelpfulArticles')} onMore={more} onRow={goItem}
          hint="Les lecteurs ne s’y retrouvent pas : revoir le contenu." render={itemRow} />
        {/* CSI-15 */}
        <List title="Contrôles de durabilité" tone="emerald" rows={c.myFollowUpChecks ?? []} total={P('myFollowUpChecks')} onMore={more} onRow={goItem}
          hint="Le résultat de l’amélioration tient-il ? Confirmer, ou ouvrir une nouvelle amélioration." render={itemRow} />
        {/* CFG-15 */}
        <List title="Mes CI à vérifier" tone="emerald" rows={c.myCisToVerify ?? []} total={P('myCisToVerify')} onMore={more} onRow={goItem}
          hint="Fiche non vérifiée depuis 12 mois : la relire, la corriger si besoin, puis attester qu’elle est exacte." render={itemRow} />
        {/* CAR-17 */}
        <List title="Mes tests de restauration à refaire" tone="emerald" rows={c.myRestorationTestsDue ?? []} total={P('myRestorationTestsDue')} onMore={more} onRow={goItem}
          hint="Un service dépend de ces CI : restaurer pour vérifier, puis enregistrer le test (onglet Reconstruction)." render={itemRow} />
      </Group>

      <Group id="suivi" title="À suivre" total={follow}>
        <div className="c-follow">
          <List title="Mes problèmes déclarés" tone="neutral" rows={c.myProblems} total={P('myProblems')} onMore={more} onRow={goP}
            render={r => <Row reference={r.reference} title={r.title}
              meta={<StatusBadge status={r.status} />} />} />
          {m && <List title="Analyses sans cause racine" tone="neutral" rows={m.inAnalysisNoRootCause} total={L('inAnalysisNoRootCause')} onMore={more} onRow={goP}
            render={r => <Row reference={r.reference} title={r.title}
              meta={<span className="row-who">{r.analysesCount} analyse{r.analysesCount > 1 ? 's' : ''}</span>} />} />}
        </div>
      </Group>

      <p className="c-foot">Indicateurs et volumétrie : <Link to="/reports">Reporting</Link></p>
    </>
  )
}
