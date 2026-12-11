import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import usePerimeters from '../../../core/usePerimeters'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { HBars, Kpi } from '../../../core/pages/reporting/charts'
import { ProjectsProgress, RiskMatrix } from '../../../core/pages/reporting/ChangesProjectsTab'
import { fmt } from '../../../core/pages/reporting/exportCsv'

const OUT = 'Hors tolérance'
const CRITICAL = 15   // score probabilité × impact d'un risque critique (REP-34)
const plural = (n, one, many) => `${n} ${n > 1 ? many : one}`

/**
 * Portefeuille des projets (PRJ-35) : les projets en cours ou suspendus d'un coup d'œil —
 * combien, où ils en sont, lesquels sortent de leurs tolérances, quels risques pèsent.
 * Mêmes données et mêmes calculs que l'onglet « Changements & projets » du reporting.
 */
export default function Portfolio() {
  const [params, setParams] = useSearchParams()
  const perimeter = params.get('perimeter') ?? ''
  const perimeters = usePerimeters()
  const [data, setData] = useState(null)
  const [error, setError] = useState('')

  useEffect(() => {
    setError('')
    api.reports.dashboard('changes-projects', perimeter ? { perimeter } : {}).then(setData).catch(e => setError(e.message))
  }, [perimeter])

  const projects = data?.projects ?? []
  const count = (test) => projects.filter(test).length
  const late = count(p => p.tolerance.time === OUT)
  const costly = count(p => p.tolerance.cost === OUT)
  const out = count(p => p.tolerance.time === OUT || p.tolerance.cost === OUT)
  const cells = data?.riskMatrix ?? []
  const risks = cells.reduce((n, c) => n + c.count, 0)
  const critical = cells.filter(c => c.probability * c.impact >= CRITICAL).reduce((n, c) => n + c.count, 0)
  const methods = [...new Set(projects.map(p => p.method))].sort((a, b) => a.localeCompare(b, 'fr'))
    .map(m => ({ label: m, count: count(p => p.method === m) }))
  // Les projets qui demandent une décision d'abord : hors tolérance, puis à surveiller.
  const rank = (p) => [p.tolerance.time, p.tolerance.cost].includes(OUT) ? 0
    : [p.tolerance.time, p.tolerance.cost].includes('À surveiller') ? 1 : 2
  const ordered = [...projects].sort((a, b) => rank(a) - rank(b))

  return (
    <>
      <div className="report-head">
        <div>
          <h1 className="page-title">Portefeuille</h1>
          <p className="page-sub">Les projets en cours ou suspendus, à l’instant : avancement, tolérances et risques.</p>
        </div>
        <div className="report-export">
          {perimeters.length > 1 && (
            <select aria-label="Périmètre" value={perimeter}
              onChange={e => setParams(e.target.value ? { perimeter: e.target.value } : {}, { replace: true })}>
              <option value="">Tous mes périmètres</option>
              {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>)}
          <Link className="btn ghost small" to="/projects">Registre des projets</Link>
          <Link className="btn ghost small" to="/reports?tab=changes">Changements &amp; projets (reporting)</Link>
        </div>
      </div>
      {error && <Notice tone="error">{error}</Notice>}
      {!data ? !error && <Loading /> : (
        <div className="report-body">
          <div className="kpi-row">
            <Kpi value={projects.length} label="Projets en cours ou suspendus"
              sub={projects.length ? `${count(p => p.status === 'Suspendu')} suspendu(s)` : 'Aucun projet en cours'} />
            <Kpi value={fmt(data.kpis.projectsProgress, 0)} suffix=" %" label="Avancement moyen"
              sub="Points, sinon phases, sinon livrables" />
            <Kpi value={out} label="Projets hors tolérance" alert={out > 0 ? 'À arbitrer' : null}
              sub={`Délai : ${late} · coût : ${costly}`} />
            <Kpi value={risks} label="Risques ouverts" alert={critical > 0 ? `${plural(critical, 'critique', 'critiques')}` : null}
              sub="Critique à partir d’un score de 15" />
          </div>
          <ProjectsProgress projects={ordered} portfolio />
          <div className="report-grid">
            <HBars title="Projets par méthode" data={methods} empty="Aucun projet en cours." />
            <RiskMatrix cells={cells} />
          </div>
        </div>)}
    </>
  )
}
