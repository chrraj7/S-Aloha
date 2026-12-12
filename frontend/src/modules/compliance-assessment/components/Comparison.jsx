import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateFr } from '../../../core/fields'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

const pct = p => (p === null || p === undefined ? '—' : `${p.toLocaleString('fr-FR')} %`)
const delta = d => (d === null || d === undefined ? '—' : `${d > 0 ? '+' : ''}${d.toLocaleString('fr-FR')}`)
// Évolution d'un score : la hausse en vert, la baisse en rouge (classes `.delta.is-up`, `.delta.is-down`).
const tone = d => (d > 0 ? 'delta is-up' : d < 0 ? 'delta is-down' : 'delta')

/** Un score a bougé entre les deux évaluations (un score absent d'un côté ou identique ne compte pas). */
const moved = score => score.delta !== null && score.delta !== undefined && score.delta !== 0

function ScoreRow({ label, score, sub, toggle }) {
  return (
    <tr>
      <td className={sub ? 'compare-sub' : undefined}>
        {toggle ? <button type="button" className="compare-toggle" aria-expanded={toggle.open} onClick={toggle.flip}>
          <span aria-hidden="true">{toggle.open ? '▾' : '▸'}</span> <b>{label}</b></button>
          : sub ? label : <b>{label}</b>}
      </td>
      <td>{pct(score.other)}</td><td>{pct(score.current)}</td>
      <td className={tone(score.delta)}>{delta(score.delta)}{score.delta != null && ' pt'}</td>
    </tr>
  )
}

/**
 * NIS-09 : comparaison avec une autre évaluation du même périmètre — évolution des
 * scores par pilier, objectif et thématique, et exigences dont la réponse a changé.
 */
export default function Comparison({ assessment }) {
  const [others, setOthers] = useState(null)
  const [otherId, setOtherId] = useState('')
  const [c, setC] = useState(null)
  const [error, setError] = useState('')
  // Audit de design, A45 : la plupart des lignes n'ont pas bougé ; on ne montre d'abord que les écarts, et les
  // thématiques d'un objectif se déplient à la demande, comme au questionnaire.
  const [onlyMoved, setOnlyMoved] = useState(true)
  const [open, setOpen] = useState(() => new Set())
  const flip = id => setOpen(s => { const n = new Set(s); if (n.has(id)) n.delete(id); else n.add(id); return n })

  useEffect(() => {
    api.assessments.list().then(list => {
      const same = list.filter(a => a.id !== assessment.id && a.perimeterId === assessment.perimeterId)
        .sort((a, b) => (b.validatedAt ?? b.createdAt).localeCompare(a.validatedAt ?? a.createdAt))
      setOthers(same)
      // Par défaut : la plus récente validée, sinon la plus récente.
      const first = same.find(a => a.status === 'Validated') ?? same[0]
      if (first) setOtherId(String(first.id))
    }).catch(e => setError(e.message))
  }, [assessment.id])
  useEffect(() => {
    if (!otherId) { setC(null); return }
    api.assessments.compare(assessment.id, otherId).then(setC).catch(e => setError(e.message))
  }, [assessment.id, otherId])

  if (error) return <Notice tone="error">{error}</Notice>
  if (!others) return <Loading />
  if (others.length === 0) return <div className="card"><p className="muted">Aucune autre évaluation de ce périmètre à comparer.</p></div>

  const pillars = c ? c.pillars.filter(p => !onlyMoved || moved(p.score)) : []
  const objectives = c ? c.objectives.filter(o => !onlyMoved || moved(o.score) || o.themes.some(t => moved(t.score))) : []
  const hidden = c ? (c.pillars.length - pillars.length) + (c.objectives.length - objectives.length) : 0

  return (
    <div className="card">
      <div className="field compare-with">
        <label htmlFor="compare-with">Comparer avec</label>
        <select id="compare-with" value={otherId} onChange={e => setOtherId(e.target.value)}>
          {others.map(a => <option key={a.id} value={a.id}>
            {a.reference} — {a.title} ({a.status}{a.validatedAt ? ` le ${dateFr(a.validatedAt)}` : ''})</option>)}
        </select>
      </div>
      {c && <>
        {c.current.referentialVersion !== c.other.referentialVersion &&
          <p className="muted small">Versions du référentiel différentes : {c.other.referentialVersion} → {c.current.referentialVersion}.</p>}
        <label className="questionnaire-only compare-only">
          <input type="checkbox" checked={onlyMoved} onChange={e => setOnlyMoved(e.target.checked)} /> Écarts seulement</label>
        <table className="compare-scores">
          <caption className="sr-only">Scores des deux évaluations et leur évolution</caption>
          <thead><tr><th scope="col">Score</th><th scope="col">{c.other.reference}</th><th scope="col">{c.current.reference}</th><th scope="col">Évolution</th></tr></thead>
          <tbody>
            <ScoreRow label="Score global" score={c.global} />
            {pillars.map(p => <ScoreRow key={p.pillar} label={`Pilier ${p.pillar}`} score={p.score} />)}
            {objectives.map(o => {
              const themes = o.themes.length > 1 ? o.themes.filter(t => !onlyMoved || moved(t.score)) : []
              return (
                <React.Fragment key={o.id}>
                  <ScoreRow label={`${o.id}. ${o.title}`} score={o.score}
                    toggle={themes.length > 0 ? { open: open.has(o.id), flip: () => flip(o.id) } : undefined} />
                  {open.has(o.id) && themes.map(t => <ScoreRow key={t.theme} sub label={t.theme} score={t.score} />)}
                </React.Fragment>)
            })}
          </tbody>
        </table>
        {onlyMoved && hidden > 0 && (
          <p className="muted small compare-hidden">{hidden} score{hidden > 1 ? 's' : ''} sans évolution masqué{hidden > 1 ? 's' : ''}.{' '}
            <button type="button" className="link-button" onClick={() => setOnlyMoved(false)}>Tout afficher</button></p>)}
        <h3 className="compare-subtitle">Exigences dont la réponse a changé ({c.requirements.length})</h3>
        {c.requirements.length === 0
          ? <p className="muted small">Aucune.</p>
          : <DataTable wrap={false} rows={c.requirements} rowKey={r => r.code} columns={[
            { h: 'Exigence', v: r => <b>{r.code}</b> },
            { h: 'Thématique', cell: 'wide', v: r => r.theme },
            { h: c.other.reference, v: r => r.other },
            { h: c.current.reference, v: r => r.current },
            { h: 'Évolution', cell: 'status', v: r => <span className={tone(r.delta)}>{delta(r.delta)}</span> },
          ]} />}
        <p className="muted small compare-link">
          <Link to={'/assessments/' + c.other.id}>Ouvrir {c.other.reference}</Link></p>
      </>}
    </div>
  )
}
