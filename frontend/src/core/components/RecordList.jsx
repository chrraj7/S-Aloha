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

/** Creation form: configuration fields, initial status if the module allows it. */
function NewRecord({ config, onCreated, initial }) {
  const fid = useId() // labels tied to their fields (accessibility)
  const [f, setF] = useState(() => ({ ...toForm(config.fields), status: '', ...initial }))
  const [perimeterId, setPerimeterId] = useState(null)
  const [error, setError] = useState('')
  const perimeters = usePerimeters()
  const merge = patch => setF(prev => ({ ...prev, ...patch }))
  // `createDefaults()`: values offered by the API (the organisation's working calendar for a
  // new service, ORG-16); they replace neither an entry nor a value received in the address.
  useEffect(() => {
    let live = true
    Promise.resolve().then(() => config.createDefaults?.()).then(d => {
      if (live && d) setF(prev => ({ ...prev, ...Object.fromEntries(Object.entries(d).filter(([k, v]) => v != null && v !== '' && (prev[k] ?? '') === '')) }))
    }).catch(() => {})
    return () => { live = false }
  }, [])   // eslint-disable-line react-hooks/exhaustive-deps
  // `createOptions(form)`: practice-specific headers (triage suggestions applied, TRI-09);
  // `afterCreate(record, form)`: practice-specific follow-up (attach the incident to its parent, F15 3c).
  const submit = () => config.api.create({ ...toPayload(config.fields, f), status: f.status || null, perimeterId }, config.createOptions?.(f))
    .then(async r => { await config.afterCreate?.(r, f); onCreated(r) }).catch(e => setError(e.message))
  // F15, finding 16: the button says what is missing instead of staying greyed out without explanation.
  const missing = [
    ...(perimeters.length > 1 && !perimeterId ? ['Perimeter'] : []),
    ...config.fields.filter(fd => fd.required && fd.create !== false && fd.type !== 'checkbox' && applies(fd, f) && !f[fd.key]).map(fd => fd.label),
  ]
  // PER-04: with several perimeters, the choice is mandatory.
  const side = config.suggestOnTyping || config.createExtras
  const form = (
    <>
      <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />
      {config.statusAtCreation && (
        <div className="field field-status"><label htmlFor={fid + '-1'}>Status</label>
          <select id={fid + '-1'} value={f.status} onChange={e => merge({ status: e.target.value })}>
            <option value="">{config.statusAtCreation}</option>
            {config.statuses.map(s => <option key={s.value}>{s.value}</option>)}
          </select></div>
      )}
      <RecordForm fields={config.fields} form={f} onChange={merge} creating />
      <div className="new-record-actions">
        <button className="btn" onClick={submit} disabled={missing.length > 0}>Save</button>
        {missing.length > 0 && <span className="muted small" role="status">To fill in: {missing.join(', ')}.</span>}
        {f._parent && <span className="small" role="status">Will be attached to {f._parent}.</span>}
      </div>
    </>
  )
  return (
    <div className="card new-record gap-below-lg">
      <h2 className="card-title">{config.createTitle}</h2>
      {error && <div className="error" role="alert">{error}</div>}
      {side ? (
        // F15, finding 51: triage suggestions opposite the fields they fill, then the similar
        // cases, sometimes long (they pushed the suggestions below the fields).
        <div className="new-record-grid">
          <div>{form}</div>
          <aside aria-label="Typing help">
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
 * Register of a process: search, status filter (and module-specific filter), "my
 * items", creation, table of records. F15, step 3b: filters, search and page
 * live in the address (a view can be shared, coming back from a record finds it again, the
 * panel's predefined views are read from it); rows are real links; 25 rows per page with the
 * total; a skeleton while loading.
 */
/** `intro`: content placed below the page title (e.g. "Search first" in knowledge). */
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
  // PER-06: the API decides on the perimeter chosen at creation; the button shows to anyone who
  // manages at least one perimeter, not according to the AD role.
  const manages = useManagesPerimeter()
  const canCreate = !config.noCreate && (!config.managerOnly || manages)
  // NAV-05: "+ New" and the Help desk open the form through the address (`?new=1`).
  const asked = params.get('new') === '1'
  // The form follows the address: it opens when the address asks for it and closes when it no longer does
  // (back to the register through the menu). While typing, it takes the place of the list and its filters.
  useEffect(() => { setShowForm(asked && canCreate) }, [asked, canCreate])
  // F15, finding 34: a record field in the address prefills the form ("Request" from the
  // catalogue: `?new=1&catalogItemId=3`); it does not filter the register.
  const prefilled = config.fields.filter(fd => params.has(fd.key)).map(fd => fd.key)
  const initial = asked ? Object.fromEntries(prefilled.map(k => [k, params.get(k)])) : {}

  /** Changes a filter in the address; any filter brings back the first page. */
  const set = (patch) => setParams(prev => {
    const next = new URLSearchParams(prev)
    for (const [k, v] of Object.entries(patch)) { if (v) next.set(k, v); else next.delete(k) }
    if (!('page' in patch)) next.delete('page')
    next.delete('new')
    prefilled.forEach(k => next.delete(k))
    return next
  }, { replace: true })

  /** Going back to the register also removes the request from the address: the form comes back neither on reload nor on back. */
  const toggleForm = () => {
    if (showForm && asked) set({})
    setShowForm(v => !v)
  }

  // The parameters of a predefined view (`major`, `sla`…) are passed as they are to the API.
  const query = Object.fromEntries([...params].filter(([k]) => !['new', 'mine', 'page', ...prefilled].includes(k)))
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
  const href = r => `${config.basePath}/${r.id}`
  // Sorting (design audit, A25): `sort=key` ascending, `sort=-key` descending, in the address like the filters.
  // A sortable header cycles: ascending, descending, then back to the default order.
  const sort = params.get('sort') ?? ''
  const sortKey = sort.replace(/^-/, '')
  const sortable = c => {
    if (!c.sort) return c
    const state = sortKey !== c.sort ? 'none' : sort.startsWith('-') ? 'descending' : 'ascending'
    const next = state === 'none' ? c.sort : state === 'ascending' ? '-' + c.sort : ''
    return { ...c, ariaSort: state, head: (
      <button type="button" className="th-sort" onClick={() => set({ sort: next })}
        title={state === 'none' ? `Sort by ${c.h.toLowerCase()}` : state === 'ascending' ? 'Reverse the order' : 'Back to most recent'}>
        {c.h}<span className="th-sort-mark" aria-hidden="true">{state === 'ascending' ? '▲' : state === 'descending' ? '▼' : '↕'}</span>
      </button>) }
  }
  const columns = [
    { h: 'Reference', sort: 'reference', cell: 'ref', className: 'row-ref', v: r => <Link to={href(r)}><b>{r.reference}</b></Link> },
    { h: config.titleLabel ?? 'Title', cell: 'title', v: r => <Link to={href(r)} className="row-link">{r.title}</Link> },
    ...config.columns,
    { h: 'Status', sort: 'status', cell: 'status', v: r => <StatusBadge statuses={config.statuses} status={r.status} /> },
  ].map(sortable)
  const sorted = columns.find(c => c.sort === sortKey)
  // An empty register and a filter with no result do not say the same thing: "No incident recorded" would be
  // wrong when the search, a filter or a predefined view rules everything out; we then offer to clear them.
  const filtered = mine || page > 1 || Object.keys(query).some(k => k !== 'sort')
  // Design audit, A16: the empty list gives way to an empty state that says why and leads somewhere — clear
  // the filters, or create the first record (button carried by the empty state alone: the bar does not show a second one).
  const loadedEmpty = data !== null && (data.items ?? []).length === 0
  const blank = loadedEmpty && !filtered
  // A configuration without `empty` (or without a title) keeps a readable empty state rather than making the render fail.
  const EMPTY_TITLE = 'No record'
  const emptyOf = typeof config.empty === 'string' ? { title: config.empty.replace(/\.$/, '') || EMPTY_TITLE }
    : { ...config.empty, title: config.empty?.title || EMPTY_TITLE }

  return (
    <>
      <h1 className="page-title">{config.title}</h1>
      <p className="page-sub">{config.sub}</p>
      {intro}
      {error && <div className="error" role="alert">{error}</div>}

      {showForm ? (
        // While typing, the form takes the place of the list: one thing on screen, the list comes back on back.
        <>
          <p className="registry-back"><button type="button" className="btn ghost small" onClick={toggleForm}>← Back to the register</button></p>
          <NewRecord config={config} initial={initial} onCreated={r => nav(href(r))} />
        </>
      ) : (
        <>
        <form className="registry-toolbar" role="search" aria-label={'Filter: ' + config.title}
          onSubmit={e => { e.preventDefault(); set({ q: typed.trim() }) }}>
          <div className="field"><label htmlFor={fid + '-q'}>{config.searchLabel ?? 'Search'}</label>
            <input id={fid + '-q'} type="search" value={typed} onChange={e => setTyped(e.target.value)}
              placeholder={config.searchPlaceholder ?? 'Title or reference'} /></div>
          <button type="submit" className="btn ghost">{config.searchSubmit ?? 'Search'}</button>
          <div className="field"><label htmlFor={fid + '-s'}>Status</label>
            <select id={fid + '-s'} value={status} onChange={e => set({ status: e.target.value })}>
              <option value="">All statuses</option>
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

        {/* The register states its order: the first page is not a random sample. */}
        {!blank && <p className="registry-order muted small" role="status">
          {sorted ? <>Sorted by {sorted.h.toLowerCase()}, order {sort.startsWith('-') ? 'descending' : 'ascending'}.{' '}
            <button type="button" className="link-button" onClick={() => set({ sort: '' })}>Back to most recent</button></>
            : 'Most recent first.'}
        </p>}

        {/* Shared table: one card per row on a phone, three placeholder rows while loading. */}
        {blank ? (
          <EmptyState title={emptyOf.title}
            action={canCreate && <button type="button" className="btn" onClick={toggleForm}>{config.createLabel}</button>}>
            {emptyOf.text}</EmptyState>
        ) : loadedEmpty ? (
          <EmptyState title="Nothing matches these filters"
            action={<button type="button" className="btn ghost" onClick={() => setParams({}, { replace: true })}>Clear the filters</button>}>
            The search, a filter or the chosen view excludes every record.</EmptyState>
        ) : (
          <DataTable busy={data === null} rows={data?.items ?? []}
            caption={`${config.title}${data ? `: ${total} record(s)` : ''}`} columns={columns} />
        )}
        {data && !data.whole && <Pager page={page} size={SIZE} total={total} label="Register pages" onPage={n => set({ page: String(n) })} />}
        </>
      )}
    </>
  )
}
