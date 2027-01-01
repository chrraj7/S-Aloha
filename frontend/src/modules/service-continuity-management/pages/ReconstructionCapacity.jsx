// Pilotage › Capacité de reconstruction (F20, SCM-30 à SCM-37, SCM-41, SCM-42, NIS-10) : poste de pilotage unifié —
// opérations en cours, indice et jauge face à l'objectif avec projection simulée, santé du dispositif en cinq tuiles,
// puis trois onglets (Pilotage et priorités, Évolution sur 12 mois, Calculé et déclaré NIS 2), matrice Criticité ×
// Niveau cliquable, simulation guidée et détail par service. Relu toutes les 60 secondes tant que la page est
// à l'écran (SCM-26).
import React, { useCallback, useEffect, useId, useMemo, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { ago } from '../config'
import { api, getUser } from '../../../api'
import { calendarFr, dateFr, dateTimeFr, numberFr, timeFr, todayIso } from '../../../core/fields'
import usePerimeters, { perimeterName } from '../../../core/usePerimeters'
import DataTable from '../../../core/components/DataTable'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import Tabs, { useTabs } from '../../../core/components/Tabs'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import { Kpi } from '../../../core/pages/reporting/charts'
import CapacityHistory from './CapacityHistory'
import useLive from '../../../core/useLive'
import { fold } from '../../../core/navigation'
import { heatTone, highUnderThreePreset, minimalPathToTarget } from './capacityHelpers'

export const PERIOD_MS = 60_000
const CRITICALITIES = ['Élevée', 'Moyenne', 'Faible']
const CRITICALITY_TONE = { 'Élevée': 't-bad', Moyenne: 't-wait', Faible: 't-closed' }
const LEVEL_TONE = ['t-bad', 't-wait', 't-wait', 't-progress', 't-done', 't-done']
const VIEW_TABS = ['pilotage', 'evolution', 'declare']
const plural = (n, one, many) => `${n} ${n > 1 ? many : one}`
const signed = n => (n > 0 ? '+' : n < 0 ? '−' : '') + numberFr(Math.abs(n))
const hours = h => h == null ? null : `${numberFr(h)} h`
const Level = ({ level, name }) => <span className={'badge ' + LEVEL_TONE[level]}>{level} · {name}</span>

/** Barre SVG à angles droits, sans style en ligne (A27) : `value` et `projected`, en pourcentage [0..100]. */
function Bar({ value, projected, className = '' }) {
  const pct = v => `${Math.max(0, Math.min(100, v || 0))}%`
  return (
    <svg className={`capacity-bar ${className}`.trim()} aria-hidden="true">
      <rect className="track" width="100%" height="100%" />
      {projected != null && <rect className="proj" width={pct(projected)} height="100%" />}
      <rect className="fill" width={pct(value)} height="100%" />
    </svg>
  )
}

/**
 * SCM-30, SCM-25 : les opérations en cours du champ, une ligne par opération vers son tableau de conduite. Une ligne
 * discrète quand aucune ne tourne, ou quand le lecteur a réduit celles du moment ; une nouvelle opération les remontre.
 */
function Operations({ operations }) {
  const [reduced, setReduced] = useState('')
  const key = operations.map(o => o.id).join(',')
  if (operations.length === 0) return <p className="capacity-ops-idle muted small">Aucune opération en cours.</p>
  const real = operations.some(o => o.real)
  return (
    <section className={'capacity-ops' + (real ? ' is-real' : '')} aria-label="Opérations en cours">
      <div className="capacity-ops-head">
        <h2><span className="capacity-dot is-live" aria-hidden="true" />{operations.length > 1 ? `${operations.length} opérations en cours` : 'Opération en cours'}</h2>
        <button type="button" className="btn ghost small" aria-expanded={reduced !== key} onClick={() => setReduced(reduced === key ? '' : key)}>
          {reduced === key ? 'Afficher' : 'Réduire'}</button>
      </div>
      {reduced !== key && (
        <ul>
          {operations.map(o => (
            <li key={o.id}>
              <div>
                <Link to={`/continuity/exercises/${o.id}`}><b>{o.reference}</b> {o.title}</Link>{' '}
                <span className={'badge ' + (o.real ? 't-bad' : 't-closed')}>{o.real ? 'Activation réelle' : o.format}</span>
                <p className="muted small">
                  {o.startedAt && `Départ ${dateTimeFr(o.startedAt)} · `}{o.done} / {plural(o.total, 'étape faite', 'étapes faites')} · {o.recovered} / {plural(o.aimed, 'service repris', 'services repris')}
                  {o.atRisk > 0 && <b className="text-danger"> · {o.atRisk} en risque ou dépassé(s)</b>}
                  {o.projectedAt && <> · Reprise projetée : {o.incomplete && 'au plus tôt '}{dateTimeFr(o.projectedAt)}</>}
                </p>
              </div>
              {o.total > 0 && <Bar value={(o.done / o.total) * 100} className="is-short" />}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

/** SCM-35, SCM-36 : l'indice, sa tendance, et sa jauge face à l'objectif ; une simulation y ajoute sa projection. */
function Posture({ data, target, trend, simulation }) {
  const hatch = useId()
  const pct = v => `${Math.max(0, Math.min(100, v))}%`
  const { index } = data
  const sim = simulation?.simulatedIndex != null ? simulation : null
  const low = sim ? Math.min(index, sim.simulatedIndex) : index
  const gap = n => `${signed(n)} ${Math.abs(n) > 1 ? 'points' : 'point'}`
  return (
    <div className="capacity-posture">
      <div className="l">Indice de capacité de reconstruction</div>
      <div className="capacity-posture-value">
        <span className="n">{index ?? '—'}</span>{index != null && <span className="muted">/ 100</span>}
        {sim && <span className="badge t-progress">→ {sim.simulatedIndex} ({signed(sim.gain)})</span>}
        {trend && <span className={'badge ' + (trend.gap > 0 ? 't-done' : trend.gap < 0 ? 't-bad' : 't-closed')}>{gap(trend.gap)} sur 3 mois</span>}
      </div>
      {index == null ? <p className="muted small">Sans objet : aucun service En service</p> : <>
        <svg className="capacity-gauge" aria-hidden="true">
          <defs>
            <pattern id={hatch} width="8" height="8" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
              <rect className={'hatch' + (sim?.gain < 0 ? ' is-drop' : '')} width="5" height="8" />
            </pattern>
          </defs>
          <rect className="track" y="5" width="100%" height="14" />
          <rect className="fill" y="5" width={pct(low)} height="14" />
          {sim && <rect x={pct(low)} y="5" width={pct(Math.abs(sim.simulatedIndex - index))} height="14" fill={`url(#${hatch})`} />}
          {target && <line className="target" x1={pct(target.index)} x2={pct(target.index)} y1="0" y2="24" />}
        </svg>
        <div className="capacity-gauge-scale small">
          <span className="muted">0</span>
          <span>{sim
            ? <>Projection simulée : <b>{index} → {sim.simulatedIndex}</b>{sim.target && <>, écart à l’objectif : {signed(sim.target.simulatedGap)}</>}</>
            : target
              ? target.reached ? `Objectif de ${target.index} atteint (échéance le ${calendarFr(target.dueOn)})`
                : `Écart à l’objectif de ${target.index} : ${gap(target.gap)} (échéance le ${calendarFr(target.dueOn)})`
              : 'Sans objectif à comparer'}</span>
          <span className="muted">100</span>
        </div>
      </>}
      <p className="muted small">
        Indice = {data.formula}. Les niveaux vont de 0 à 5 et se cumulent. L’indice se lit dans le temps : il ne compare pas deux
        organisations et ne garantit rien.
      </p>
    </div>
  )
}

/** Une liste de liens séparés par des virgules. */
const listed = (items, render) => items.map((x, k) => <React.Fragment key={k}>{k > 0 && ', '}{render(x)}</React.Fragment>)

/** Les cinq signaux de la santé du dispositif (SCM-30) : pour chacun sa tuile, et la phrase complète avec ses liens. */
function healthSignals({ data, services, perimeter }) {
  const { proofs, crises, findings, preparation, offlineKit } = data
  const toConfirm = services.filter(s => s.proofToConfirm)
  const pct = preparation?.rate.percent
  return [
    // SCM-37 : les preuves du champ ; chaque service dont la preuve est à confirmer mène à sa fiche.
    proofs && {
      key: 'proofs', title: 'Preuves (12 mois)', value: `${proofs.proven} / ${proofs.expected}`,
      short: toConfirm.length > 0 ? `${toConfirm.length} à confirmer` : proofs.proven < proofs.expected ? `${proofs.expected - proofs.proven} sans épreuve` : 'À jour',
      tone: proofs.expected > 0 && proofs.proven === 0 ? 'is-bad' : toConfirm.length > 0 || proofs.proven < proofs.expected ? 'is-warn' : 'is-ok',
      full: <>
        <b>Preuves</b> : {proofs.proven} service(s) éprouvé(s) depuis 12 mois sur {proofs.expected} doté(s) d’un RTO cible
        {proofs.proven > 0 && `, dont ${proofs.withinRto} dans le RTO cible`} ;{' '}
        {toConfirm.length === 0 ? 'aucune preuve à confirmer' : <>
          {plural(toConfirm.length, 'preuve à confirmer', 'preuves à confirmer')} :{' '}
          {listed(toConfirm, s => <Link to={'/services/' + s.id}>{s.reference} {s.title}</Link>)}
        </>}.</>,
    },
    // SCM-21 : les périmètres exercés en crise depuis 12 mois ; chacun des autres mène à son programme annuel.
    crises && {
      key: 'crises', title: 'Exercices de crise', value: `${crises.exercised} / ${crises.perimeters}`,
      short: crises.missing.length === 0 ? 'À jour' : `${plural(crises.missing.length, 'périmètre', 'périmètres')} sans exercice`,
      tone: crises.missing.length === 0 ? 'is-ok' : crises.exercised === 0 ? 'is-bad' : 'is-warn',
      full: <>
        <b>Crise</b> : {crises.exercised} périmètre(s) exercé(s) en crise depuis 12 mois sur {crises.perimeters}
        {crises.missing.length > 0 && <> ; sans Crise réalisée depuis 12 mois :{' '}
          {listed(crises.missing, p => <><Link to={`/continuity/programme?perimeter=${p.id}`}>{p.name}</Link> ({p.lastCrisisOn ? `dernière le ${calendarFr(p.lastCrisisOn)}` : 'jamais'})</>)}
        </>}.</>,
    },
    // SCM-07 : les constats sans suite, chaque exercice vers sa fiche, et les suites en retard, chaque amélioration vers la sienne.
    findings && {
      key: 'findings', title: 'Constats et suites', value: findings.open === 0 ? 'Aucun sans suite' : `${findings.open} sans suite`,
      short: findings.late > 0 ? `${plural(findings.late, 'suite', 'suites')} en retard` : 'Aucune suite en retard',
      tone: findings.late > 0 ? 'is-bad' : findings.open > 0 ? 'is-warn' : 'is-ok',
      full: <>
        <b>Constats</b> :{' '}
        {findings.open === 0 ? 'aucun constat sans suite' : <>
          {findings.open} constat(s) sans suite : {listed(findings.exercises, e => <><Link to={'/continuity/exercises/' + e.id}>{e.reference} {e.title}</Link> ({e.open})</>)}
        </>} ;{' '}
        {findings.late === 0 ? 'aucune suite en retard' : <>
          {findings.late} suite(s) en retard :{' '}
          {/* PER-08 : une amélioration d'un périmètre qu'on ne voit pas est comptée, sans nom, sans échéance ni lien. */}
          {listed(findings.improvements, i => i.hidden ? i.title : <><Link to={'/improvements/' + i.id}>{i.reference} {i.title}</Link> (échéance le {calendarFr(i.dueDate)})</>)}
        </>}.</>,
    },
    // SCM-41 : le taux de préparation du périmètre lu, sur l'état qu'il tient ou qu'il suit.
    preparation && {
      key: 'preparation', title: 'Préparation', value: pct == null ? '—' : `${numberFr(pct, 1)} %`,
      short: pct == null ? 'Aucun point à préparer'
        : `${preparation.rate.ready} / ${preparation.rate.total} prêts${preparation.toReview > 0 ? ` · ${preparation.toReview} à revoir` : ''}`,
      tone: pct == null ? '' : preparation.rate.ready < preparation.rate.total ? 'is-warn' : 'is-ok',
      full: <>
        <b>Préparation</b> : {pct == null ? 'aucun point à préparer' : `${numberFr(pct, 1)} %`}
        {' '}({preparation.rate.ready} point(s) prêt(s) et à jour sur {preparation.rate.total}
        {preparation.toReview > 0 && `, ${preparation.toReview} à revoir`}){preparation.follows && ', sur l’état de l’organisation'}.{' '}
        <Link to={'/continuity/preparation' + (perimeter ? `?perimeter=${perimeter}` : '')}>Ouvrir la préparation</Link></>,
    },
    // SCM-42 : l'âge du dernier dossier hors ligne du périmètre lu.
    offlineKit && {
      key: 'kit', title: 'Dossier hors ligne', value: offlineKit.producedAt ? ago(offlineKit.ageDays) : 'Jamais produit',
      short: !offlineKit.producedAt ? 'À produire' : offlineKit.overdue ? `En retard (plus de ${offlineKit.maxDays} jours)` : 'À jour',
      tone: !offlineKit.producedAt || offlineKit.overdue ? 'is-bad' : 'is-ok',
      full: <>
        <b>Dossier hors ligne</b> : {offlineKit.producedAt ? `produit ${ago(offlineKit.ageDays)}` : 'jamais produit'}
        {offlineKit.overdue && <b> — au-delà de {offlineKit.maxDays} jours, à produire de nouveau</b>}.{' '}
        <Link to={`/continuity/offline-kit?perimeter=${perimeter}`}>Ouvrir le dossier</Link></>,
    },
  ].filter(Boolean)
}

/**
 * Santé du dispositif (SCM-30) : une tuile par signal ; l'ouvrir donne dessous la phrase complète et ses liens, une à la
 * fois. Les phrases restent dans la page : l'impression les donne toutes.
 */
function Health({ signals, toConfirm, proofOnly, onToggleProof }) {
  const [open, setOpen] = useState('')
  const base = useId()
  if (signals.length === 0) return null
  return (
    <div className="capacity-health" role="group" aria-label="Santé du dispositif">
      <div className="capacity-health-head"><h2>Santé du dispositif</h2><span className="muted small no-print">Ouvrez une tuile pour le détail et ses liens.</span></div>
      <div className="capacity-health-rail">
        {signals.map(s => (
          <React.Fragment key={s.key}>
            <button type="button" className={`capacity-signal ${s.tone}`} aria-expanded={open === s.key} aria-controls={`${base}-${s.key}`}
              onClick={() => setOpen(open === s.key ? '' : s.key)}>
              <span className="capacity-signal-title">{s.title}<span className={`capacity-dot ${s.tone}`} aria-hidden="true" /></span>
              <span className="capacity-signal-value">{s.value}</span>
              <span className="capacity-signal-short">{s.short}</span>
            </button>
            <div id={`${base}-${s.key}`} className="capacity-signal-full" hidden={open !== s.key}>
              <p>{s.full}</p>
              {s.key === 'proofs' && toConfirm > 0 && (
                <button type="button" className={'btn small' + (proofOnly ? '' : ' ghost')} aria-pressed={proofOnly} onClick={onToggleProof}>
                  {proofOnly ? 'Afficher tous les services' : `Filtrer à confirmer (${toConfirm})`}</button>)}
            </div>
          </React.Fragment>
        ))}
      </div>
    </div>
  )
}

/**
 * SCM-30, NIS-10 : à côté du calculé, le déclaré — une carte par périmètre du champ. Les deux chiffres viennent de l'API :
 * l'indice du périmètre, celui qu'on lit en le choisissant, et le score de ses thématiques de continuité, de crise et
 * d'exercices ensemble, chaque exigence pesant autant. L'écart se donne dans les deux sens, sans le juger.
 */
function Declared({ declared }) {
  return (
    <section className="card" aria-label="Déclaré">
      <h2 className="card-title tight">Calculé et déclaré (NIS 2)</h2>
      <p className="muted small">
        Par périmètre, l’indice calculé sur la cartographie et le score des thématiques de continuité, de crise et d’exercices de la dernière
        évaluation NIS 2 validée, sur les exigences figées à sa validation. L’écart est le déclaré moins le calculé ; entre parenthèses, les
        exigences notées sur celles de la thématique.
      </p>
      {declared.length === 0 && <p className="muted">Aucun périmètre dans ce champ.</p>}
      <div className="capacity-declared">
        {declared.map(d => {
          const gap = d.index != null && d.percent != null ? Math.round(d.percent - d.index) : null
          return (
            <article key={d.perimeterId} aria-label={d.perimeterName}>
              <div className="capacity-declared-head">
                <h3>{d.perimeterName}</h3>
                {gap != null && <span className="badge t-closed">{gap === 0 ? 'Sans écart' : `Écart ${signed(gap)} ${Math.abs(gap) > 1 ? 'points' : 'point'}`}</span>}
              </div>
              <p className="small">{d.assessment
                ? <><Link to={'/assessments/' + d.assessment.id}>{d.assessment.reference} {d.assessment.title}</Link>
                  {d.assessment.validatedAt && <span className="muted"> · validée le {dateFr(d.assessment.validatedAt)}</span>}</>
                : <span className="muted">Aucune évaluation validée</span>}</p>
              <dl className="capacity-pair">
                <div><dt>Calculé</dt><dd>{d.index == null ? 'Sans objet' : `${d.index} / 100`}</dd></div>
                <div><dt>Déclaré NIS 2</dt><dd>{d.percent == null ? '—' : `${numberFr(d.percent, 1)} %`}</dd></div>
              </dl>
              {d.themes.length > 0 && (
                <ul className="capacity-themes">
                  {d.themes.map(t => (
                    <li key={t.theme}>
                      <span>{t.theme}</span>
                      <span>{t.percent == null ? <span className="muted">{t.applicable === 0 ? 'sans exigence' : 'non noté'}</span>
                        : <>{numberFr(t.percent, 1)} %<span className="muted"> ({t.rated} / {t.applicable})</span></>}</span>
                      {t.percent != null && <Bar value={t.percent} className="is-declared" />}
                    </li>
                  ))}
                </ul>
              )}
            </article>
          )
        })}
      </div>
    </section>
  )
}

/** L'objectif d'un périmètre (SCM-35), ouvert depuis sa tuile : où l'on en est face à lui, et le formulaire qui le fixe ou le retire. */
function Target({ id, perimeter, name, target, onChanged, onClose }) {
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
    <section id={id} className="capacity-target" aria-label="Objectif">
      <h2>Objectif de « {name} »</h2>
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
        <button className="btn small" disabled={busy}>Enregistrer</button>
        {target && <button type="button" className="btn ghost danger small" disabled={busy} onClick={remove}>Retirer</button>}
        <button type="button" className="btn ghost small" onClick={onClose}>Fermer</button>
      </form>
      <Notice msg={msg} />
    </section>
  )
}

/** Résultat d'une simulation (SCM-36) : l'indice qu'on obtiendrait, et l'écart à l'objectif. Rien n'est enregistré. */
function Simulation({ result, error, count, onClear }) {
  return (
    <div className="notice info capacity-simulation" role="status">
      <div>
        {error ? <>Simulation impossible : {error} </> : !result ? <>Simulation en cours… </> : <>
          <b>Simulation</b> ({plural(count, 'service porté à un autre niveau', 'services portés à un autre niveau')}) : indice {result.index ?? '—'} → <b>{result.simulatedIndex ?? '—'}</b>
          {result.gain != null && <> ({signed(result.gain)})</>}
          {result.target && <> ; écart à l’objectif de {result.target.index} : {signed(result.target.gap)} → <b>{signed(result.target.simulatedGap)}</b></>}
          . Rien n’est enregistré.
        </>}
      </div>
      <button type="button" className="btn ghost small" onClick={onClear}>Effacer la simulation</button>
    </div>
  )
}

/** SCM-34 : les services par niveau, chaque barre filtrant les priorités ; une simulation y ajoute le compte projeté. */
function LevelBars({ levels, services, choices, activeLevel, onSelect }) {
  const simulated = Object.keys(choices).length > 0
  const projected = services.reduce((n, s) => { n[choices[s.id] ?? s.level]++; return n }, [0, 0, 0, 0, 0, 0])
  const top = Math.max(1, ...levels.map(l => Math.max(l.count, simulated ? projected[l.level] : 0)))
  return (
    <section className="card" aria-label="Services par niveau">
      <h2 className="card-title tight">Services par niveau de préparation</h2>
      <p className="muted small">Cliquez un niveau pour filtrer les priorités.</p>
      {services.length === 0 ? <p className="muted small">Aucun service En service.</p> : (
        <div className="capacity-levels">
          {levels.map(l => {
            const moved = simulated && projected[l.level] !== l.count
            const pressed = activeLevel === String(l.level)
            return (
              <button type="button" key={l.level} className="capacity-level" aria-pressed={pressed} onClick={() => onSelect(pressed ? '' : String(l.level))}>
                <span className="lbl">{l.level} · {l.name}</span>
                <Bar value={(l.count / top) * 100} projected={moved ? (projected[l.level] / top) * 100 : undefined} className={'is-level-' + l.level} />
                <span className="val">{l.count}{moved && <small> → {projected[l.level]}</small>}</span>
              </button>
            )
          })}
        </div>
      )}
    </section>
  )
}

/**
 * Le détail d'un service des priorités (SCM-31, SCM-36, SCM-37), à droite du tableau quand la place le permet, au-dessus
 * sinon : jamais sous une longue liste. Le focus y va à l'ouverture ; Échap, pressé dedans, le ferme.
 */
function ServiceDetail({ id, service, levels, simulatedLevel, onSimulate, onClose }) {
  const closeRef = useRef(null)
  useEffect(() => { closeRef.current?.focus() }, [service.id])
  const next = service.level < 5 ? levels.find(l => l.level === service.level + 1) : null
  const late = service.rtoHours != null && service.estimatedHours > service.rtoHours
  return (
    <aside id={id} className="capacity-detail" aria-label="Détail du service" onKeyDown={e => { if (e.key === 'Escape') { e.stopPropagation(); onClose() } }}>
      <div className="capacity-detail-head">
        <div><span className="muted small">{service.reference}</span><h3>{service.title}</h3></div>
        <button ref={closeRef} type="button" className="btn ghost small" aria-label="Fermer le détail" onClick={onClose}>✕</button>
      </div>
      <p className="capacity-detail-badges">
        <span className={'badge ' + CRITICALITY_TONE[service.criticality]}>Criticité {service.criticality}</span>
        <Level level={service.level} name={service.levelName} />
        {service.proofToConfirm && <span className="badge t-wait">Preuve à confirmer</span>}
        {service.nextLevelGain != null && <span className="badge t-progress">Niveau suivant : {signed(service.nextLevelGain)}</span>}
      </p>
      <dl className="capacity-pair">
        <div><dt>RTO cible</dt><dd>{hours(service.rtoHours) ?? 'Non fixé'}</dd></div>
        <div><dt>Durée estimée</dt><dd className={late ? 'text-danger' : undefined}>{hours(service.estimatedHours) ?? 'Incomplète'}{late && <small> · au-delà du RTO</small>}</dd></div>
      </dl>
      <div>
        <h4>Dernière épreuve</h4>
        {service.lastProofOn ? <>
          <p>Le {calendarFr(service.lastProofOn)}{service.lastRecoveryHours != null && <>, reprise en <b>{hours(service.lastRecoveryHours)}</b></>}.</p>
          {service.gaps?.length > 0 ? <ul className="issue-list">{service.gaps.map((g, k) => <li key={k}>{g}</li>)}</ul> : <p className="muted">Aucun écart relevé.</p>}
        </> : <p className="muted">Aucune épreuve mesurée.</p>}
      </div>
      <div>
        <h4>{next ? `Ce qui manque pour le niveau ${next.level} (${next.name})` : 'Niveau maximal atteint'}</h4>
        {service.missing.length > 0 ? <ul className="issue-list">{service.missing.map((m, k) => <li key={k}>{m}</li>)}</ul> : <p className="muted">Rien ne manque.</p>}
      </div>
      <div className="capacity-detail-actions">
        {next && (
          <button type="button" className={'btn small' + (simulatedLevel === next.level ? ' ghost' : '')} aria-pressed={simulatedLevel === next.level}
            onClick={() => onSimulate(service.id, simulatedLevel === next.level ? '' : next.level)}>
            {simulatedLevel === next.level ? `Niveau ${next.level} simulé` : `Simuler au niveau ${next.level}`}</button>)}
        <Link className="btn ghost small" to={'/services/' + service.id}>Ouvrir la fiche</Link>
        <Link className="btn ghost small" to={`/configuration/map?service=${service.id}`}>Cartographie</Link>
      </div>
    </aside>
  )
}

export default function ReconstructionCapacity() {
  const [params, setParams] = useSearchParams()
  const perimeter = params.get('perimeter') ?? ''
  const criticality = CRITICALITIES.includes(params.get('criticality')) ? params.get('criticality') : ''
  const level = /^[0-5]$/.test(params.get('level') ?? '') ? params.get('level') : ''
  const tab = VIEW_TABS.includes(params.get('tab')) ? params.get('tab') : 'pilotage'
  const set = (key, value) => setParams(p => { const n = new URLSearchParams(p); value ? n.set(key, value) : n.delete(key); return n }, { replace: true })
  const setMany = entries => setParams(p => {
    const n = new URLSearchParams(p)
    for (const [k, v] of entries) { if (v) n.set(k, v); else n.delete(k) }
    return n
  }, { replace: true })

  const tabIds = useTabs()
  const ids = useId()
  const admin = getUser()?.role === 'Admin'
  const perimeters = usePerimeters()
  const managed = perimeters.filter(p => admin || p.role === 'Manager')
  // L'objectif est celui d'un périmètre : celui qu'on a choisi, ou le seul qu'on gère.
  const targetPerimeter = perimeter ? Number(perimeter) : (!admin && managed.length === 1 ? managed[0].id : null)

  const load = useCallback(() => api.continuity.capacity(perimeter), [perimeter])
  const { data, readAt, error, busy, read } = useLive(load, PERIOD_MS)

  // Historique préchargé une fois par périmètre : alimente la tendance 3 mois du cockpit et l'onglet Évolution sans double appel.
  const [historyState, setHistoryState] = useState({ data: null, error: '', forPerimeter: null })
  useEffect(() => {
    let live = true
    setHistoryState({ data: null, error: '', forPerimeter: perimeter })
    api.continuity.history(perimeter)
      .then(d => live && setHistoryState({ data: d, error: '', forPerimeter: perimeter }))
      .catch(e => live && setHistoryState({ data: null, error: e.message, forPerimeter: perimeter }))
    return () => { live = false }
  }, [perimeter])

  // Filtres locaux (recherche, preuves à confirmer), panneau de l'objectif et détail d'un service.
  const [query, setQuery] = useState('')
  const [proofOnly, setProofOnly] = useState(false)
  const [selectedServiceId, setSelectedServiceId] = useState(null)
  const [targetOpen, setTargetOpen] = useState(false)
  const targetToggle = useRef(null)
  const searchRef = useRef(null)
  const detailButtons = useRef({})
  // Le focus revient au bouton de la ligne ; à la recherche si un filtre a retiré la ligne entre-temps.
  const closeDetail = () => { (detailButtons.current[selectedServiceId] ?? searchRef.current)?.focus(); setSelectedServiceId(null) }

  // Simulation : les niveaux choisis, par service ; recalculée à chaque lecture.
  const [choices, setChoices] = useState({})
  const [simulation, setSimulation] = useState({ result: null, error: '' })
  const [exportError, setExportError] = useState('')
  useEffect(() => { setChoices({}); setExportError(''); setSelectedServiceId(null); setProofOnly(false); setTargetOpen(false) }, [perimeter])

  const services = useMemo(() => data?.services ?? [], [data])
  const asked = useMemo(
    () => services.filter(s => choices[s.id] != null).map(s => ({ serviceId: s.id, level: choices[s.id] })),
    [services, choices],
  )
  const askedKey = JSON.stringify(asked)
  useEffect(() => {
    if (asked.length === 0) { setSimulation({ result: null, error: '' }); return undefined }
    let live = true
    api.continuity.simulate(perimeter, asked)
      .then(result => live && setSimulation({ result, error: '' }), e => live && setSimulation({ result: null, error: e.message }))
    return () => { live = false }
  }, [askedKey, perimeter, readAt])   // eslint-disable-line react-hooks/exhaustive-deps

  const choose = useCallback((id, value) => setChoices(c => {
    const n = { ...c }
    if (value === '') delete n[id]
    else n[id] = Number(value)
    return n
  }), [])

  const toConfirm = services.filter(s => s.proofToConfirm).length
  // La dernière preuve confirmée pendant le filtre, il n'a plus d'objet : la liste revient entière.
  const proofFilter = proofOnly && toConfirm > 0
  const wanted = fold(query.trim())
  const shown = services.filter(s => (!criticality || s.criticality === criticality) && (level === '' || s.level === Number(level))
    && (!proofFilter || s.proofToConfirm) && fold(`${s.reference} ${s.title}`).includes(wanted))

  const levels = data?.byLevel ?? []
  const high = services.filter(s => s.criticality === 'Élevée')
  const target = data?.target
  const sim = asked.length > 0 ? simulation.result : null
  const hasFilters = !!(criticality || level !== '' || proofFilter || wanted)
  const selected = services.find(s => s.id === selectedServiceId)
  const belowTarget = target && data.index != null && data.index < target.index
  const guided = belowTarget || high.some(s => s.level < 3)

  const tabs = useMemo(() => [
    { id: 'pilotage', label: 'Pilotage et priorités' },
    { id: 'evolution', label: 'Évolution sur 12 mois' },
    ...(data?.declared ? [{ id: 'declare', label: 'Calculé et déclaré (NIS 2)' }] : []),
  ], [data?.declared])
  const activeTab = tabs.some(t => t.id === tab) ? tab : 'pilotage'

  const toggleMatrixCell = (c, lv) => {
    if (criticality === c && level === String(lv)) setMany([['criticality', ''], ['level', '']])
    else setMany([['criticality', c], ['level', String(lv)]])
  }

  return (
    <>
      <div className="report-head">
        <div>
          <h1 className="page-title">Capacité de reconstruction</h1>
          <p className="page-sub">Où en est chaque service, ce qui lui manque, et quoi faire d’abord. Calculé sur la cartographie, sans rien saisir.</p>
        </div>
        <div className="report-export capacity-tools">
          {managed.length > 1 && (
            <select aria-label="Périmètre" value={perimeter} onChange={e => set('perimeter', e.target.value)}>
              <option value="">{admin ? 'Tous les périmètres' : 'Tous mes périmètres'}</option>
              {managed.map(p => <option key={p.id} value={p.id}>{p.name}</option>)}
            </select>)}
          {data && (
            <div className="capacity-live small" title="Relu toutes les 60 secondes tant que la page est à l’écran.">
              <span className={'capacity-dot ' + (error ? 'is-bad' : 'is-ok')} aria-hidden="true" />
              <span role="status">Lu à {timeFr(readAt)}</span>
              <button type="button" className="btn ghost small" onClick={read} disabled={busy}>{busy ? 'Lecture…' : 'Relire maintenant'}</button>
            </div>)}
          <button type="button" className="btn ghost small" disabled={!data}
            onClick={() => { setExportError(''); api.continuity.capacityCsv({ perimeter, criticality, level }).catch(e => setExportError(e?.message || 'Export impossible.')) }}>Exporter le tableau (CSV)</button>
        </div>
      </div>
      {exportError && <Notice tone="error">{exportError}</Notice>}
      {!data ? (error ? <Notice tone="error">{error}</Notice> : <Loading lines={5} />) : (
        <div className="report-body">
          {error && <Notice tone="warn">Le serveur ne répond plus ({error}). Les données affichées datent de {timeFr(readAt)} : elles ne sont plus à jour.</Notice>}

          <Operations operations={data.operations ?? []} />

          <section className="card capacity-cockpit" aria-label="Posture de reconstruction">
            <div className="capacity-head">
              <Posture data={data} target={target} trend={historyState.data?.comparison} simulation={sim} />
              <div className="kpi-row">
                <Kpi value={data.weightedLevel == null ? null : numberFr(data.weightedLevel, 1)} suffix=" / 5" label="Niveau moyen pondéré"
                  sub={<>{plural(services.length, 'service En service', 'services En service')}
                    {sim?.simulatedWeightedLevel != null && <b className="capacity-projected">Simulé : {numberFr(sim.simulatedWeightedLevel, 1)} / 5</b>}</>} />
                <Kpi value={data.highIndex} suffix=" / 100" label="Indice des services de criticité Élevée"
                  sub={<>{plural(high.length, 'service de criticité Élevée', 'services de criticité Élevée')}
                    {sim?.simulatedHighIndex != null && <b className="capacity-projected">Simulé : {sim.simulatedHighIndex} / 100</b>}</>} />
                <Kpi value={target?.index ?? null} suffix=" / 100" label="Objectif" alert={target?.overdue ? 'En retard' : null}
                  sub={<>{target ? `${target.reached ? 'Atteint' : `Échéance : ${calendarFr(target.dueOn)}`}${target.gap != null ? ` · écart : ${signed(target.gap)}` : ''}`
                    : targetPerimeter ? 'Aucun objectif fixé' : 'Se fixe par périmètre'}
                    {targetPerimeter && <button ref={targetToggle} type="button" className="btn ghost small no-print" aria-expanded={targetOpen} aria-controls={ids + 'objectif'}
                      onClick={() => setTargetOpen(o => !o)}>{target ? 'Modifier l’objectif' : 'Fixer l’objectif'}</button>}</>} />
              </div>
            </div>
            {targetPerimeter
              ? targetOpen && <Target id={ids + 'objectif'} perimeter={targetPerimeter} name={perimeterName(perimeters, targetPerimeter)} target={target} onChanged={read}
                onClose={() => { setTargetOpen(false); targetToggle.current?.focus() }} />
              : managed.length > 1 && <p className="muted small">L’objectif se fixe par périmètre : choisissez un périmètre pour le lire ou le fixer.</p>}
            <Health signals={healthSignals({ data, services, perimeter })} toConfirm={toConfirm} proofOnly={proofFilter}
              onToggleProof={() => { setProofOnly(!proofFilter); if (activeTab !== 'pilotage') set('tab', '') }} />
          </section>

          <Tabs ids={tabIds} tabs={tabs} current={activeTab} onSelect={id => set('tab', id === 'pilotage' ? '' : id)} label="Vues du poste de pilotage" />

          {activeTab === 'pilotage' && (
            <div {...tabIds.panel('pilotage')} className="capacity-tab-panel">
              {/* #801 : la matrice reçoit la plus large des deux colonnes (`split`) ; sur un cadre étroit, elles s'empilent. */}
              <div className="report-grid split capacity-split">
                <section className="card" aria-label="Services par criticité et par niveau">
                  <div className="card-head">
                    <div>
                      <h2 className="card-title tight">Criticité et niveau</h2>
                      <p className="muted small">Cliquez une case pour filtrer les priorités.</p>
                    </div>
                    {hasFilters && <button type="button" className="btn ghost small" onClick={() => { setMany([['criticality', ''], ['level', '']]); setProofOnly(false); setQuery('') }}>Tout afficher</button>}
                  </div>
                  <DataTable compact cards={false} className="matrix" caption="Nombre de services par criticité et par niveau de préparation" rows={data.byCriticality}
                    rowKey={r => r.criticality} columns={[
                      { h: 'Criticité', rowHeader: true, v: r => <span className={'badge ' + CRITICALITY_TONE[r.criticality]}>{r.criticality}</span> },
                      ...levels.map(l => ({
                        key: 'n' + l.level, h: `Niv. ${l.level}`, head: <>Niv. {l.level}<small>{l.name}</small></>,
                        v: r => {
                          const count = r.counts[l.level] || 0
                          return <button type="button" className={`matrix-cell ${heatTone(r.criticality, l.level, count)}`}
                            aria-label={`${r.criticality}, niveau ${l.level} : ${plural(count, 'service', 'services')}`}
                            aria-pressed={criticality === r.criticality && level === String(l.level)} onClick={() => toggleMatrixCell(r.criticality, l.level)}>{count}</button>
                        },
                      })),
                    ]} />
                </section>
                <LevelBars levels={levels} services={services} choices={choices} activeLevel={criticality ? '' : level}
                  onSelect={lv => setMany([['criticality', ''], ['level', lv]])} />
              </div>

              {asked.length > 0 && <Simulation {...simulation} count={asked.length} onClear={() => setChoices({})} />}

              <section className="card" aria-label="Priorités">
                <div className="card-head">
                  <div>
                    <h2 className="card-title tight">Priorités</h2>
                    <p className="muted small">Par criticité, puis du niveau le plus bas au plus haut, puis par RTO cible le plus court. Le gain est celui du niveau suivant.</p>
                  </div>
                  {guided && (
                    <div className="capacity-presets no-print">
                      <span className="muted small">Simuler :</span>
                      {belowTarget && <button type="button" className="btn ghost small" onClick={() => setChoices(minimalPathToTarget(services, target.index))}>Chemin minimal vers l’objectif ({target.index})</button>}
                      {high.some(s => s.level < 3) && <button type="button" className="btn ghost small" onClick={() => setChoices(highUnderThreePreset(services))}>+1 niv. sur Élevée &lt; 3</button>}
                    </div>)}
                  <div className="toolbar capacity-filters no-print">
                    <input ref={searchRef} type="search" aria-label="Filtrer par service ou référence" placeholder="Service ou référence" value={query} onChange={e => setQuery(e.target.value)} />
                    <select aria-label="Criticité" value={criticality} onChange={e => set('criticality', e.target.value)}>
                      <option value="">Toutes les criticités</option>
                      {CRITICALITIES.map(c => <option key={c} value={c}>{c}</option>)}
                    </select>
                    <select aria-label="Niveau" value={level} onChange={e => set('level', e.target.value)}>
                      <option value="">Tous les niveaux</option>
                      {levels.map(l => <option key={l.level} value={l.level}>{l.level} · {l.name}</option>)}
                    </select>
                    {toConfirm > 0 && (
                      <button type="button" className={'btn small' + (proofFilter ? '' : ' ghost')} aria-pressed={proofFilter} onClick={() => setProofOnly(!proofFilter)}>Preuves à confirmer ({toConfirm})</button>)}
                    <span className="muted small capacity-count" role="status">{shown.length} / {plural(services.length, 'service', 'services')}</span>
                  </div>
                </div>
                {(wanted || proofFilter) && <p className="muted small no-print">L’export CSV suit le périmètre, la criticité et le niveau, pas la recherche ni les preuves à confirmer.</p>}

                <div className={'capacity-list' + (selected ? ' has-detail' : '')}>
                  {selected && <ServiceDetail id={ids + 'detail'} service={selected} levels={levels} simulatedLevel={choices[selected.id]} onSimulate={choose} onClose={closeDetail} />}
                  <DataTable label="Priorités" className="capacity-priorities" rows={shown} rowClass={s => s.id === selectedServiceId && 'is-selected'} onRowClick={s => setSelectedServiceId(s.id)}
                    empty={services.length ? 'Aucun service ne répond à ces filtres.' : 'Aucun service En service dans ce champ.'} columns={[
                      { h: 'Service', cell: 'title', v: s => <>
                        <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link>
                        {!perimeter && perimeterName(perimeters, s.perimeterId) && <span className="muted small capacity-of">{perimeterName(perimeters, s.perimeterId)}</span>}
                        <button ref={el => { if (el) detailButtons.current[s.id] = el; else delete detailButtons.current[s.id] }} type="button" className="btn ghost small capacity-open no-print"
                          aria-label={`Détail de ${s.title}`} aria-expanded={s.id === selectedServiceId} aria-controls={s.id === selectedServiceId ? ids + 'detail' : undefined}
                          onClick={() => setSelectedServiceId(s.id === selectedServiceId ? null : s.id)}>Détail</button></> },
                      { h: 'Criticité', v: s => <span className={'badge ' + CRITICALITY_TONE[s.criticality]}>{s.criticality}</span> },
                      { h: 'Niveau', cell: 'status', v: s => <><Level level={s.level} name={s.levelName} />{s.proofToConfirm && <span className="badge t-wait trailing">preuve à confirmer</span>}</> },
                      { h: 'Ce qui manque pour le niveau suivant', cell: 'wide', v: s => s.missing.length > 0 && <ul className="issue-list">{s.missing.map((m, k) => <li key={k}>{m}</li>)}</ul> },
                      { h: 'RTO cible', fold: true, v: s => hours(s.rtoHours) },
                      { h: 'Durée estimée', fold: true, v: s => s.estimatedHours != null && (s.rtoHours != null && s.estimatedHours > s.rtoHours
                        ? <b className="text-danger" title="Au-delà du RTO cible">{hours(s.estimatedHours)}</b> : hours(s.estimatedHours)) },
                      // SCM-31 : la dernière épreuve du service, son temps de reprise mesuré et ses écarts.
                      { h: 'Dernière épreuve', fold: true, v: s => s.lastProofOn && <span title={(s.gaps ?? []).join('\n')}>
                        {calendarFr(s.lastProofOn)}{s.lastRecoveryHours != null && `, ${hours(s.lastRecoveryHours)}`}
                        {s.gaps?.length > 0 && <span className="badge t-wait trailing">{plural(s.gaps.length, 'écart', 'écarts')}</span>}</span> },
                      { h: 'Gain d’indice', fold: true, v: s => s.nextLevelGain != null && signed(s.nextLevelGain) },
                      { h: 'Simuler', cell: 'actions', v: s => (
                        <select className={choices[s.id] != null ? 'is-simulated' : undefined} aria-label={`Simuler le niveau de ${s.title}`} value={choices[s.id] ?? ''} onChange={e => choose(s.id, e.target.value)}>
                          <option value="">—</option>
                          {levels.filter(l => l.level !== s.level).map(l => <option key={l.level} value={l.level}>{l.level} · {l.name}</option>)}
                        </select>) },
                    ]} />
                </div>
              </section>
            </div>
          )}

          {activeTab === 'evolution' && (
            <div {...tabIds.panel('evolution')} className="capacity-tab-panel">
              <CapacityHistory perimeter={perimeter} initial={historyState.forPerimeter === perimeter ? historyState : undefined} />
            </div>
          )}

          {activeTab === 'declare' && data.declared && (
            <div {...tabIds.panel('declare')} className="capacity-tab-panel">
              <Declared declared={data.declared} />
            </div>
          )}
        </div>)}
    </>
  )
}
