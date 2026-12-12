import React, { useState } from 'react'

const DEFAULT_CATS = ['Manpower', 'Method', 'Machine', 'Material', 'Milieu', 'Measurement']

/** data = { categories: { [nom]: string[] }, rootCause: string } */
export default function Ishikawa({ data, onChange }) {
  const cats = data.categories || Object.fromEntries(DEFAULT_CATS.map(c => [c, []]))
  const [drafts, setDrafts] = useState({})
  const set = (patch) => onChange({ ...data, categories: cats, ...patch })

  const addCause = (cat) => {
    const v = (drafts[cat] || '').trim()
    if (!v) return
    set({ categories: { ...cats, [cat]: [...cats[cat], v] } })
    setDrafts({ ...drafts, [cat]: '' })
  }
  const removeCause = (cat, i) =>
    set({ categories: { ...cats, [cat]: cats[cat].filter((_, idx) => idx !== i) } })

  return (
    <div>
      <p className="analysis-intro">
        Ishikawa diagram (6M): sort the possible causes by family, then bring out the root cause.
      </p>
      <div className="fishbone">
        {Object.keys(cats).map(cat => (
          <div className="fish-cat" key={cat}>
            <h4>{cat}</h4>
            <ul>
              {cats[cat].map((c, i) => (
                <li key={i}>{c}<button onClick={() => removeCause(cat, i)} title="Remove">×</button></li>
              ))}
            </ul>
            <div className="fish-add">
              <input value={drafts[cat] || ''} placeholder="Add a cause…"
                onChange={e => setDrafts({ ...drafts, [cat]: e.target.value })}
                onKeyDown={e => e.key === 'Enter' && addCause(cat)} />
              <button className="btn small" onClick={() => addCause(cat)}>+</button>
            </div>
          </div>
        ))}
      </div>
      <div className="why-root">
        <b>Root cause identified</b>
        <textarea rows={2} className="gap-above-sm" value={data.rootCause || ''}
          onChange={e => set({ rootCause: e.target.value })}
          placeholder="Summary: the fundamental cause(s) kept." />
      </div>
    </div>
  )
}
