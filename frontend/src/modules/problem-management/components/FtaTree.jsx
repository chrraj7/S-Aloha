import React from 'react'

let nextId = 1
const newNode = (label = '') => ({ id: 'n' + (nextId++) + '-' + Date.now(), label, gate: 'OR', children: [] })

/** A node of the tree. Defined OUTSIDE FtaTree: declared in its render, it
 * was recreated on every keystroke, React unmounted the field and typing
 * stopped at the first character (M1, review of 2026-10-06). */
function FtaNode({ node, isRoot, onUpdate, onAdd, onRemove }) {
  return (
    <div className={'fta-node' + (node.children.length === 0 && !isRoot ? ' fta-base' : '')}>
      <div className="fta-label">
        {node.children.length > 0 &&
          <button className={'fta-gate ' + node.gate} title="Logic gate: click to toggle AND/OR"
            onClick={() => onUpdate(node, { gate: node.gate === 'OR' ? 'AND' : 'OR' })}>
            {node.gate === 'OR' ? 'OR' : 'AND'}
          </button>}
        <input className="fta-text" value={node.label}
          placeholder={isRoot ? 'Undesired event (top of the tree)' : 'Cause or intermediate event'}
          onChange={e => onUpdate(node, { label: e.target.value })} />
        <button className="btn ghost small" onClick={() => onAdd(node)}>+ cause</button>
        {!isRoot && <button className="btn ghost small" onClick={() => onRemove(node)}>×</button>}
      </div>
      {node.children.map(c =>
        <FtaNode key={c.id} node={c} onUpdate={onUpdate} onAdd={onAdd} onRemove={onRemove} />)}
    </div>
  )
}

/** data = { root: { label, gate, children[] }, rootCause } — fault tree (FTA). */
export default function FtaTree({ data, onChange }) {
  const root = data.root || newNode('Undesired event')
  const set = (patch) => onChange({ ...data, root, ...patch })

  const update = (node, patch) => {
    const walk = n => n.id === node.id ? { ...n, ...patch } : { ...n, children: n.children.map(walk) }
    set({ root: walk(root) })
  }
  const addChild = (node) => update(node, { children: [...node.children, newNode()] })
  const removeNode = (target) => {
    const walk = n => ({ ...n, children: n.children.filter(c => c.id !== target.id).map(walk) })
    set({ root: walk(root) })
  }

  return (
    <div>
      <p className="analysis-intro">
        Fault tree analysis (FTA): start from the undesired event and break down the causes. The gates <b>OR/AND</b> show whether a single cause is enough or whether they must be combined. The leaves (orange edge) are the basic events.
      </p>
      <FtaNode node={root} isRoot onUpdate={update} onAdd={addChild} onRemove={removeNode} />
      <div className="why-root">
        <b>Root cause identified</b>
        <textarea rows={2} className="gap-above-sm" value={data.rootCause || ''}
          onChange={e => set({ rootCause: e.target.value })}
          placeholder="The basic event(s) kept as the root cause." />
      </div>
    </div>
  )
}
