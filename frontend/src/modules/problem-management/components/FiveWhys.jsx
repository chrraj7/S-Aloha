import React, { useId } from 'react'

/** data = { problem: string, whys: string[], rootCause: string } */
export default function FiveWhys({ data, onChange }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const whys = data.whys || ['']
  const set = (patch) => onChange({ ...data, ...patch })
  const setWhy = (i, v) => set({ whys: whys.map((w, idx) => idx === i ? v : w) })

  return (
    <div>
      <div className="field">
        <label htmlFor={fid + '-1'}>Problem statement</label>
        <input id={fid + '-1'} value={data.problem || ''} onChange={e => set({ problem: e.target.value })}
          placeholder="What happened, concretely?" />
      </div>
      <div className="why-chain">
        {whys.map((w, i) => (
          <React.Fragment key={i}>
            {i > 0 && <div className="why-connector"><div /></div>}
            <div className="why-step">
              <div className="why-num">{i + 1}</div>
              <div className="why-body">
                <label htmlFor={fid + '-pourquoi-' + i}>Why? (level {i + 1})</label>
                <input id={fid + '-pourquoi-' + i} value={w} onChange={e => setWhy(i, e.target.value)}
                  placeholder={'Cause of level ' + (i + 1)} />
              </div>
            </div>
          </React.Fragment>
        ))}
      </div>
      <div className="whys-actions">
        {whys.length < 7 && <button className="btn ghost small" onClick={() => set({ whys: [...whys, ''] })}>+ Add a why</button>}
        {whys.length > 1 && <button className="btn ghost small" onClick={() => set({ whys: whys.slice(0, -1) })}>− Remove the last one</button>}
      </div>
      <div className="why-root">
        <b>Root cause identified</b>
        <textarea rows={2} className="gap-above-sm" value={data.rootCause || ''}
          onChange={e => set({ rootCause: e.target.value })}
          placeholder="The fundamental cause, once the chain of whys is exhausted." />
      </div>
    </div>
  )
}
