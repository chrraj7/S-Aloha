import React, { useEffect, useId, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import RecordForm, { toForm, toPayload, applies } from './RecordForm'
import StatusBadge from './StatusBadge'
import PerimeterSelect from './PerimeterSelect'
import usePerimeters from '../usePerimeters'
import useManagesPerimeter from '../useManagesPerimeter'
import TypingSuggestions from './TypingSuggestions'
import DataTable from './DataTable'
import Pager from './Pager'
import EmptyState from './EmptyState'
import { confirmLeave, useUnsavedGuard } from '../unsavedGuard'

/** Formulaire de création : champs de la configuration, statut initial si le module le permet. */
function NewRecord({ config, onCreated, initial }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const [f, setF] = useState(() => ({ ...toForm(config.fields), status: '', ...initial }))
  const [perimeterId, setPerimeterId] = useState(null)
  const [error, setError] = useState('')
  // #942 : une saisie commencée est gardée jusqu'à l'enregistrement (lien, palette, onglet,
  // « ← Retour au registre ») ; les valeurs proposées par l'API ne comptent pas comme saisie.
  const [started, setStarted] = useState(false)
  useUnsavedGuard(started)
  const perimeters = usePerimeters()
  const merge = patch => { setStarted(true); setF(prev => ({ ...prev, ...patch })) }
  // `createDefaults()` : valeurs proposées par l'API (calendrier ouvré de l'organisation pour un
  // nouveau service, ORG-16) ; elles ne remplacent ni une saisie ni une valeur reçue dans l'adresse.
  useEffect(() => {
    let live = true
    Promise.resolve().then(() => config.createDefaults?.()).then(d => {
      if (live && d) setF(prev => ({ ...prev, ...Object.fromEntries(Object.entries(d).filter(([k, v]) => v != null && v !== '' && (prev[k] ?? '') === '')) }))
    }).catch(e => { if (live) setError(e?.message || 'Valeurs par défaut indisponibles.') })
    return () => { live = false }
  }, [])   // eslint-disable-line react-hooks/exhaustive-deps
  // `createOptions(form)` : en-têtes propres à la pratique (suggestions du tri appliquées, TRI-09) ;
  // `afterCreate(record, form)` : suite propre à la pratique (rattacher l'incident à son parent, F15 3c).
  const submit = () => config.api.create({ ...toPayload(config.fields, f), status: f.status || null, perimeterId }, config.createOptions?.(f))
    .then(async r => { await config.afterCreate?.(r, f); onCreated(r) }).catch(e => setError(e.message))
  // F15, constat 16 : le bouton dit ce qui manque au lieu de rester grisé sans explication.
  const missing = [
    ...(perimeters.length > 1 && !perimeterId ? ['Périmètre'] : []),
    ...config.fields.filter(fd => fd.required && fd.create !== false && fd.type !== 'checkbox' && applies(fd, f) && !f[fd.key]).map(fd => fd.label),
  ]
  // PER-04 : avec plusieurs périmètres, le choix est obligatoire.
  const side = config.suggestOnTyping || config.createExtras
  const form = (
    <>
      <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={id => { setStarted(true); setPerimeterId(id) }} required />
      {config.statusAtCreation && (
        <div className="field field-status"><label htmlFor={fid + '-1'}>Statut</label>
          <select id={fid + '-1'} value={f.status} onChange={e => merge({ status: e.target.value })}>
            <option value="">{config.statusAtCreation}</option>
            {config.statuses.map(s => <option key={s.value}>{s.value}</option>)}
          </select></div>
      )}
      <RecordForm fields={config.fields} form={f} onChange={merge} creating />
      <div className="new-record-actions">
        <button className="btn" onClick={submit} disabled={missing.length > 0}>Enregistrer</button>
        {missing.length > 0 && <span className="muted small" role="status">À renseigner : {missing.join(', ')}.</span>}
        {f._parent && <span className="small" role="status">Sera rattaché à {f._parent}.</span>}
      </div>
    </>
  )
  return (
    <div className="card new-record gap-below-lg">
      <h2 className="card-title">{config.createTitle}</h2>
      {error && <div className="error" role="alert">{error}</div>}
      {side ? (
        // F15, constat 51 : suggestions du tri en face des champs qu'elles remplissent, puis les cas
        // similaires, parfois longs (ils repoussaient les suggestions sous les champs).
        <div className="new-record-grid">
          <div>{form}</div>
          <aside aria-label="Aide à la saisie">
            {config.createExtras?.({ form: f, merge })}
            {config.suggestOnTyping && <TypingSuggestions text={f.title} />}
          </aside>
        </div>
      ) : form}
    </div>
  )
}

const SIZE = 25

/**
 * Registre d'un processus : recherche, filtre de statut (et filtre propre au module), « mes
 * éléments », création, tableau des enregistrements. F15, étape 3b : filtres, recherche et page
 * vivent dans l'adresse (une vue se partage, le retour depuis une fiche la retrouve, les vues
 * prédéfinies du panneau s'y lisent) ; les lignes sont de vrais liens ; 25 lignes par page avec le
 * total ; un squelette pendant le chargement.
 */
/** `intro` : contenu placé sous le titre de la page (ex. « Chercher d'abord » des connaissances). */
export default function RecordList({ config, intro }) {
  const fid = useId()
  const nav = useNavigate()
  const [params, setParams] = useSearchParams()
  const status = params.get('status') ?? ''
  const extra = config.filter ? params.get(config.filter.key) ?? '' : ''
  const mine = params.get('mine') === '1'
  const q = params.get('q') ?? ''
  const page = Math.max(Number(params.get('page')) || 1, 1)
  const [typed, setTyped] = useState(q)
  useEffect(() => { setTyped(q) }, [q])
  const [data, setData] = useState(null)
  const [showForm, setShowForm] = useState(false)
  const [error, setError] = useState('')
  // #946 : « Réessayer » relance le même chargement.
  const [attempt, setAttempt] = useState(0)
  // PER-06 : l'API tranche sur le périmètre choisi à la création ; le bouton se montre à qui
  // gère au moins un périmètre, pas selon le rôle AD.
  const manages = useManagesPerimeter()
  const canCreate = !config.noCreate && (!config.managerOnly || manages)
  // NAV-05 : « + Nouveau » et l'Assistance ouvrent le formulaire par l'adresse (`?nouveau=1`).
  const asked = params.get('nouveau') === '1'
  // Le formulaire suit l'adresse : il s'ouvre quand elle le demande et se referme quand elle ne le demande plus
  // (retour au registre par le menu). Pendant la saisie, il prend la place de la liste et de ses filtres.
  useEffect(() => { setShowForm(asked && canCreate) }, [asked, canCreate])
  // F15, constat 34 : un champ de la fiche dans l'adresse préremplit le formulaire (« Demander » du
  // catalogue : `?nouveau=1&catalogItemId=3`) ; il ne filtre pas le registre.
  const prefilled = config.fields.filter(fd => params.has(fd.key)).map(fd => fd.key)
  const initial = asked ? Object.fromEntries(prefilled.map(k => [k, params.get(k)])) : {}

  /** Change un filtre dans l'adresse ; tout filtre ramène à la première page. */
  const set = (patch) => setParams(prev => {
    const next = new URLSearchParams(prev)
    for (const [k, v] of Object.entries(patch)) { if (v) next.set(k, v); else next.delete(k) }
    if (!('page' in patch)) next.delete('page')
    next.delete('nouveau')
    prefilled.forEach(k => next.delete(k))
    return next
  }, { replace: true })

  /** Le retour au registre retire aussi la demande de l'adresse : le formulaire ne revient ni au rechargement ni au retour. */
  const toggleForm = () => {
    if (showForm && !confirmLeave()) return   // #942 : une saisie commencée ne se perd pas d'un clic
    if (showForm && asked) set({})
    setShowForm(v => !v)
  }

  // Les paramètres d'une vue prédéfinie (`major`, `sla`…) passent tels quels à l'API.
  const query = Object.fromEntries([...params].filter(([k]) => !['nouveau', 'mine', 'page', ...prefilled].includes(k)))
  const key = JSON.stringify([query, mine, page, attempt])
  useEffect(() => {
    let live = true
    setData(null)
    setError('')
    const filters = { ...query, ...(mine && { owner: 'me' }) }
    const load = config.api.page
      ? config.api.page({ ...filters, page, size: SIZE })
      : config.api.list(filters).then(items => ({ items, total: items.length, whole: true }))
    // fetch rejette en TypeError quand le serveur ne répond pas, avec le message du navigateur, en anglais.
    load.then(d => { if (live) setData(d) }).catch(e => {
      if (live) setError(e instanceof TypeError ? 'Le serveur ne répond pas : vérifier la connexion, puis réessayer.' : e.message)
    })
    return () => { live = false }
  }, [key])

  const total = data?.total ?? 0
  const href = r => `${config.basePath}/${r.id}`
  // Tri (audit de design, A25) : `sort=clé` croissant, `sort=-clé` décroissant, dans l'adresse comme les filtres.
  // Un en-tête triable fait le tour : croissant, décroissant, puis retour à l'ordre par défaut.
  const sort = params.get('sort') ?? ''
  const sortKey = sort.replace(/^-/, '')
  const sortable = c => {
    if (!c.sort) return c
    const state = sortKey !== c.sort ? 'none' : sort.startsWith('-') ? 'descending' : 'ascending'
    const next = state === 'none' ? c.sort : state === 'ascending' ? '-' + c.sort : ''
    return { ...c, ariaSort: state, head: (
      <button type="button" className="th-sort" onClick={() => set({ sort: next })}
        title={state === 'none' ? `Trier par ${c.h.toLowerCase()}` : state === 'ascending' ? 'Inverser le tri' : 'Revenir aux plus récents'}>
        {c.h}<span className="th-sort-mark" aria-hidden="true">{state === 'ascending' ? '▲' : state === 'descending' ? '▼' : '↕'}</span>
      </button>) }
  }
  const columns = [
    { h: 'Référence', sort: 'reference', cell: 'ref', className: 'row-ref', v: r => <Link to={href(r)}><b>{r.reference}</b></Link> },
    { h: config.titleLabel ?? 'Titre', cell: 'title', v: r => <Link to={href(r)} className="row-link">{r.title}</Link> },
    ...config.columns,
    { h: 'Statut', sort: 'status', cell: 'status', v: r => <StatusBadge statuses={config.statuses} status={r.status} /> },
  ].map(sortable)
  const sorted = columns.find(c => c.sort === sortKey)
  // Un registre vide et un filtre sans résultat ne disent pas la même chose : « Aucun incident enregistré » serait
  // faux quand la recherche, un filtre ou une vue prédéfinie écarte tout ; on propose alors de les effacer.
  const filtered = mine || page > 1 || Object.keys(query).some(k => k !== 'sort')
  // Audit de design, A16 : la liste vide laisse place à un état vide qui dit pourquoi et mène quelque part — effacer
  // les filtres, ou créer le premier enregistrement (bouton porté par l'état vide seul : la barre n'en montre pas un second).
  const loadedEmpty = data !== null && (data.items ?? []).length === 0
  const blank = loadedEmpty && !filtered
  // Une configuration sans `empty` (ou sans titre) garde un état vide lisible plutôt que de faire échouer le rendu.
  const EMPTY_TITLE = 'Aucun enregistrement'
  const emptyOf = typeof config.empty === 'string' ? { title: config.empty.replace(/\.$/, '') || EMPTY_TITLE }
    : { ...config.empty, title: config.empty?.title || EMPTY_TITLE }

  return (
    <>
      <h1 className="page-title">{config.title}</h1>
      <p className="page-sub">{config.sub}</p>
      {intro}
      {error && (
        <div className="error" role="alert">
          {error} <button type="button" className="btn ghost" onClick={() => setAttempt(a => a + 1)}>Réessayer</button>
        </div>
      )}

      {showForm ? (
        // Pendant la saisie, le formulaire prend la place de la liste : une seule chose à l'écran, la liste revient au retour.
        <>
          <p className="registry-back"><button type="button" className="btn ghost small" onClick={toggleForm}>← Retour au registre</button></p>
          <NewRecord config={config} initial={initial} onCreated={r => nav(href(r))} />
        </>
      ) : (
        <>
        <form className="registry-toolbar" role="search" aria-label={'Filtrer : ' + config.title}
          onSubmit={e => { e.preventDefault(); set({ q: typed.trim() }) }}>
          <div className="field"><label htmlFor={fid + '-q'}>{config.searchLabel ?? 'Rechercher'}</label>
            <input id={fid + '-q'} type="search" value={typed} onChange={e => setTyped(e.target.value)}
              placeholder={config.searchPlaceholder ?? 'Titre ou référence'} /></div>
          <button type="submit" className="btn ghost">{config.searchSubmit ?? 'Rechercher'}</button>
          <div className="field"><label htmlFor={fid + '-s'}>Statut</label>
            <select id={fid + '-s'} value={status} onChange={e => set({ status: e.target.value })}>
              <option value="">Tous les statuts</option>
              {config.statuses.map(s => <option key={s.value}>{s.value}</option>)}
            </select></div>
          {config.filter && (
            <div className="field"><label htmlFor={fid + '-f'}>{config.filter.title ?? 'Type'}</label>
              <select id={fid + '-f'} value={extra} onChange={e => set({ [config.filter.key]: e.target.value })}>
                <option value="">{config.filter.label}</option>
                {config.filter.options.map(o => <option key={o}>{o}</option>)}
              </select></div>
          )}
          {config.ownerLabel && (
            <label className="check registry-mine">
              <input type="checkbox" checked={mine} onChange={e => set({ mine: e.target.checked ? '1' : '' })} />
              {config.ownerLabel}
            </label>
          )}
          {canCreate && !blank && <button type="button" className="btn registry-create" onClick={toggleForm}>{config.createLabel}</button>}
        </form>

        {/* Le registre dit son ordre : la première page n'est pas un échantillon au hasard. */}
        {!blank && <p className="registry-order muted small" role="status">
          {sorted ? <>Trié par {sorted.h.toLowerCase()}, ordre {sort.startsWith('-') ? 'décroissant' : 'croissant'}.{' '}
            <button type="button" className="link-button" onClick={() => set({ sort: '' })}>Revenir aux plus récents</button></>
            : 'Les plus récents d’abord.'}
        </p>}

        {/* Tableau commun : une carte par ligne sur téléphone, trois lignes d'attente pendant le chargement. */}
        {blank ? (
          <EmptyState title={emptyOf.title}
            action={canCreate && <button type="button" className="btn" onClick={toggleForm}>{config.createLabel}</button>}>
            {emptyOf.text}</EmptyState>
        ) : loadedEmpty ? (
          <EmptyState title="Rien ne correspond à ces filtres"
            action={<button type="button" className="btn ghost" onClick={() => setParams({}, { replace: true })}>Effacer les filtres</button>}>
            La recherche, un filtre ou la vue choisie écarte tous les enregistrements.</EmptyState>
        ) : (
          <DataTable busy={data === null} rows={data?.items ?? []}
            caption={`${config.title}${data ? ` : ${total} enregistrement(s)` : ''}`} columns={columns} />
        )}
        {data && !data.whole && <Pager page={page} size={SIZE} total={total} label="Pages du registre" onPage={n => set({ page: String(n) })} />}
        </>
      )}
    </>
  )
}
