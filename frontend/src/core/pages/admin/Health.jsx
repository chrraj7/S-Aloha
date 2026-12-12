import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr } from '../../fields'
import Notice from '../../components/Notice'
import DataTable from '../../components/DataTable'
import Loading from '../../components/Loading'

const TONE = { OK: 't-done', 'Dégradé': 't-wait', 'Hors service': 't-bad' }

/** Administration → Santé (ADM-20, ADM-21) : état des composants et version déployée. */
export default function Health() {
  const [h, setH] = useState(null)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const load = () => { setBusy(true); api.admin.health().then(setH).catch(e => setError(e.message)).finally(() => setBusy(false)) }
  useEffect(() => { load() }, [])
  if (!h) return error ? <Notice tone="error">{error}</Notice> : <Loading label="Vérification en cours…" lines={5} />
  return (
    <>
      <h1 className="page-title">Santé</h1>
      <p className="page-sub">
        <span className={'badge ' + TONE[h.state]}>{h.state}</span>{' '}
        Version {h.version || 'inconnue'}{h.commit && <> ({h.commit})</>} · {h.environment} · démarrée le {dateTimeFr(h.startedAt)}
      </p>
      {error && <Notice tone="error">{error}</Notice>}
      <DataTable rows={h.components} rowKey={c => c.name} columns={[
        { h: 'Composant', v: c => <b>{c.name}</b> },
        { h: 'État', cell: 'status', v: c => <span className={'badge ' + TONE[c.state]}>{c.state}</span> },
        // Constat 82 : un conteneur ou une fonctionnalité se règle dans Fonctionnalités optionnelles.
        { h: 'Détail', className: 'small', cell: 'wide', v: c => <>{c.message}
          {/^(Conteneur « |Fonctionnalité : )/.test(c.name) && <> <Link to="/admin/features">Fonctionnalités optionnelles</Link></>}</> },
        { h: 'Durée', className: 'small mono', v: c => c.durationMs ? `${Math.round(c.durationMs)} ms` : null },
      ]} />
      <p className="muted small" style={{ marginTop: 12 }}>Vérifié le {dateTimeFr(h.checkedAt)}. Les sondes publiques des orchestrateurs (Docker, Kubernetes) sont distinctes de cette page.</p>
      <button className="btn ghost" onClick={load} disabled={busy}>{busy ? 'Vérification…' : 'Vérifier à nouveau'}</button>
    </>
  )
}
