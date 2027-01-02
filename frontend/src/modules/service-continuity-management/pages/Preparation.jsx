// Pratiques › Continuité › Préparation (SCM-41) : l'état des points de préparation d'un périmètre — celui qu'il tient,
// ou celui de l'organisation, qu'il suit. Ses gestionnaires le lisent ; ceux du périmètre qui tient l'état le tiennent.
import React, { useEffect, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import { calendarFr, numberFr } from '../../../core/fields'
import usePerimeters from '../../../core/usePerimeters'
import DataTable from '../../../core/components/DataTable'
import DirectoryPicker from '../../../core/components/DirectoryPicker'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { Kpi } from '../../../core/pages/reporting/charts'
import { PreparationSource } from '../components/PreparationPointsSettings'

const TONES = { 'À faire': 't-new', 'Prêt': 't-done', 'À revoir': 't-wait', 'Sans objet': 't-closed' }
const STATUSES = ['À faire', 'Prêt', 'Sans objet']
const name = p => (p.reference ? `${p.reference} · ` : '') + p.title

/** Les références d'articles saisies, résolues en identifiants ; une référence inconnue est refusée avant l'envoi. */
async function resolveArticles(text) {
  const refs = text.split(/[\s,;]+/).map(r => r.trim().toUpperCase()).filter(Boolean)
  const ids = []
  for (const ref of refs) {
    const hit = (await api.knowledge.list({ q: ref })).find(a => a.reference.toUpperCase() === ref)
    if (!hit) throw new Error(`Article ${ref} introuvable.`)
    ids.push(hit.id)
  }
  return ids
}

function PointForm({ point, busy, onSave, onCancel }) {
  const [f, setF] = useState({
    status: point.status, reason: point.reason ?? '', note: point.note ?? '', articles: point.articles.filter(a => !a.hidden).map(a => a.reference).join(', '),
    owner: point.ownerId ? { type: point.ownerType, id: point.ownerId, displayName: point.ownerDisplayName } : null, reviewed: false,
  })
  const submit = e => {
    e.preventDefault()
    onSave({
      status: f.status, reason: f.reason, note: f.note, reviewed: f.reviewed || undefined,
      ownerType: f.owner?.type ?? 'User', ownerId: f.owner?.id ?? '', ownerDisplayName: f.owner?.displayName ?? '',
    }, point.sensitive ? '' : f.articles)
  }
  return (
    <form className="card" onSubmit={submit} aria-label={`Tenir le point ${point.title}`}>
      <h2 className="card-title">{name(point)}</h2>
      {point.description && <p className="muted small">{point.description}</p>}
      <div className="form-grid">
        <div className="field">
          <label htmlFor="prep-etat">État</label>
          <select id="prep-etat" value={f.status} onChange={e => setF({ ...f, status: e.target.value })}>
            {STATUSES.map(s => <option key={s}>{s}</option>)}
          </select>
        </div>
        <div className="field">
          <span className="field-label">Responsable</span>
          {f.owner ? <span>{f.owner.displayName} <button type="button" className="btn ghost small danger" onClick={() => setF({ ...f, owner: null })}>Retirer</button></span>
            : <DirectoryPicker onPick={owner => setF({ ...f, owner })} label="Désigner le responsable" placeholder="Utilisateur ou groupe…" />}
        </div>
        {f.status === 'Sans objet' && <div className="field full">
          <label htmlFor="prep-motif">Motif</label>
          <input id="prep-motif" required maxLength="500" value={f.reason} onChange={e => setF({ ...f, reason: e.target.value })} />
        </div>}
        {f.status === 'Prêt' && <>
          {!point.sensitive && <div className="field full">
            <label htmlFor="prep-articles">Articles de connaissance Publiés</label>
            <input id="prep-articles" value={f.articles} onChange={e => setF({ ...f, articles: e.target.value })} placeholder="KB-2026-0012, KB-2026-0031" aria-describedby="prep-articles-aide" />
            <small className="field-hint" id="prep-articles-aide">Leurs références, séparées par des virgules. Ils disent où se trouve l’élément et comment s’en servir.</small>
          </div>}
          <div className="field full">
            <label htmlFor="prep-mention">Mention</label>
            <textarea id="prep-mention" rows="2" maxLength="500" value={f.note} onChange={e => setF({ ...f, note: e.target.value })} aria-describedby="prep-mention-aide" />
            <small className="field-hint" id="prep-mention-aide">Lue des seuls gestionnaires. {point.sensitive && 'Point sensible : sa preuve ne se publie pas, la mention seule la porte. '}
              Jamais un secret : ni mot de passe ni clé.</small>
          </div>
          {point.status === 'Prêt' && <div className="field full">
            <label className="check"><input type="checkbox" checked={f.reviewed} onChange={e => setF({ ...f, reviewed: e.target.checked })} /> Revu aujourd’hui : la revue annuelle repart de ce jour</label>
          </div>}
        </>}
      </div>
      <div className="actions">
        <button className="btn" disabled={busy}>Enregistrer l’état</button>
        <button type="button" className="btn ghost" onClick={onCancel}>Annuler</button>
      </div>
    </form>
  )
}

export default function Preparation() {
  const [params, setParams] = useSearchParams()
  const perimeters = usePerimeters().filter(p => ['Admin', 'Manager'].includes(p.role))
  // Par défaut l'organisation ; qui ne la gère pas ouvre son premier périmètre géré.
  const perimeter = params.get('perimeter') ?? (perimeters.length > 0 && !perimeters.some(p => p.id === 1) ? String(perimeters[0].id) : '')
  const [data, setData] = useState(null)
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  const [open, setOpen] = useState(null)
  const load = () => api.continuity.preparation(perimeter).then(setData, e => setMsg({ ok: false, text: e.message }))
  useEffect(() => { setData(null); setMsg(null); setOpen(null); load() }, [perimeter])

  const save = async (dto, articles) => {
    setBusy(true); setMsg(null)
    try {
      await api.continuity.savePreparation(open, data.perimeter.id, { ...dto, articleIds: await resolveArticles(articles) })
      await load()
      setOpen(null); setMsg({ ok: true, text: 'État enregistré.' })
    } catch (e) { setMsg({ ok: false, text: e.message }) } finally { setBusy(false) }
  }
  const rate = data?.rate
  const edited = data?.points.find(p => p.pointId === open)
  return (
    <>
      <div className="report-head">
        <div>
          <h1 className="page-title">Préparation</h1>
          <p className="page-sub">Ce qui se prépare à froid pour reconstruire : savoir joindre les bonnes personnes, retrouver un média d’installation, ouvrir un compte de secours.</p>
        </div>
        {perimeters.length > 1 && <div className="report-export">
          <select aria-label="Périmètre" value={perimeter} onChange={e => setParams(e.target.value ? { perimeter: e.target.value } : {}, { replace: true })}>
            {perimeters.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
          </select>
        </div>}
      </div>
      <Notice msg={msg} />
      {!data ? !msg && <Loading lines={6} /> : (
        <div className="report-body">
          {data.follows && <Notice tone="info">« {data.perimeter.name} » suit l’état de préparation de l’organisation, tenu sur « {data.holder.name} »
            {data.canEdit ? ' : ouvrez ce périmètre pour le tenir.' : ' par ses gestionnaires.'}</Notice>}
          <div className="kpi-row">
            <Kpi value={rate.percent == null ? '—' : numberFr(rate.percent)} suffix={rate.percent == null ? '' : ' %'} label="Taux de préparation" sub={`${rate.ready} point(s) prêt(s) et à jour sur ${rate.total}, hors sans objet`} />
            <Kpi value={data.points.filter(p => p.effective === 'À revoir').length} label="À revoir" sub="Revue annuelle passée, ou articles archivés ou en revue échue"
              alert={data.points.some(p => p.effective === 'À revoir') ? 'Des points sortent du taux' : null} />
            <Kpi value={data.points.filter(p => p.effective === 'À faire').length} label="À faire" />
          </div>
          {edited && !data.follows && <PointForm key={edited.pointId} point={edited} busy={busy} onSave={save} onCancel={() => setOpen(null)} />}
          <DataTable caption="Points de préparation" rows={data.points} rowKey={p => p.pointId} rowClass={p => (p.pointId === open ? 'is-open' : undefined)} columns={[
            // #801 : en 1024 px, le responsable et l'échéance passent sous le thème (`fold`) : le tableau tient dans sa carte.
            { h: 'Thème', v: p => p.theme },
            { h: 'Point', rowHeader: true, v: p => <>{name(p)}{p.sensitive && <> <span className="badge t-wait">Sensible</span></>}
              {p.description && <div className="muted small">{p.description}</div>}</> },
            { h: 'État', v: p => <><span className={'badge ' + TONES[p.effective]}>{p.effective}</span>
              {p.toReviewWhy && <div className="muted small">{p.toReviewWhy}</div>}{p.reason && <div className="muted small">{p.reason}</div>}</> },
            { h: 'Responsable', fold: true, v: p => p.ownerDisplayName ?? '—' },
            { h: 'Preuve', v: p => <>
              {p.articles.map((a, i) => a.hidden ? <div key={`masque-${i}`} className="muted">{a.title}</div>
                : <div key={a.id}><Link to={`/knowledge/${a.id}`}>{a.reference}</Link> {a.title}{!a.usable && <span className="muted small"> — {a.status === 'Publié' ? 'revue échue' : a.status}</span>}</div>)}
              {p.note ? <div>{p.note}</div> : p.hasNote && <div className="muted small">Mention lue des gestionnaires de « {data.holder.name} »</div>}
              {p.articles.length === 0 && !p.hasNote && '—'}</> },
            { h: 'À revoir le', fold: true, v: p => p.reviewDueOn ? calendarFr(p.reviewDueOn) : '—' },
            { h: 'Action', hidden: true, cell: 'actions', v: p => data.canEdit && !data.follows && (
              <button type="button" className="btn ghost small" aria-label={`Tenir ${p.title}`} onClick={() => setOpen(p.pointId)}>Tenir</button>) },
          ]} />
          <PreparationSource source={data.source} />
        </div>
      )}
    </>
  )
}
