import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr } from '../../fields'
import Notice from '../../components/Notice'
import DataTable from '../../components/DataTable'
import Loading from '../../components/Loading'

const TONE = { OK: 't-done', 'Degraded': 't-wait', 'Out of service': 't-bad' }

/** Administration → Santé (ADM-20, ADM-21) : état des composants et version déployée. */
export default function Health() {
  const [h, setH] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const load = () => { setBusy(true); api.admin.health().then(setH).catch(e => setError(e.message)).finally(() => setBusy(false)) }
  useEffect(() => { load() }, [])
  if (!h) return error ? <Notice tone="error">{error}</Notice> : <Loading label="Check in progress…" lines={5} />
  return (
    <>
      <h1 className="page-title">Health</h1>
      <p className="page-sub">
        <span className={'badge ' + TONE[h.state]}>{h.state}</span>{' '}
        Version {h.version || 'unknown'}{h.commit && <> ({h.commit})</>} · {h.environment} · started on {dateTimeFr(h.startedAt)}
      </p>
      {error && <Notice tone="error">{error}</Notice>}
      <DataTable rows={h.components} rowKey={c => c.name} columns={[
        { h: 'Component', v: c => <b>{c.name}</b> },
        { h: 'State', cell: 'status', v: c => <span className={'badge ' + TONE[c.state]}>{c.state}</span> },
        // Constat 82 : un conteneur ou une fonctionnalité se règle dans Fonctionnalités optionnelles.
        { h: 'Details', className: 'small', cell: 'wide', v: c => <>{c.message}
          {/^(Container “|Feature: )/.test(c.name) && <> <Link to="/admin/features">Optional features</Link></>}</> },
        { h: 'Duration', className: 'small mono', v: c => c.durationMs ? `${Math.round(c.durationMs)} ms` : null },
      ]} />
      <p className="muted small gap-above-md">Checked on {dateTimeFr(h.checkedAt)}. The public probes of orchestrators (Docker, Kubernetes) are separate from this page.</p>
      <button className="btn ghost" onClick={load} disabled={busy}>{busy ? 'Checking…' : 'Check again'}</button>
    </>
  )
}
