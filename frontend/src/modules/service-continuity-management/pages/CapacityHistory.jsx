// Poste de pilotage, évolution (F20, étape 1f-2, SCM-32) : l'indice relevé chaque lundi face à son objectif, l'écart avec
// le relevé d'il y a trois mois, la répartition par niveau et l'histoire de chaque service avec mini courbe de tendance.
import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { calendarDayMonthFr, calendarLongFr, numberFr } from '../../../core/fields'
import DataTable from '../../../core/components/DataTable'
import Notice from '../../../core/components/Notice'
import { LineChart } from '../../../core/pages/reporting/charts'

const CRITICALITY_TONE = { 'Élevée': 't-bad', Moyenne: 't-wait', Faible: 't-closed' }

const signed = n => (n > 0 ? '+' : n < 0 ? '−' : '') + numberFr(Math.abs(n))
const points = n => `${signed(n)} ${Math.abs(n) > 1 ? 'points' : 'point'}`

/** Les niveaux successifs d'un service, sans répéter une semaine inchangée : « 1 → 2 → 3 ». */
export const trace = levels => levels.filter(l => l != null).filter((l, i, all) => i === 0 || l !== all[i - 1]).join(' → ')

/** La courbe des niveaux d'un service, de 0 à 5 ; la colonne voisine dit les mêmes niveaux en chiffres. */
function LevelSpark({ levels }) {
  const valid = levels.map((v, i) => (v == null ? null : { i, v })).filter(Boolean)
  if (valid.length < 2) return null
  const span = Math.max(1, levels.length - 1)
  const pts = valid.map(p => `${(3 + (p.i / span) * 66).toFixed(1)},${(21 - (p.v / 5) * 16).toFixed(1)}`).join(' ')
  const delta = valid[valid.length - 1].v - valid[0].v
  const tone = delta > 0 ? 'is-up' : delta < 0 ? 'is-down' : 'is-flat'
  return (
    <svg className={`history-spark ${tone}`} width="72" height="24" viewBox="0 0 72 24" aria-hidden="true">
      <polyline fill="none" strokeWidth="2" strokeLinejoin="miter" points={pts} />
    </svg>
  )
}

export default function CapacityHistory({ perimeter, initial }) {
  const [state, setState] = useState({ data: null, error: '' })
  useEffect(() => {
    if (initial !== undefined) return undefined
    let live = true
    setState({ data: null, error: '' })
    api.continuity.history(perimeter).then(data => live && setState({ data, error: '' }), e => live && setState({ data: null, error: e.message }))
    return () => { live = false }
  }, [perimeter, initial])
  const { data, error } = initial !== undefined ? initial : state
  const weeks = data?.weeks ?? []
  const last = weeks.length - 1
  const earlier = data?.comparison ? weeks.findIndex(w => w.weekOf === data.comparison.weekOf) : -1
  // Les relevés qu'on compare : le premier de la période, celui d'il y a trois mois, le dernier.
  const marks = [...new Set([0, earlier, last].filter(i => i >= 0))].sort((a, b) => a - b)
  const markName = i => i === last ? 'Dernier relevé' : i === earlier ? 'Il y a trois mois' : 'Premier relevé'

  return (
    <section className="card capacity-history" aria-label="Évolution">
      <h2 className="card-title">Évolution sur 12 mois</h2>
      {error && <Notice tone="error">{error}</Notice>}
      {data && weeks.length === 0 && (
        <p className="muted">Aucun relevé encore. La capacité de reconstruction est relevée chaque lundi ; ce qui précède le premier relevé ne se reconstitue pas.</p>)}
      {weeks.length > 0 && <>
        <p>
          {data.comparison
            ? <>Depuis le relevé du {calendarLongFr(data.comparison.weekOf)} : <b>{points(data.comparison.gap)}</b> ({data.comparison.index} → {weeks[last].index}).</>
            : <>Pas encore de relevé vieux de trois mois : la comparaison viendra avec le temps.</>}
          <span className="muted small"> {weeks.length > 1 ? `${weeks.length} relevés` : '1 relevé'}, le dernier du {calendarLongFr(weeks[last].weekOf)}.</span>
        </p>
        <LineChart title="Indice de capacité de reconstruction, relevé chaque lundi" first="Semaine du" label={calendarDayMonthFr}
          days={weeks.map(w => ({ date: w.weekOf, index: w.index ?? 0, ...(data.target ? { target: data.target.index } : {}) }))}
          series={[{ key: 'index', label: 'Indice', slot: 1 }, ...(data.target ? [{ key: 'target', label: 'Objectif', short: 'visé', slot: 2 }] : [])]} />
        <DataTable compact cards={false} caption="Répartition des services par niveau, relevé par relevé" rows={marks} rowKey={i => weeks[i].weekOf}
          columns={[
            { h: 'Relevé', rowHeader: true, v: i => <>{markName(i)} <span className="muted small">({calendarDayMonthFr(weeks[i].weekOf)})</span></> },
            { h: 'Indice', v: i => weeks[i].index },
            ...[0, 1, 2, 3, 4, 5].map(l => ({ key: 'n' + l, h: `Niv. ${l}`, v: i => weeks[i].byLevel[l] || <span className="muted">0</span> })),
          ]} />
        <h3 className="card-title">Histoire de chaque service</h3>
        <DataTable label="Histoire de chaque service" rows={data.services} columns={[
          { h: 'Service', cell: 'title', v: s => <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link> },
          { h: 'Criticité', v: s => <span className={'badge ' + CRITICALITY_TONE[s.criticality]}>{s.criticality}</span> },
          { h: 'Niveaux relevés', v: s => trace(s.levels) },
          { h: 'Courbe (0 à 5)', v: s => <LevelSpark levels={s.levels} /> },
          { h: 'Dernier relevé', v: s => s.levels[last] ?? <span className="muted">absent</span> },
          { h: 'Variation', v: s => {
            const seen = s.levels.filter(l => l != null)
            return s.levels[last] == null || seen.length < 2 ? null : signed(s.levels[last] - seen[0]) || '='
          } },
        ]} />
      </>}
    </section>
  )
}
