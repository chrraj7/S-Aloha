// Pratiques › Configuration › Cartographie (F19) : la CMDB dessinée en trois tiers (CAR-07), ou
// la carte d'un CI (`?ci=`, CAR-06), en carte ou en tableau.
import React, { useId, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import usePerimeters from '../../../core/usePerimeters'
import useServices, { serviceLabel } from '../../../core/useServices'
import { todayIso } from '../../../core/fields'
import CmdbMapPanel from '../map/CmdbMapPanel'
import { TIERS } from '../map/layout'
import { CI_TYPES, CRITICALITIES } from '../config'
import FilterField from '../../../core/components/FilterField'

const FILTERS = ['perimeter', 'environment', 'tier', 'type', 'criticality', 'service']

export default function Cartography() {
  const [params, setParams] = useSearchParams()
  const perimeters = usePerimeters()
  const services = useServices() ?? []
  const ci = params.get('ci')
  const depth = params.get('depth') || '2'
  const filters = Object.fromEntries(FILTERS.map(k => [k, params.get(k) ?? '']))
  const set = (key, value) => {
    const next = new URLSearchParams(params)
    if (value === '' || value == null) next.delete(key); else next.set(key, value)
    setParams(next, { replace: true })
  }
  // Chaque filtre sous son libellé : cinq listes sans titre ne se distinguaient plus une fois réglées.
  const select = (key, label, all, options) => (
    <FilterField label={label} width={200}>
      <select value={filters[key]} onChange={e => set(key, e.target.value)}>
        <option value="">{all}</option>
        {options.map(o => <option key={o.value} value={o.value}>{o.label}</option>)}
      </select>
    </FilterField>
  )
  const reloadKey = ci ? `ci:${ci}:${depth}` : FILTERS.map(k => filters[k]).join('|')
  // Audit de design, lot 10 : sur téléphone, les filtres se replient sous un bouton qui dit combien sont réglés ;
  // sur grand écran, le bouton n'apparaît pas et la barre reste ouverte.
  const [filtersOpen, setFiltersOpen] = useState(false)
  const filtersId = useId()
  const active = FILTERS.filter(k => filters[k]).length
  return (
    <>
      <h1 className="page-title">Cartographie</h1>
      <p className="page-sub">La CMDB en trois tiers : le métier, les applications et leurs données, l’infrastructure et les composants techniques.</p>
      <CmdbMapPanel reloadKey={reloadKey} csvName={`s-aloha-cartographie-${todayIso()}.csv`}
        load={() => ci ? api.configurationItems.map(ci, depth) : api.configurationItems.cmdbMap(filters)}>
        {ci
          ? <div className="toolbar">
            <span>Carte d’un CI, autour de lui.</span>
            <label>Profondeur{' '}
              <select aria-label="Profondeur" value={depth} onChange={e => set('depth', e.target.value)}>
                {[1, 2, 3, 4, 5].map(d => <option key={d} value={d}>{d}</option>)}
              </select>
            </label>
            <Link to="/configuration/map">Toute la CMDB</Link>
          </div>
          : <div className={'map-filters' + (filtersOpen ? ' is-open' : '')}>
            <button type="button" className="btn ghost small map-filters-toggle" aria-expanded={filtersOpen} aria-controls={filtersId}
              onClick={() => setFiltersOpen(o => !o)}>{filtersOpen ? 'Masquer les filtres' : 'Filtres'}{active > 0 && ` (${active})`}</button>
            <div id={filtersId} className="registry-toolbar" role="search" aria-label="Filtrer la cartographie">
              {perimeters.length > 1 && select('perimeter', 'Périmètre', 'Tous mes périmètres', perimeters.map(p => ({ value: p.id, label: p.name })))}
              {select('environment', 'Environnement', 'Tous les environnements', ['Production', 'Acceptance', 'Development', 'Other'].map(v => ({ value: v, label: v })))}
              {select('tier', 'Tier', 'Tous les tiers', TIERS.map(t => ({ value: t.tier, label: t.label })))}
              {select('type', 'Type', 'Tous les types', CI_TYPES.map(v => ({ value: v, label: v })))}
              {select('criticality', 'Criticité', 'Toutes les criticités', CRITICALITIES.map(v => ({ value: v, label: v })))}
              {select('service', 'Service', 'Tous les services', services.map(s => ({ value: s.id, label: serviceLabel(s) })))}
            </div>
          </div>}
      </CmdbMapPanel>
    </>
  )
}
