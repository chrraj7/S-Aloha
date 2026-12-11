import React, { useEffect, useId, useRef, useState } from 'react'
import { Link, useNavigate, useSearchParams } from 'react-router-dom'
import RecordForm, { toForm, toPayload, applies } from './RecordForm'
import StatusBadge from './StatusBadge'
import PerimeterSelect from './PerimeterSelect'
import usePerimeters from '../usePerimeters'
import useManagesPerimeter from '../useManagesPerimeter'
import TypingSuggestions from './TypingSuggestions'

/** Formulaire de création : champs de la configuration, statut initial si le module le permet. */
function NewRecord({ config, onCreated, initial }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const [f, setF] = useState(() => ({ ...toForm(config.fields), status: '', ...initial }))
  const [perimeterId, setPerimeterId] = useState(null)
  const [error, setError] = useState('')
  const perimeters = usePerimeters()
  const merge = patch => setF(prev => ({ ...prev, ...patch }))
  // `createDefaults()` : valeurs proposées par l'API (calendrier ouvré de l'organisation pour un
  // nouveau service, ORG-16) ; elles ne remplacent ni une saisie ni une valeur reçue dans l'adresse.
  useEffect(() => {
    let live = true
    Promise.resolve().then(() => config.createDefaults?.()).then(d => {
      if (live && d) setF(prev => ({ ...prev, ...Object.fromEntries(Object.entries(d).filter(([k, v]) => v != null && v !== '' && (prev[k] ?? '') === '')) }))
    }).catch(() => {})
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
      <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />
      {config.statusAtCreation && (
        <div className="field" style={{ maxWidth: 240 }}><label htmlFor={fid + '-1'}>Statut</label>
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
    <div className="card new-record" style={{ marginBottom: 20 }}>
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
  // PER-06 : l'API tranche sur le périmètre choisi à la création ; le bouton se montre à qui
  // gère au moins un périmètre, pas selon le rôle AD.
  const manages = useManagesPerimeter()
  const canCreate = !config.noCreate && (!config.managerOnly || manages)
  // NAV-05 : « + Nouveau » et l'Assistance ouvrent le formulaire par l'adresse (`?nouveau=1`).
  const asked = params.get('nouveau') === '1'
  // Le formulaire suit l'adresse : il s'ouvre quand elle le demande et se referme quand elle ne le demande plus
  // (retour au registre par le menu), au lieu de rester ouvert au-dessus de la liste. Un filtre posé pendant la
  // saisie retire la demande de l'adresse sans fermer le formulaire : la saisie n'est pas perdue.
  const filtering = useRef(false)
  useEffect(() => {
    if (!asked && filtering.current) { filtering.current = false; return }
    setShowForm(asked && canCreate)
  }, [asked, canCreate])
  // F15, constat 34 : un champ de la fiche dans l'adresse préremplit le formulaire (« Demander » du
  // catalogue : `?nouveau=1&catalogItemId=3`) ; il ne filtre pas le registre.
  const prefilled = config.fields.filter(fd => params.has(fd.key)).map(fd => fd.key)
  const initial = asked ? Object.fromEntries(prefilled.map(k => [k, params.get(k)])) : {}

  /** Change un filtre dans l'adresse ; tout filtre ramène à la première page. */
  const set = (patch) => { filtering.current = asked; return setParams(prev => {
    const next = new URLSearchParams(prev)
    for (const [k, v] of Object.entries(patch)) { if (v) next.set(k, v); else next.delete(k) }
    if (!('page' in patch)) next.delete('page')
    next.delete('nouveau')
    prefilled.forEach(k => next.delete(k))
    return next
  }, { replace: true }) }

  /** « Fermer » retire aussi la demande de l'adresse : le formulaire ne revient ni au rechargement ni au retour. */
  const toggleForm = () => {
    if (showForm && asked) { set({}); filtering.current = false }
    setShowForm(v => !v)
  }

  // Les paramètres d'une vue prédéfinie (`major`, `sla`…) passent tels quels à l'API.
  const query = Object.fromEntries([...params].filter(([k]) => !['nouveau', 'mine', 'page', ...prefilled].includes(k)))
  const key = JSON.stringify([query, mine, page])
  useEffect(() => {
    let live = true
    setData(null)
    const filters = { ...query, ...(mine && { owner: 'me' }) }
    const load = config.api.page
      ? config.api.page({ ...filters, page, size: SIZE })
      : config.api.list(filters).then(items => ({ items, total: items.length, whole: true }))
    load.then(d => { if (live) setData(d) }).catch(e => { if (live) setError(e.message) })
    return () => { live = false }
  }, [key])

  const total = data?.total ?? 0
  const first = total === 0 ? 0 : (page - 1) * SIZE + 1
  const last = data?.whole ? total : Math.min(page * SIZE, total)
  const href = r => `${config.basePath}/${r.id}`

  return (
    <>
      <h1 className="page-title">{config.title}</h1>
      <p className="page-sub">{config.sub}</p>
      {intro}
      {error && <div className="error" role="alert">{error}</div>}

      <form className="registry-toolbar" role="search" aria-label={'Filtrer : ' + config.title}
        onSubmit={e => { e.preventDefault(); set({ q: typed.trim() }) }}>
        <div className="field"><label htmlFor={fid + '-q'}>Rechercher</label>
          <input id={fid + '-q'} type="search" value={typed} onChange={e => setTyped(e.target.value)}
            placeholder={config.searchPlaceholder ?? 'Titre ou référence'} /></div>
        <button type="submit" className="btn ghost">Rechercher</button>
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
        {canCreate && (
          <button type="button" className="btn registry-create" onClick={toggleForm}>
            {showForm ? 'Fermer' : config.createLabel}
          </button>
        )}
      </form>

      {showForm && <NewRecord config={config} initial={initial} onCreated={r => nav(href(r))} />}

      <div className="table-wrap">
        {/* `cards` : sur téléphone, une carte par ligne (styles.css) ; `data-label` nomme la valeur dans la carte. */}
        <table className="cards" aria-busy={data === null || undefined}>
          <caption className="sr-only">{config.title}{data && ` : ${total} enregistrement(s)`}</caption>
          <thead><tr>
            <th scope="col">Référence</th><th scope="col">{config.titleLabel ?? 'Titre'}</th>
            {config.columns.map(c => <th key={c.h} scope="col">{c.h}</th>)}<th scope="col">Statut</th>
          </tr></thead>
          <tbody>
            {data === null && [0, 1, 2].map(i => (
              <tr key={i} aria-hidden="true" className="skeleton-row">
                {Array.from({ length: config.columns.length + 3 }, (_, j) => <td key={j}><span className="skeleton" /></td>)}
              </tr>))}
            {data?.items.map(r => (
              <tr key={r.id}>
                <td className="row-ref" data-cell="ref"><Link to={href(r)}><b>{r.reference}</b></Link></td>
                <td data-cell="title"><Link to={href(r)} className="row-link">{r.title}</Link></td>
                {config.columns.map(c => <td key={c.h} data-label={c.h}>{c.v(r)}</td>)}
                <td data-cell="status"><StatusBadge statuses={config.statuses} status={r.status} /></td>
              </tr>
            ))}
            {data?.items.length === 0 && <tr><td colSpan={config.columns.length + 3} style={{ color: 'var(--muted)' }}>
              {config.empty}</td></tr>}
          </tbody>
        </table>
      </div>
      {data && !data.whole && total > SIZE && (
        <nav className="pager" aria-label="Pages du registre">
          <span>{first}–{last} sur {total}</span>
          <span className="pager-buttons">
            <button type="button" className="btn ghost small" disabled={page <= 1} onClick={() => set({ page: String(page - 1) })}>‹ Précédent</button>
            <button type="button" className="btn ghost small" disabled={last >= total} onClick={() => set({ page: String(page + 1) })}>Suivant ›</button>
          </span>
        </nav>
      )}
    </>
  )
}
