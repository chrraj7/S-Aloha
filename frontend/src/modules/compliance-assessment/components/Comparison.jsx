import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateFr } from '../../../core/fields'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

const pct = p => (p === null || p === undefined ? '—' : `${p.toLocaleString('en-GB')} %`)
const delta = d => (d === null || d === undefined ? '—' : `${d > 0 ? '+' : ''}${d.toLocaleString('en-GB')}`)
// Change in a score: a rise in green, a fall in red (classes `.delta.is-up`, `.delta.is-down`).
const tone = d => (d > 0 ? 'delta is-up' : d < 0 ? 'delta is-down' : 'delta')

/** A score has moved between the two assessments (a score missing on one side or identical does not count). */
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
 * NIS-09: comparison with another assessment of the same perimeter — change in
 * scores by pillar, objective and theme, and requirements whose answer has changed.
 */
export default function Comparison({ assessment }) {
  const [others, setOthers] = useState(null)
  const [otherId, setOtherId] = useState('')
  const [c, setC] = useState(null)
  const [error, setError] = useState('')
  // Design audit, A45: most rows have not moved; only the differences are shown first, and the
  // themes of an objective expand on demand, as in the questionnaire.
  const [onlyMoved, setOnlyMoved] = useState(true)
  const [open, setOpen] = useState(() => new Set())
  const flip = id => setOpen(s => { const n = new Set(s); if (n.has(id)) n.delete(id); else n.add(id); return n })

  useEffect(() => {
    api.assessments.list().then(list => {
      const same = list.filter(a => a.id !== assessment.id && a.perimeterId === assessment.perimeterId)
        .sort((a, b) => (b.validatedAt ?? b.createdAt).localeCompare(a.validatedAt ?? a.createdAt))
      setOthers(same)
      // By default: the most recent validated one, otherwise the most recent.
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
  if (others.length === 0) return <div className="card"><p className="muted">No other assessment of this perimeter to compare.</p></div>

  const pillars = c ? c.pillars.filter(p => !onlyMoved || moved(p.score)) : []
  const objectives = c ? c.objectives.filter(o => !onlyMoved || moved(o.score) || o.themes.some(t => moved(t.score))) : []
  const hidden = c ? (c.pillars.length - pillars.length) + (c.objectives.length - objectives.length) : 0

  return (
    <div className="card">
      <div className="field compare-with">
        <label htmlFor="compare-with">Compare with</label>
        <select id="compare-with" value={otherId} onChange={e => setOtherId(e.target.value)}>
          {others.map(a => <option key={a.id} value={a.id}>
            {a.reference} — {a.title} ({a.status}{a.validatedAt ? ` on ${dateFr(a.validatedAt)}` : ''})</option>)}
        </select>
      </div>
      {c && <>
        {c.current.referentialVersion !== c.other.referentialVersion &&
          <p className="muted small">Different framework versions: {c.other.referentialVersion} → {c.current.referentialVersion}.</p>}
        <label className="questionnaire-only compare-only">
          <input type="checkbox" checked={onlyMoved} onChange={e => setOnlyMoved(e.target.checked)} /> Gaps only</label>
        <table className="compare-scores">
          <caption className="sr-only">Scores of both assessments and their trend</caption>
          <thead><tr><th scope="col">Score</th><th scope="col">{c.other.reference}</th><th scope="col">{c.current.reference}</th><th scope="col">Trend</th></tr></thead>
          <tbody>
            <ScoreRow label="Overall score" score={c.global} />
            {pillars.map(p => <ScoreRow key={p.pillar} label={`Pillar ${p.pillar}`} score={p.score} />)}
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
          <p className="muted small compare-hidden">{hidden} score{hidden > 1 ? 's' : ''} without change hidden{hidden > 1 ? 's' : ''}.{' '}
            <button type="button" className="link-button" onClick={() => setOnlyMoved(false)}>Show all</button></p>)}
        <h3 className="compare-subtitle">Requirements whose answer has changed ({c.requirements.length})</h3>
        {c.requirements.length === 0
          ? <p className="muted small">None.</p>
          : <DataTable wrap={false} rows={c.requirements} rowKey={r => r.code} columns={[
            { h: 'Requirement', v: r => <b>{r.code}</b> },
            { h: 'Theme', cell: 'wide', v: r => r.theme },
            { h: c.other.reference, v: r => r.other },
            { h: c.current.reference, v: r => r.current },
            { h: 'Trend', cell: 'status', v: r => <span className={tone(r.delta)}>{delta(r.delta)}</span> },
          ]} />}
        <p className="muted small compare-link">
          <Link to={'/assessments/' + c.other.id}>Open {c.other.reference}</Link></p>
      </>}
    </div>
  )
}
