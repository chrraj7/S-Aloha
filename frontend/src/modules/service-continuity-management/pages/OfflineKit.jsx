// Pratiques › Continuité › Dossier hors ligne (SCM-42) : le dossier de reconstruction d'un périmètre, à garder hors du
// système d'information. Un gestionnaire le télécharge en archive (CSV et textes) ou l'imprime ; chaque production est tracée.
import React, { useEffect, useState } from 'react'
import { ago } from '../config'
import { useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import { dateTimeFr } from '../../../core/fields'
import usePerimeters from '../../../core/usePerimeters'
import DataTable from '../../../core/components/DataTable'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { PreparationSource } from '../components/PreparationPointsSettings'
import { hours } from './ExercisePlan'

/** Le dossier, tel qu'il s'imprime. */
function Kit({ kit }) {
  return (
    <div className="report-body">
      <h2>Dossier de reconstruction hors ligne — « {kit.perimeter} »</h2>
      <p>Produit le {dateTimeFr(kit.producedAt)} par {kit.producedBy}. {kit.reminder}</p>
      {kit.services.length === 0 && <p className="muted">Aucun service En service dans ce périmètre.</p>}
      {kit.services.map(s => (
        <section className="card" key={s.reference}>
          <h3 className="card-title">{s.reference} · {s.title}</h3>
          <p className="muted small">Criticité {s.criticality} · RTO cible : {hours(s.rtoHours) ?? '—'} · RPO cible : {hours(s.rpoHours) ?? '—'} · responsable : {s.owner ?? '—'} ·
            durée estimée : {s.estimatedHours == null ? 'incomplète' : hours(s.estimatedHours)}</p>
          {s.cycle.length > 0 && <p>Cycle de dépendances : {s.cycle.join(', ')} partagent la vague {s.items.find(i => i.inCycle)?.wave}, sans ordre entre eux.</p>}
          <DataTable compact caption={`Plan de reconstruction de ${s.title}`} rows={s.items} rowKey={i => i.reference + i.wave} columns={[
            { h: 'Vague', className: 'c-num', v: i => i.inCycle ? `${i.wave} (cycle)` : i.wave },
            { h: 'CI', rowHeader: true, v: i => `${i.reference} ${i.title}` },
            { h: 'Type', v: i => i.ciType },
            { h: 'Durée', v: i => hours(i.rebuildHours) ?? '—' },
            { h: 'Procédure', v: i => i.procedure ?? '—' },
            { h: 'Site de secours', v: i => i.recoverySite ?? '—' },
            { h: 'Propriétaire', v: i => i.owner ?? '—' },
          ]} />
        </section>))}
      {kit.procedures.length > 0 && <section className="card">
        <h3 className="card-title">Procédures</h3>
        {kit.procedures.map(a => <article key={a.reference}><h4>{a.reference} — {a.title}</h4><pre className="kit-text">{a.content}</pre></article>)}
      </section>}
      <section className="card">
        <h3 className="card-title">Points de préparation, tenus sur « {kit.preparationHolder} »</h3>
        <DataTable compact caption="Points de préparation" rows={kit.points} rowKey={p => p.reference + p.title} columns={[
          { h: 'Réf.', v: p => p.reference || '—' },
          { h: 'Point', rowHeader: true, v: p => <>{p.title}{p.description && <div className="muted small">{p.description}</div>}</> },
          { h: 'État', v: p => <>{p.state}{p.reason && <div className="muted small">{p.reason}</div>}</> },
          { h: 'Responsable', v: p => p.owner ?? '—' },
          { h: 'Articles', v: p => p.articles.join(', ') || '—' },
          ...(kit.notesIncluded ? [{ h: 'Mention', v: p => p.note ?? '—' }] : []),
        ]} />
        {kit.preparationArticles.map(a => <article key={a.reference}><h4>{a.reference} — {a.title}</h4><pre className="kit-text">{a.content}</pre></article>)}
        <PreparationSource source={kit.source} />
      </section>
    </div>
  )
}

export default function OfflineKit() {
  const [params, setParams] = useSearchParams()
  const perimeters = usePerimeters().filter(p => ['Admin', 'Manager'].includes(p.role))
  const perimeter = params.get('perimeter') ?? (perimeters[0] ? String(perimeters[0].id) : '1')
  const [state, setState] = useState(null)
  const [kit, setKit] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const load = () => api.continuity.offlineKit(perimeter).then(setState, e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { setState(null); setKit(null); setMsg(null); load() }, [perimeter])

  const produce = action => {
    setBusy(true); setMsg(null)
    action().then(load).then(() => setMsg({ ok: true, text: 'Dossier produit : cette production est tracée. À conserver hors ligne, en lieu sûr.' }))
      .catch(e => setMsg({ ok: false, text: e.message })).finally(() => setBusy(false))
  }
  const last = state?.last
  return (
    <>
      <div className="report-head no-print">
        <div>
          <h1 className="page-title">Dossier hors ligne</h1>
          <p className="page-sub">Ce qu’il faut pour reconstruire quand Tafarina lui-même ne répond plus : plans de reconstruction, procédures, responsables, points de préparation.</p>
        </div>
        {perimeters.length > 1 && <div className="report-export">
          <select aria-label="Périmètre" value={perimeter} onChange={e => setParams({ perimeter: e.target.value }, { replace: true })}>
            {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </div>}
      </div>
      <div className="no-print"><Notice msg={msg} /></div>
      {!state ? !msg && <Loading lines={4} /> : (
        <div className="card no-print">
          <Notice tone="warn">{state.reminder}</Notice>
          <p>{last.producedAt
            ? <>Dernier dossier produit le {dateTimeFr(last.producedAt)} par {last.producedBy}, {ago(last.ageDays)}.{' '}
              {last.overdue && <b>Au-delà de {last.maxDays} jours : à produire de nouveau.</b>}</>
            : 'Aucun dossier n’a encore été produit pour ce périmètre.'}</p>
          <div className="actions">
            <button type="button" className="btn" disabled={busy} onClick={() => produce(() => api.continuity.offlineKitArchive(perimeter))}>Télécharger l’archive</button>
            <button type="button" className="btn ghost" disabled={busy} onClick={() => produce(() => api.continuity.offlineKitContent(perimeter).then(setKit))}>Préparer l’impression</button>
            {kit && <button type="button" className="btn ghost" onClick={() => window.print()}>Imprimer</button>}
          </div>
          <p className="muted small">L’archive réunit des fichiers CSV, ouverts tels quels par un tableur, et le texte des procédures. Chaque production est tracée — périmètre, date, auteur —, jamais le fichier.</p>
        </div>
      )}
      {kit && <Kit kit={kit} />}
    </>
  )
}
