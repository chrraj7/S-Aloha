// Pilotage › Capacité de reconstruction (F20, étape 1e) : le poste de pilotage — indice et objectif (SCM-35), répartition
// des services par niveau (SCM-34), priorités, gain d'indice et simulation (SCM-31, SCM-36), relu toutes les 60 secondes
// tant que la page est à l'écran (SCM-26), puis l'évolution relevée chaque lundi (SCM-32) ; les opérations en cours, exercices
// et activations réelles, avec leur avancement et leur reprise projetée (SCM-25) ; les preuves, éprouvées depuis 12 mois, tenues
// dans le RTO cible ou à confirmer (SCM-37) ; les périmètres exercés en crise depuis 12 mois (SCM-21) ; les constats sans suite
// et les suites en retard (SCM-07) ; à côté du calculé, le déclaré de la dernière évaluation NIS 2 validée (NIS-10).
import React, { useCallback, useEffect, useState } from 'react'
import { ago } from '../config'
import { Link, useSearchParams } from 'react-router-dom'
import { api, getUser } from '../../../api'
import { calendarFr, dateFr, dateTimeFr, numberFr, timeFr, todayIso } from '../../../core/fields'
import usePerimeters, { perimeterName } from '../../../core/usePerimeters'
import DataTable from '../../../core/components/DataTable'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import { HBars, Kpi } from '../../../core/pages/reporting/charts'
import CapacityHistory from './CapacityHistory'
import useLive from '../../../core/useLive'

export const PERIOD_MS = 60_000
const CRITICALITIES = ['Élevée', 'Moyenne', 'Faible']
const CRITICALITY_TONE = { 'Élevée': 't-bad', Moyenne: 't-wait', Faible: 't-closed' }
const LEVEL_TONE = ['t-bad', 't-wait', 't-wait', 't-progress', 't-done', 't-done']
const plural = (n, one, many) => `${n} ${n > 1 ? many : one}`
const signed = n => (n > 0 ? '+' : n < 0 ? '−' : '') + numberFr(Math.abs(n))
const hours = h => h == null ? null : `${numberFr(h)} h`
const Level = ({ level, name }) => <span className={'badge ' + LEVEL_TONE[level]}>{level} · {name}</span>

/** SCM-30, SCM-25 : les opérations en cours du champ, chacune vers son tableau de conduite. */
function Operations({ operations }) {
  return (
    <section className="card" aria-label="Opérations en cours">
      <h2 className="card-title tight">Opérations en cours</h2>
      <p className="muted small">Exercices et activations réelles partis et non terminés. La reprise projetée est celle du dernier service visé encore à reprendre.</p>
      {operations.length === 0 ? <p className="muted">Aucune opération en cours.</p> : (
        <DataTable compact caption="Opérations en cours" rows={operations} rowKey={o => o.id} columns={[
          { h: 'Opération', rowHeader: true, v: o => <Link to={`/continuity/exercises/${o.id}`}>{o.reference} {o.title}</Link> },
          { h: 'Nature', v: o => o.real ? <span className="badge t-bad">Activation réelle</span> : o.format },
          { h: 'Départ', v: o => o.startedAt ? dateTimeFr(o.startedAt) : '' },
          { h: 'Avancement', v: o => `${o.done} / ${plural(o.total, 'étape', 'étapes')}` },
          { h: 'Services repris', v: o => <>{o.recovered} / {o.aimed}{o.atRisk > 0 && <b> · {o.atRisk} en risque ou dépassé(s)</b>}</> },
          { h: 'Reprise projetée', v: o => o.projectedAt ? `${o.incomplete ? 'au plus tôt ' : ''}${dateTimeFr(o.projectedAt)}` : <span className="muted">—</span> },
        ]} />)}
    </section>
  )
}

/** SCM-30, SCM-37 : les preuves du champ ; chaque service dont la preuve est à confirmer mène à sa fiche. */
function Proofs({ proofs, services }) {
  const toConfirm = services.filter(s => s.proofToConfirm)
  return (
    <p className="card-help">
      <b>Preuves</b> : {proofs.proven} service(s) éprouvé(s) depuis 12 mois sur {proofs.expected} doté(s) d’un RTO cible
      {proofs.proven > 0 && `, dont ${proofs.withinRto} dans le RTO cible`} ;{' '}
      {toConfirm.length === 0 ? 'aucune preuve à confirmer' : <>
        {plural(toConfirm.length, 'preuve à confirmer', 'preuves à confirmer')} :{' '}
        {toConfirm.map((s, k) => <React.Fragment key={s.id}>{k > 0 && ', '}<Link to={'/services/' + s.id}>{s.reference} {s.title}</Link></React.Fragment>)}
      </>}.
    </p>
  )
}

/** SCM-30, SCM-21 : les périmètres du champ exercés en crise depuis 12 mois ; chacun des autres mène à son programme annuel. */
function Crises({ crises }) {
  return (
    <p className="card-help">
      <b>Crise</b> : {crises.exercised} périmètre(s) exercé(s) en crise depuis 12 mois sur {crises.perimeters}
      {crises.missing.length > 0 && <> ; sans Crise réalisée depuis 12 mois :{' '}
        {crises.missing.map((p, k) => <React.Fragment key={p.id}>{k > 0 && ', '}
          <Link to={`/continuity/programme?perimeter=${p.id}`}>{p.name}</Link> ({p.lastCrisisOn ? `dernière le ${calendarFr(p.lastCrisisOn)}` : 'jamais'})
        </React.Fragment>)}
      </>}.
    </p>
  )
}

/**
 * SCM-30, SCM-07 : les constats sans suite, chaque exercice qui en porte vers sa fiche, et les suites en retard, chaque
 * amélioration vers la sienne.
 */
function Findings({ findings }) {
  return (
    <p className="card-help">
      <b>Constats</b> :{' '}
      {findings.open === 0 ? 'aucun constat sans suite' : <>
        {findings.open} constat(s) sans suite :{' '}
        {findings.exercises.map((e, k) => <React.Fragment key={e.id}>{k > 0 && ', '}
          <Link to={'/continuity/exercises/' + e.id}>{e.reference} {e.title}</Link> ({e.open})
        </React.Fragment>)}
      </>} ;{' '}
      {findings.late === 0 ? 'aucune suite en retard' : <>
        {findings.late} suite(s) en retard :{' '}
        {findings.improvements.map((i, k) => <React.Fragment key={i.hidden ? 'masquée-' + k : i.id}>{k > 0 && ', '}
          {/* PER-08 : une amélioration d'un périmètre qu'on ne voit pas est comptée, sans nom, sans échéance ni lien. */}
          {i.hidden ? i.title : <><Link to={'/improvements/' + i.id}>{i.reference} {i.title}</Link> (échéance le {calendarFr(i.dueDate)})</>}
        </React.Fragment>)}
      </>}.
    </p>
  )
}

/**
 * SCM-30, NIS-10 : à côté du calculé, le déclaré — par périmètre du champ, sa dernière évaluation NIS 2 validée, vers sa fiche,
 * et les scores de ses thématiques de continuité, de crise et d'exercices, dans l'ordre que l'API leur donne.
 */
function Declared({ declared }) {
  const themes = declared.find(d => d.assessment)?.themes.map(t => t.theme) ?? []
  const score = t => t.percent == null
    ? <span className="muted">{t.applicable === 0 ? 'sans exigence' : 'non noté'}</span>
    : <>{numberFr(t.percent, 1)} %<span className="muted small"> ({t.rated} / {t.applicable})</span></>
  return (
    <section className="card" aria-label="Déclaré">
      <h2 className="card-title tight">Déclaré</h2>
      <p className="muted small">Scores des thématiques de la dernière évaluation NIS 2 validée de chaque périmètre, sur les exigences figées à sa validation, entre parenthèses les exigences notées sur celles de la thématique.</p>
      <DataTable compact caption="Déclaré de la dernière évaluation NIS 2 validée" rows={declared} rowKey={d => d.perimeterId}
        empty="Aucun périmètre dans ce champ." columns={[
          { h: 'Périmètre', rowHeader: true, v: d => d.perimeterName },
          { h: 'Évaluation validée', v: d => d.assessment
            ? <><Link to={'/assessments/' + d.assessment.id}>{d.assessment.reference} {d.assessment.title}</Link>
              {d.assessment.validatedAt && <span className="muted small"> · validée le {dateFr(d.assessment.validatedAt)}</span>}</>
            : <span className="muted">Aucune évaluation validée</span> },
          ...themes.map((theme, k) => ({ key: 'theme' + k, h: theme, v: d => d.assessment ? score(d.themes[k]) : <span className="muted">—</span> })),
        ]} />
    </section>
  )
}

/** L'objectif d'un périmètre (SCM-35) : où l'on en est face à lui, et le formulaire qui le fixe ou le retire. */
function Target({ perimeter, name, target, onChanged }) {
  // Les champs partent de l'objectif lu, et le suivent quand il change (autre périmètre, relecture après une écriture).
  const [index, setIndex] = useState(target ? String(target.index) : '')
  const [dueOn, setDueOn] = useState(target ? target.dueOn.slice(0, 10) : '')
  const [msg, setMsg] = useState(null)
  const [busy, setBusy] = useState(false)
  useEffect(() => { setIndex(target ? String(target.index) : ''); setDueOn(target ? target.dueOn.slice(0, 10) : '') }, [perimeter, target?.index, target?.dueOn])
  useEffect(() => { setMsg(null) }, [perimeter])

  const act = (call, done) => {
    setBusy(true); setMsg(null)
    call().then(() => { setMsg({ ok: true, text: done }); return onChanged() }).catch(e => setMsg({ ok: false, text: e.message })).finally(() => setBusy(false))
  }
  const save = e => {
    e.preventDefault()
    act(() => api.continuity.setTarget(perimeter, { index: Number(index), dueOn }), 'Objectif enregistré.')
  }
  const remove = () => confirmAction({
    title: `Retirer l’objectif de « ${name} » ?`, body: 'L’indice reste calculé ; il ne sera plus comparé à un objectif.', confirmLabel: 'Retirer l’objectif',
  }).then(ok => ok && act(() => api.continuity.removeTarget(perimeter), 'Objectif retiré.'))

  return (
    <section className="card" aria-label="Objectif">
      <h2 className="card-title">Objectif de « {name} »</h2>
      {target ? (
        <p>
          Indice visé : <b>{target.index}</b> pour le {calendarFr(target.dueOn)}{' '}
          <span className={'badge ' + (target.reached ? 't-done' : target.overdue ? 't-bad' : 't-progress')}>
            {target.reached ? 'Atteint' : target.overdue ? 'En retard' : 'En cours'}</span>
          {target.gap != null && <> · écart : {signed(target.gap)} {Math.abs(target.gap) > 1 ? 'points' : 'point'}</>}
          <span className="muted small"> · fixé par {target.updatedBy} le {dateTimeFr(target.updatedAt)}</span>
        </p>
      ) : <p className="muted">Aucun objectif fixé pour ce périmètre.</p>}
      <form className="inline-form" onSubmit={save}>
        <label>Indice visé <input type="number" min="1" max="100" step="1" required value={index} onChange={e => setIndex(e.target.value)} /></label>
        <label>Échéance <input type="date" min={todayIso()} required value={dueOn} onChange={e => setDueOn(e.target.value)} /></label>
        <button className="btn" disabled={busy}>{target ? 'Modifier l’objectif' : 'Fixer l’objectif'}</button>
        {target && <button type="button" className="btn ghost" disabled={busy} onClick={remove}>Retirer</button>}
      </form>
      <Notice msg={msg} />
    </section>
  )
}

/** Résultat d'une simulation (SCM-36) : l'indice qu'on obtiendrait, et l'écart à l'objectif. Rien n'est enregistré. */
function Simulation({ result, error, count, onClear }) {
  return (
    <div className="notice info" role="status">
      {error ? <>Simulation impossible : {error} </> : !result ? <>Simulation en cours… </> : <>
        <b>Simulation</b> ({plural(count, 'service porté à un autre niveau', 'services portés à un autre niveau')}) : indice {result.index ?? '—'} → <b>{result.simulatedIndex ?? '—'}</b>
        {result.gain != null && <> ({signed(result.gain)})</>}
        {result.target && <> ; écart à l’objectif de {result.target.index} : {signed(result.target.gap)} → <b>{signed(result.target.simulatedGap)}</b></>}
        . Rien n’est enregistré.{' '}
      </>}
      <button type="button" className="btn ghost small" onClick={onClear}>Effacer la simulation</button>
    </div>
  )
}

export default function ReconstructionCapacity() {
  const [params, setParams] = useSearchParams()
  const perimeter = params.get('perimeter') ?? ''
  const criticality = CRITICALITIES.includes(params.get('criticality')) ? params.get('criticality') : ''
  const level = /^[0-5]$/.test(params.get('level') ?? '') ? params.get('level') : ''
  const set = (key, value) => setParams(p => { const n = new URLSearchParams(p); value ? n.set(key, value) : n.delete(key); return n }, { replace: true })

  const admin = getUser()?.role === 'Admin'
  const perimeters = usePerimeters()
  const managed = perimeters.filter(p => admin || p.role === 'Manager')
  // L'objectif est celui d'un périmètre : celui qu'on a choisi, ou le seul qu'on gère.
  const targetPerimeter = perimeter ? Number(perimeter) : (!admin && managed.length === 1 ? managed[0].id : null)

  const load = useCallback(() => api.continuity.capacity(perimeter), [perimeter])
  const { data, readAt, error, busy, read } = useLive(load, PERIOD_MS)

  // Simulation : les niveaux choisis, par service ; recalculée à chaque lecture.
  const [choices, setChoices] = useState({})
  const [simulation, setSimulation] = useState({ result: null, error: '' })
  const [exportError, setExportError] = useState('')
  useEffect(() => { setChoices({}); setExportError('') }, [perimeter])
  const services = data?.services ?? []
  const asked = services.filter(s => choices[s.id] != null).map(s => ({ serviceId: s.id, level: choices[s.id] }))
  const askedKey = JSON.stringify(asked)
  useEffect(() => {
    if (asked.length === 0) { setSimulation({ result: null, error: '' }); return undefined }
    let live = true
    api.continuity.simulate(perimeter, asked)
      .then(result => live && setSimulation({ result, error: '' }), e => live && setSimulation({ result: null, error: e.message }))
    return () => { live = false }
  }, [askedKey, perimeter, readAt])   // eslint-disable-line react-hooks/exhaustive-deps
  const choose = (id, value) => setChoices(c => { const n = { ...c }; value === '' ? delete n[id] : n[id] = Number(value); return n })

  const shown = services.filter(s => (!criticality || s.criticality === criticality) && (level === '' || s.level === Number(level)))
  const levels = data?.byLevel ?? []
  const high = services.filter(s => s.criticality === 'Élevée').length
  const target = data?.target

  return (
    <>
      <div className="report-head">
        <div>
          <h1 className="page-title">Capacité de reconstruction</h1>
          <p className="page-sub">Où en est chaque service, ce qui lui manque, et quoi faire d’abord. Calculé sur la cartographie, sans rien saisir.</p>
        </div>
        <div className="report-export">
          {managed.length > 1 && (
            <select aria-label="Périmètre" value={perimeter} onChange={e => set('perimeter', e.target.value)}>
              <option value="">{admin ? 'Tous les périmètres' : 'Tous mes périmètres'}</option>
              {managed.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>)}
          <button type="button" className="btn ghost small" disabled={!data}
            onClick={() => { setExportError(''); api.continuity.capacityCsv({ perimeter, criticality, level }).catch(e => setExportError(e?.message || 'Export impossible.')) }}>Exporter le tableau (CSV)</button>
        </div>
      </div>
      {exportError && <Notice tone="error">{exportError}</Notice>}
      {!data ? (error ? <Notice tone="error">{error}</Notice> : <Loading lines={5} />) : (
        <div className="report-body">
          {error && <Notice tone="warn">Le serveur ne répond plus ({error}). Les données affichées datent de {timeFr(readAt)} : elles ne sont plus à jour.</Notice>}
          <p className="muted small">
            <span role="status">Lu à {timeFr(readAt)}.</span> Relu toutes les 60 secondes tant que la page est à l’écran.{' '}
            <button type="button" className="btn ghost small" onClick={read} disabled={busy}>{busy ? 'Lecture…' : 'Relire maintenant'}</button>
          </p>
          <div className="kpi-row">
            <Kpi value={data.index} suffix=" / 100" label="Indice de capacité de reconstruction"
              sub={data.index == null ? 'Sans objet : aucun service En service' : plural(services.length, 'service En service', 'services En service')} />
            <Kpi value={data.weightedLevel == null ? null : numberFr(data.weightedLevel, 1)} suffix=" / 5" label="Niveau moyen pondéré"
              sub="Pondéré par la criticité des services" />
            <Kpi value={data.highIndex} suffix=" / 100" label="Indice des services de criticité Élevée"
              sub={plural(high, 'service de criticité Élevée', 'services de criticité Élevée')} />
            <Kpi value={target?.index ?? null} suffix=" / 100" label="Objectif" alert={target?.overdue ? 'En retard' : null}
              sub={target ? `${target.reached ? 'Atteint' : `Échéance : ${calendarFr(target.dueOn)}`}${target.gap != null ? ` · écart : ${signed(target.gap)}` : ''}`
                : targetPerimeter ? 'Aucun objectif fixé' : 'Se fixe par périmètre'} />
          </div>
          <Operations operations={data.operations ?? []} />
          {data.proofs && <Proofs proofs={data.proofs} services={services} />}
          {data.crises && <Crises crises={data.crises} />}
          {data.findings && <Findings findings={data.findings} />}
          {/* SCM-30, SCM-41 : l'organisation — le taux de préparation du périmètre lu, sur l'état qu'il tient ou qu'il suit. */}
          {data.preparation && <p className="card-help">
            <b>Préparation</b> : {data.preparation.rate.percent == null ? 'aucun point à préparer' : `${numberFr(data.preparation.rate.percent, 1)} %`}
            {' '}({data.preparation.rate.ready} point(s) prêt(s) et à jour sur {data.preparation.rate.total}
            {data.preparation.toReview > 0 && `, ${data.preparation.toReview} à revoir`}){data.preparation.follows && ', sur l’état de l’organisation'}.{' '}
            <Link to={'/continuity/preparation' + (perimeter ? `?perimeter=${perimeter}` : '')}>Ouvrir la préparation</Link>
          </p>}
          {/* SCM-30, SCM-42 : l'âge du dernier dossier hors ligne du périmètre lu. */}
          {data.offlineKit && <p className="card-help">
            <b>Dossier hors ligne</b> : {data.offlineKit.producedAt ? `produit ${ago(data.offlineKit.ageDays)}` : 'jamais produit'}
            {data.offlineKit.overdue && <b> — au-delà de {data.offlineKit.maxDays} jours, à produire de nouveau</b>}.{' '}
            <Link to={`/continuity/offline-kit?perimeter=${perimeter}`}>Ouvrir le dossier</Link>
          </p>}
          {data.declared && <Declared declared={data.declared} />}
          <p className="muted small card-help">
            Indice = {data.formula}. Les niveaux vont de 0 à 5 et se cumulent. L’indice se lit dans le temps : il ne compare pas deux
            organisations et ne garantit rien.
          </p>
          {targetPerimeter
            ? <Target perimeter={targetPerimeter} name={perimeterName(perimeters, targetPerimeter)} target={target} onChanged={read} />
            : managed.length > 1 && <p className="muted">L’objectif se fixe par périmètre : choisissez un périmètre pour le lire ou le fixer.</p>}
          {/* #801 : la matrice reçoit la plus large des deux colonnes (`split`), pour tenir en 1 024 px. */}
          <div className="report-grid split">
            <HBars title="Services par niveau de préparation" empty="Aucun service En service."
              data={services.length ? levels.map(l => ({ label: `${l.level} · ${l.name}`, count: l.count })) : []} />
            <section className="card" aria-label="Services par criticité et par niveau">
              <h2 className="card-title">Par criticité et par niveau</h2>
              <DataTable compact cards={false} className="matrix" caption="Nombre de services par criticité et par niveau de préparation" rows={data.byCriticality}
                rowKey={r => r.criticality} columns={[
                  { h: 'Criticité', rowHeader: true, v: r => r.criticality },
                  ...levels.map(l => ({ key: 'n' + l.level, h: `Niv. ${l.level}`, v: r => r.counts[l.level] || <span className="muted">0</span> })),
                ]} />
            </section>
          </div>
          <section className="card" aria-label="Priorités">
            <div className="card-head">
              <div>
                <h2 className="card-title tight">Priorités</h2>
                <p className="muted small">Par criticité, puis du niveau le plus bas au plus haut, puis par RTO cible le plus court. Le gain est celui du niveau suivant.</p>
              </div>
              <div className="toolbar">
                <select aria-label="Criticité" value={criticality} onChange={e => set('criticality', e.target.value)}>
                  <option value="">Toutes les criticités</option>
                  {CRITICALITIES.map(c => <option key={c} value={c}>{c}</option>)}
                </select>
                <select aria-label="Niveau" value={level} onChange={e => set('level', e.target.value)}>
                  <option value="">Tous les niveaux</option>
                  {levels.map(l => <option key={l.level} value={l.level}>{l.level} · {l.name}</option>)}
                </select>
              </div>
            </div>
            {asked.length > 0 && <Simulation {...simulation} count={asked.length} onClear={() => setChoices({})} />}
            <DataTable label="Priorités" className="capacity-priorities" rows={shown}
              empty={services.length ? 'Aucun service ne répond à ces filtres.' : 'Aucun service En service dans ce champ.'} columns={[
                { h: 'Service', cell: 'title', v: s => <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link> },
                { h: 'Criticité', v: s => <span className={'badge ' + CRITICALITY_TONE[s.criticality]}>{s.criticality}</span> },
                { h: 'Niveau', cell: 'status', v: s => <><Level level={s.level} name={s.levelName} />{s.proofToConfirm && <span className="badge t-wait trailing">preuve à confirmer</span>}</> },
                { h: 'Ce qui manque pour le niveau suivant', cell: 'wide', v: s => s.missing.length > 0 && <ul className="issue-list">{s.missing.map((m, k) => <li key={k}>{m}</li>)}</ul> },
                { h: 'RTO cible', fold: true, v: s => hours(s.rtoHours) },
                { h: 'Durée estimée', fold: true, v: s => hours(s.estimatedHours) },
                // SCM-31 : la dernière épreuve du service, son temps de reprise mesuré et ses écarts.
                { h: 'Dernière épreuve', fold: true, v: s => s.lastProofOn && <span title={(s.gaps ?? []).join('\n')}>
                  {calendarFr(s.lastProofOn)}{s.lastRecoveryHours != null && `, ${hours(s.lastRecoveryHours)}`}
                  {s.gaps?.length > 0 && <span className="badge t-wait trailing">{plural(s.gaps.length, 'écart', 'écarts')}</span>}</span> },
                { h: 'Gain d’indice', v: s => s.nextLevelGain != null && signed(s.nextLevelGain) },
                { h: 'Simuler', cell: 'actions', v: s => (
                  <select aria-label={`Simuler le niveau de ${s.title}`} value={choices[s.id] ?? ''} onChange={e => choose(s.id, e.target.value)}>
                    <option value="">—</option>
                    {levels.filter(l => l.level !== s.level).map(l => <option key={l.level} value={l.level}>{l.level} · {l.name}</option>)}
                  </select>) },
              ]} />
          </section>
          <CapacityHistory perimeter={perimeter} />
        </div>)}
    </>
  )
}
