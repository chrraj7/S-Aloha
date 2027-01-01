// Pilotage › Capacité de reconstruction (F20, SCM-30 à SCM-37, SCM-41, SCM-42, NIS-10) : poste de pilotage unifié —
// opérations en cours, jauge d'indice face à l'objectif avec projection simulée, rail de santé du dispositif, onglets
// focalisés (Pilotage et priorités, Évolution sur 12 mois, Calculé et déclaré NIS 2), matrice cliquable Criticité ×
// Niveau, simulateur What-if guidé et tiroir de détail par service. Relu toutes les 60 secondes tant que la page est
// à l'écran (SCM-26).
import React, { useCallback, useEffect, useMemo, useRef, useState } from 'react'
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
import { capacityIndex, heatTone, highUnderThreePreset, minimalPathToTarget } from './capacityHelpers'

export const PERIOD_MS = 60_000
const CRITICALITIES = ['Élevée', 'Moyenne', 'Faible']
const CRITICALITY_TONE = { 'Élevée': 't-bad', Moyenne: 't-wait', Faible: 't-closed' }
const LEVEL_TONE = ['t-bad', 't-wait', 't-wait', 't-progress', 't-done', 't-done']
const VIEW_TABS = ['pilotage', 'evolution', 'declare']
const plural = (n, one, many) => `${n} ${n > 1 ? many : one}`
const signed = n => (n > 0 ? '+' : n < 0 ? '−' : '') + numberFr(Math.abs(n))
const hours = h => h == null ? null : `${numberFr(h)} h`
const Level = ({ level, name }) => <span className={'badge ' + LEVEL_TONE[level]}>{level} · {name}</span>

/** Barre de progression SVG sans style en ligne (A27) : `value` en pourcentage [0..100]. */
function MiniBar({ value, className = '' }) {
  const pct = Math.max(0, Math.min(100, value || 0))
  return (
    <svg className={`capacity-mini-svg ${className}`.trim()} viewBox="0 0 100 6" preserveAspectRatio="none" aria-hidden="true">
      <rect className="track" x="0" y="0" width="100" height="6" rx="3" />
      {pct > 0 && <rect className="fill" x="0" y="0" width={pct} height="6" rx="3" />}
    </svg>
  )
}

/** SCM-30, SCM-25 : les opérations en cours du champ ; discret sur une ligne quand aucune ne tourne. */
function Operations({ operations }) {
  if (operations.length === 0) {
    return (
      <section className="capacity-ops-idle" aria-label="Opérations en cours">
        <span className="capacity-dot is-ok" aria-hidden="true" />
        <p className="muted small">Aucune opération en cours.</p>
      </section>
    )
  }
  return (
    <section className="card capacity-ops is-live" aria-label="Opérations en cours">
      <div className="capacity-ops-head">
        <h2 className="card-title tight">
          <span className="capacity-dot is-bad is-live" aria-hidden="true" /> Opérations en cours{' '}
          <span className="tab-badge">{operations.length}</span>
        </h2>
        <p className="muted small">Exercices et activations réelles partis et non terminés. La reprise projetée est celle du dernier service visé encore à reprendre.</p>
      </div>
      <DataTable compact caption="Opérations en cours" rows={operations} rowKey={o => o.id} columns={[
        { h: 'Opération', rowHeader: true, v: o => <Link to={`/continuity/exercises/${o.id}`}>{o.reference} {o.title}</Link> },
        { h: 'Nature', v: o => o.real ? <span className="badge t-bad">Activation réelle</span> : o.format },
        { h: 'Départ', v: o => o.startedAt ? dateTimeFr(o.startedAt) : '' },
        {
          h: 'Avancement',
          v: o => {
            const pct = o.total > 0 ? Math.round((o.done / o.total) * 100) : 0
            return (
              <span className="capacity-ops-progress">
                <span>{o.done} / {plural(o.total, 'étape', 'étapes')}</span>
                {o.total > 0 && <MiniBar value={pct} />}
              </span>
            )
          },
        },
        { h: 'Services repris', v: o => <>{o.recovered} / {o.aimed}{o.atRisk > 0 && <b> · {o.atRisk} en risque ou dépassé(s)</b>}</> },
        { h: 'Reprise projetée', v: o => o.projectedAt ? `${o.incomplete ? 'au plus tôt ' : ''}${dateTimeFr(o.projectedAt)}` : <span className="muted">—</span> },
      ]} />
    </section>
  )
}

/** Jauge de posture (SCM-35, SCM-36) : indice courant, repère d'objectif et projection de simulation. */
function PostureGauge({ index, target, simulation }) {
  if (index == null) return null
  const sim = simulation?.result
  const simIndex = sim?.simulatedIndex
  const hasSim = simIndex != null
  const clamp = v => Math.max(0, Math.min(100, v))
  const lower = hasSim ? Math.min(index, simIndex) : index
  const upper = hasSim ? Math.max(index, simIndex) : index

  return (
    <div className="capacity-gauge" aria-label="Jauge de capacité de reconstruction">
      <div className="capacity-gauge-head">
        <span className="muted small">
          {hasSim ? (
            <>
              Projection simulée : <b>{index} → {simIndex} / 100</b>{' '}
              <span className={'badge ' + (sim.gain >= 0 ? 't-progress' : 't-bad')}>{signed(sim.gain)}</span>
              {sim.target && <> · écart objectif : {signed(sim.target.gap)} → <b>{signed(sim.target.simulatedGap)}</b></>}
            </>
          ) : target ? (
            <>
              Objectif <b>{target.index} / 100</b> ({calendarFr(target.dueOn)}) ·{' '}
              {target.reached ? 'atteint' : `écart : ${signed(target.gap)} ${Math.abs(target.gap) > 1 ? 'points' : 'point'}`}
            </>
          ) : (
            <>Indice actuel : <b>{index} / 100</b></>
          )}
        </span>
        <span className="muted small mono">0 — 100</span>
      </div>
      <div className="capacity-gauge-track">
        <svg className="capacity-gauge-svg" viewBox="0 0 100 16" preserveAspectRatio="none" aria-hidden="true">
          <rect className="track" x="0" y="2" width="100" height="12" rx="6" />
          {lower > 0 && <rect className="fill" x="0" y="2" width={clamp(lower)} height="12" rx="6" />}
          {hasSim && upper > lower && (
            <rect
              className={'proj' + (simIndex < index ? ' is-drop' : '')}
              x={clamp(lower)}
              y="2"
              width={clamp(upper - lower)}
              height="12"
              rx="4"
            />
          )}
          {target && (
            <line className="target" x1={clamp(target.index)} x2={clamp(target.index)} y1="0" y2="16" />
          )}
        </svg>
      </div>
    </div>
  )
}

/** Rail « Santé du dispositif » : transforme les 5 signaux opérationnels en tuiles lisibles sans perdre aucun lien. */
function HealthRail({ data, services, perimeter, proofOnly, onToggleProofFilter }) {
  const hasAny = data.proofs || data.crises || data.findings || data.preparation || data.offlineKit
  if (!hasAny) return null
  const toConfirm = services.filter(s => s.proofToConfirm)

  return (
    <div className="capacity-health-rail" role="region" aria-label="Santé du dispositif">
      {data.proofs && (() => {
        const tone = toConfirm.length > 0 || (data.proofs.expected > 0 && data.proofs.proven < data.proofs.expected)
          ? (data.proofs.proven === 0 && data.proofs.expected > 0 ? 'is-bad' : 'is-warn') : 'is-ok'
        return (
          <div className={`capacity-signal ${tone}`}>
            <div className="capacity-signal-head">
              <span className="capacity-signal-title">Preuves (12 mois)</span>
              <span className={`capacity-dot ${tone}`} aria-hidden="true" />
            </div>
            <div className="capacity-signal-value">{data.proofs.proven} / {data.proofs.expected}</div>
            <p className="capacity-signal-detail">
              <b>Preuves</b> : {data.proofs.proven} service(s) éprouvé(s) depuis 12 mois sur {data.proofs.expected} doté(s) d’un RTO cible
              {data.proofs.proven > 0 && `, dont ${data.proofs.withinRto} dans le RTO cible`} ;{' '}
              {toConfirm.length === 0 ? 'aucune preuve à confirmer' : <>
                {plural(toConfirm.length, 'preuve à confirmer', 'preuves à confirmer')} :{' '}
                {toConfirm.map((s, k) => <React.Fragment key={s.id}>{k > 0 && ', '}<Link to={'/services/' + s.id}>{s.reference} {s.title}</Link></React.Fragment>)}
              </>}.
            </p>
            {toConfirm.length > 0 && (
              <button type="button" className={'btn small' + (proofOnly ? '' : ' ghost')} aria-pressed={proofOnly} onClick={onToggleProofFilter}>
                {proofOnly ? 'Afficher tous les services' : `Filtrer à confirmer (${toConfirm.length})`}
              </button>
            )}
          </div>
        )
      })()}

      {data.crises && (() => {
        const tone = data.crises.missing.length === 0 ? 'is-ok' : data.crises.exercised === 0 ? 'is-bad' : 'is-warn'
        return (
          <div className={`capacity-signal ${tone}`}>
            <div className="capacity-signal-head">
              <span className="capacity-signal-title">Exercices de crise</span>
              <span className={`capacity-dot ${tone}`} aria-hidden="true" />
            </div>
            <div className="capacity-signal-value">{data.crises.exercised} / {data.crises.perimeters}</div>
            <p className="capacity-signal-detail">
              <b>Crise</b> : {data.crises.exercised} périmètre(s) exercé(s) en crise depuis 12 mois sur {data.crises.perimeters}
              {data.crises.missing.length > 0 && <> ; sans Crise réalisée depuis 12 mois :{' '}
                {data.crises.missing.map((p, k) => <React.Fragment key={p.id}>{k > 0 && ', '}
                  <Link to={`/continuity/programme?perimeter=${p.id}`}>{p.name}</Link> ({p.lastCrisisOn ? `dernière le ${calendarFr(p.lastCrisisOn)}` : 'jamais'})
                </React.Fragment>)}
              </>}.
            </p>
          </div>
        )
      })()}

      {data.findings && (() => {
        const tone = data.findings.late > 0 ? 'is-bad' : data.findings.open > 0 ? 'is-warn' : 'is-ok'
        return (
          <div className={`capacity-signal ${tone}`}>
            <div className="capacity-signal-head">
              <span className="capacity-signal-title">Constats et suites</span>
              <span className={`capacity-dot ${tone}`} aria-hidden="true" />
            </div>
            <div className="capacity-signal-value">
              {data.findings.open === 0 && data.findings.late === 0 ? 'À jour'
                : `${data.findings.open} sans suite${data.findings.late > 0 ? ` · ${data.findings.late} en retard` : ''}`}
            </div>
            <p className="capacity-signal-detail">
              <b>Constats</b> :{' '}
              {data.findings.open === 0 ? 'aucun constat sans suite' : <>
                {data.findings.open} constat(s) sans suite :{' '}
                {data.findings.exercises.map((e, k) => <React.Fragment key={e.id}>{k > 0 && ', '}
                  <Link to={'/continuity/exercises/' + e.id}>{e.reference} {e.title}</Link> ({e.open})
                </React.Fragment>)}
              </>} ;{' '}
              {data.findings.late === 0 ? 'aucune suite en retard' : <>
                {data.findings.late} suite(s) en retard :{' '}
                {data.findings.improvements.map((i, k) => <React.Fragment key={i.hidden ? 'masquée-' + k : i.id}>{k > 0 && ', '}
                  {/* PER-08 : une amélioration d'un périmètre qu'on ne voit pas est comptée, sans nom, sans échéance ni lien. */}
                  {i.hidden ? i.title : <><Link to={'/improvements/' + i.id}>{i.reference} {i.title}</Link> (échéance le {calendarFr(i.dueDate)})</>}
                </React.Fragment>)}
              </>}.
            </p>
          </div>
        )
      })()}

      {data.preparation && (() => {
        const pct = data.preparation.rate.percent
        const tone = pct == null ? 'is-ok' : data.preparation.toReview > 0 || pct < 75 ? 'is-warn' : 'is-ok'
        return (
          <div className={`capacity-signal ${tone}`}>
            <div className="capacity-signal-head">
              <span className="capacity-signal-title">Préparation</span>
              <span className={`capacity-dot ${tone}`} aria-hidden="true" />
            </div>
            <div className="capacity-signal-value">{pct == null ? '—' : `${numberFr(pct, 1)} %`}</div>
            <p className="capacity-signal-detail">
              <b>Préparation</b> : {pct == null ? 'aucun point à préparer' : `${numberFr(pct, 1)} %`}
              {' '}({data.preparation.rate.ready} point(s) prêt(s) et à jour sur {data.preparation.rate.total}
              {data.preparation.toReview > 0 && `, ${data.preparation.toReview} à revoir`}){data.preparation.follows && ', sur l’état de l’organisation'}.{' '}
              <Link to={'/continuity/preparation' + (perimeter ? `?perimeter=${perimeter}` : '')}>Ouvrir la préparation</Link>
            </p>
          </div>
        )
      })()}

      {data.offlineKit && (() => {
        const tone = !data.offlineKit.producedAt || data.offlineKit.overdue ? 'is-bad' : 'is-ok'
        return (
          <div className={`capacity-signal ${tone}`}>
            <div className="capacity-signal-head">
              <span className="capacity-signal-title">Dossier hors ligne</span>
              <span className={`capacity-dot ${tone}`} aria-hidden="true" />
            </div>
            <div className="capacity-signal-value">
              {data.offlineKit.producedAt ? ago(data.offlineKit.ageDays) : 'Jamais'}
            </div>
            <p className="capacity-signal-detail">
              <b>Dossier hors ligne</b> : {data.offlineKit.producedAt ? `produit ${ago(data.offlineKit.ageDays)}` : 'jamais produit'}
              {data.offlineKit.overdue && <b> — au-delà de {data.offlineKit.maxDays} jours, à produire de nouveau</b>}.{' '}
              <Link to={`/continuity/offline-kit?perimeter=${perimeter}`}>Ouvrir le dossier</Link>
            </p>
          </div>
        )
      })()}
    </div>
  )
}

/**
 * SCM-30, NIS-10 : à côté du calculé, le déclaré — cartes comparatives Calculé vs Déclaré par périmètre puis tableau
 * détaillé de la dernière évaluation NIS 2 validée.
 */
function Declared({ declared, services }) {
  const themes = declared.find(d => d.assessment)?.themes.map(t => t.theme) ?? []
  const score = t => t.percent == null
    ? <span className="muted">{t.applicable === 0 ? 'sans exigence' : 'non noté'}</span>
    : <>{numberFr(t.percent, 1)} %<span className="muted small"> ({t.rated} / {t.applicable})</span></>

  return (
    <section className="card" aria-label="Déclaré">
      <h2 className="card-title tight">Calculé et déclaré (NIS 2)</h2>
      <p className="muted small">Scores des thématiques de la dernière évaluation NIS 2 validée de chaque périmètre, mis en regard de la capacité calculée sur la cartographie.</p>

      {declared.length > 0 && (
        <div className="capacity-declared-grid">
          {declared.map(d => {
            const perimServices = services.filter(s => s.perimeterId === d.perimeterId)
            const calc = capacityIndex(perimServices)
            const rated = (d.themes ?? []).filter(t => t.percent != null)
            const avgDeclared = rated.length > 0 ? Math.round(rated.reduce((sum, t) => sum + t.percent, 0) / rated.length) : null
            const gap = calc != null && avgDeclared != null ? avgDeclared - calc : null
            return (
              <article key={d.perimeterId} className="capacity-declared-card">
                <div className="capacity-declared-head">
                  <h3>{d.perimeterName}</h3>
                  {gap != null && gap >= 15
                    ? <span className="badge t-wait">Écart {signed(gap)} pts</span>
                    : gap != null
                      ? <span className="badge t-done">Cohérent</span>
                      : <span className="badge t-closed">{d.assessment ? 'Sans calcul' : 'Non évalué'}</span>}
                </div>
                <div className="capacity-declared-pair">
                  <div>
                    <span className="muted small">Calculé (cartographie)</span>
                    <strong>{calc == null ? '—' : `${calc} / 100`}</strong>
                  </div>
                  <div>
                    <span className="muted small">Moyenne déclarée NIS 2</span>
                    <strong>{avgDeclared == null ? '—' : `${avgDeclared} %`}</strong>
                  </div>
                </div>
                {d.assessment && d.themes?.length > 0 && (
                  <ul className="capacity-declared-themes">
                    {d.themes.map((t, idx) => (
                      <li key={idx}>
                        <div className="capacity-declared-theme-row">
                          <span>{t.theme}</span>
                          <span className="mono small">{t.percent == null ? (t.applicable === 0 ? 'sans exigence' : 'non noté') : `${numberFr(t.percent, 1)} %`}</span>
                        </div>
                        {t.percent != null && <MiniBar value={t.percent} className="is-declared is-full" />}
                      </li>
                    ))}
                  </ul>
                )}
              </article>
            )
          })}
        </div>
      )}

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

/** L'objectif d'un périmètre (SCM-35) : où l'on en est face à lui, et le formulaire compact qui le fixe ou le retire. */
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
    <section className="card capacity-target-card" aria-label="Objectif">
      <div className="capacity-target-row">
        <div>
          <h2 className="card-title tight">Objectif de « {name} »</h2>
          {target ? (
            <p className="capacity-target-meta">
              Indice visé : <b>{target.index}</b> pour le {calendarFr(target.dueOn)}{' '}
              <span className={'badge ' + (target.reached ? 't-done' : target.overdue ? 't-bad' : 't-progress')}>
                {target.reached ? 'Atteint' : target.overdue ? 'En retard' : 'En cours'}</span>
              {target.gap != null && <> · écart : {signed(target.gap)} {Math.abs(target.gap) > 1 ? 'points' : 'point'}</>}
              <span className="muted small"> · fixé par {target.updatedBy} le {dateTimeFr(target.updatedAt)}</span>
            </p>
          ) : <p className="muted small">Aucun objectif fixé pour ce périmètre.</p>}
        </div>
        <form className="inline-form" onSubmit={save}>
          <label>Indice visé <input type="number" min="1" max="100" step="1" required value={index} onChange={e => setIndex(e.target.value)} /></label>
          <label>Échéance <input type="date" min={todayIso()} required value={dueOn} onChange={e => setDueOn(e.target.value)} /></label>
          <button className="btn small" disabled={busy}>{target ? 'Modifier l’objectif' : 'Fixer l’objectif'}</button>
          {target && <button type="button" className="btn ghost small" disabled={busy} onClick={remove}>Retirer</button>}
        </form>
      </div>
      <Notice msg={msg} />
    </section>
  )
}

/** Résultat d'une simulation (SCM-36) : l'indice qu'on obtiendrait, et l'écart à l'objectif. Rien n'est enregistré. */
function Simulation({ result, error, count, onClear }) {
  return (
    <div className="notice info capacity-sim-banner" role="status">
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

/** Barres horizontales cliquables de répartition par niveau, avec projection de simulation. */
function InteractiveLevelBars({ levels, services, choices, activeLevel, onSelectLevel }) {
  const hasSim = Object.keys(choices).length > 0
  const projectedCounts = useMemo(() => {
    const counts = [0, 0, 0, 0, 0, 0]
    for (const s of services) {
      const lv = choices[s.id] != null ? choices[s.id] : s.level
      if (lv >= 0 && lv <= 5) counts[lv]++
    }
    return counts
  }, [services, choices])
  const top = Math.max(1, ...levels.map(l => Math.max(l.count, hasSim ? projectedCounts[l.level] : 0)))

  return (
    <figure className="card chart-card">
      <figcaption>
        <h3>Services par niveau de préparation</h3>
        {hasSim && <span className="badge t-progress">Simulation active</span>}
      </figcaption>
      {services.length === 0 ? <p className="muted small">Aucun service En service.</p> : (
        <div className="hbars capacity-level-bars">
          {levels.map(l => {
            const proj = projectedCounts[l.level]
            const pressed = activeLevel === String(l.level)
            return (
              <button
                type="button"
                key={l.level}
                className={`bar-row capacity-bar-btn${l.count > 0 ? '' : ' is-zero'}${pressed ? ' is-selected' : ''}`}
                aria-pressed={pressed}
                onClick={() => onSelectLevel(pressed ? '' : String(l.level))}
              >
                <span className="lbl" title={`${l.level} · ${l.name}`}>{l.level} · {l.name}</span>
                <span className="bar-track">
                  <svg className="capacity-bar-svg" viewBox="0 0 100 10" preserveAspectRatio="none" aria-hidden="true">
                    {hasSim && proj !== l.count && proj > 0 && (
                      <rect className="bar-proj" x="0" y="0" width={(proj / top) * 100} height="10" rx="4" />
                    )}
                    {l.count > 0 && (
                      <rect className={`bar-val capacity-level-${l.level}`} x="0" y="0" width={(l.count / top) * 100} height="10" rx="4" />
                    )}
                  </svg>
                </span>
                <span className="val">
                  {l.count}
                  {hasSim && proj !== l.count && <small className="capacity-val-proj"> → {proj}</small>}
                </span>
              </button>
            )
          })}
        </div>
      )}
    </figure>
  )
}

/** Tiroir latéral de détail d'un service dans les priorités (SCM-31, SCM-36, SCM-37). */
function ServiceDrawer({ service, levels, simulatedLevel, onSimulate, onClose }) {
  const closeRef = useRef(null)
  useEffect(() => {
    const onKey = e => { if (e.key === 'Escape') onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  const rtoBad = service.rtoHours != null && service.estimatedHours != null && service.estimatedHours > service.rtoHours
  const nextLevel = service.level < 5 ? levels.find(l => l.level === service.level + 1) : null

  return (
    <aside className="capacity-drawer" aria-label="Détail du service sélectionné">
      <div className="capacity-drawer-head">
        <div>
          <div className="muted small mono">{service.reference}</div>
          <h3>{service.title}</h3>
        </div>
        <button ref={closeRef} type="button" className="btn ghost small" aria-label="Fermer le détail du service" onClick={onClose}>✕</button>
      </div>

      <div className="capacity-drawer-badges">
        <span className={'badge ' + CRITICALITY_TONE[service.criticality]}>Criticité {service.criticality}</span>
        <Level level={service.level} name={service.levelName} />
        {service.proofToConfirm && <span className="badge t-wait">Preuve à confirmer</span>}
        {service.nextLevelGain != null && <span className="badge t-progress">Suivant : {signed(service.nextLevelGain)}</span>}
      </div>

      <div className="capacity-drawer-grid">
        <div className="capacity-drawer-kv">
          <span className="muted small">RTO cible</span>
          <strong>{hours(service.rtoHours) ?? 'Non fixé'}</strong>
        </div>
        <div className="capacity-drawer-kv">
          <span className="muted small">Durée estimée</span>
          <strong className={rtoBad ? 'text-danger' : undefined}>{hours(service.estimatedHours) ?? 'Incomplète'}</strong>
        </div>
      </div>

      <div className="capacity-drawer-block">
        <div className="capacity-drawer-label">Dernière épreuve (SCM-31)</div>
        {service.lastProofOn ? (
          <>
            <p className="small">
              Le <b>{calendarFr(service.lastProofOn)}</b>
              {service.lastRecoveryHours != null && <> · reprise en <b>{hours(service.lastRecoveryHours)}</b></>}
            </p>
            {service.gaps?.length > 0
              ? <ul className="issue-list small">{service.gaps.map((g, k) => <li key={k}>{g}</li>)}</ul>
              : <p className="muted small">Aucun écart relevé.</p>}
          </>
        ) : <p className="muted small">Aucune épreuve mesurée depuis 12 mois.</p>}
      </div>

      <div className="capacity-drawer-block">
        <div className="capacity-drawer-label">
          {nextLevel ? `Ce qui manque pour le niveau ${nextLevel.level} (${nextLevel.name})` : 'Niveau maximal atteint'}
        </div>
        {service.missing?.length > 0
          ? <ul className="issue-list small">{service.missing.map((m, k) => <li key={k}>{m}</li>)}</ul>
          : <p className="muted small">Aucune action manquante.</p>}
      </div>

      <div className="capacity-drawer-actions">
        {nextLevel && (
          <button
            type="button"
            className={'btn small' + (simulatedLevel === nextLevel.level ? '' : ' ghost')}
            onClick={() => onSimulate(service.id, simulatedLevel === nextLevel.level ? '' : String(nextLevel.level))}
          >
            {simulatedLevel === nextLevel.level ? `Simulation niv. ${nextLevel.level} active` : `Simuler au niveau ${nextLevel.level}`}
          </button>
        )}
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

  // Filtres locaux (recherche texte, preuves à confirmer) et tiroir de détail service.
  const [query, setQuery] = useState('')
  const [proofOnly, setProofOnly] = useState(false)
  const [selectedServiceId, setSelectedServiceId] = useState(null)
  const inspectRefs = useRef({})
  const closeDrawer = useCallback(() => {
    setSelectedServiceId(cur => {
      if (cur != null) requestAnimationFrame(() => inspectRefs.current[cur]?.focus())
      return null
    })
  }, [])

  // Simulation : les niveaux choisis, par service ; recalculée à chaque lecture.
  const [choices, setChoices] = useState({})
  const [simulation, setSimulation] = useState({ result: null, error: '' })
  const [exportError, setExportError] = useState('')
  useEffect(() => { setChoices({}); setExportError(''); setSelectedServiceId(null); setProofOnly(false) }, [perimeter])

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

  const shown = useMemo(() => {
    const q = query.trim().toLowerCase()
    return services.filter(s =>
      (!criticality || s.criticality === criticality)
      && (level === '' || s.level === Number(level))
      && (!proofOnly || s.proofToConfirm)
      && (!q || `${s.reference} ${s.title}`.toLowerCase().includes(q)),
    )
  }, [services, criticality, level, proofOnly, query])

  const levels = data?.byLevel ?? []
  const high = useMemo(() => services.filter(s => s.criticality === 'Élevée').length, [services])
  const hasHighUnderThree = useMemo(() => services.some(s => s.criticality === 'Élevée' && s.level < 3), [services])
  const proofToConfirmCount = useMemo(() => services.filter(s => s.proofToConfirm).length, [services])
  const target = data?.target
  const hasFilters = !!(criticality || level !== '' || proofOnly || query.trim())
  const selectedService = useMemo(() => services.find(s => s.id === selectedServiceId) ?? null, [services, selectedServiceId])
  const trend = historyState.data?.comparison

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

          <div className="capacity-live-bar muted small">
            <span className="capacity-dot is-ok" aria-hidden="true" />
            <span role="status">Lu à {timeFr(readAt)}.</span>
            <span>Relu toutes les 60 secondes tant que la page est à l’écran.</span>
            <button type="button" className="btn ghost small" onClick={read} disabled={busy}>{busy ? 'Lecture…' : 'Relire maintenant'}</button>
          </div>

          <Operations operations={data.operations ?? []} />

          <section className="card capacity-cockpit" aria-label="Posture de reconstruction">
            <div className="kpi-row">
              <Kpi value={data.index} suffix=" / 100" label="Indice de capacité de reconstruction"
                sub={data.index == null ? 'Sans objet : aucun service En service'
                  : `${plural(services.length, 'service En service', 'services En service')}${trend ? ` · ${signed(trend.gap)} pts sur 3 mois` : ''}`} />
              <Kpi value={data.weightedLevel == null ? null : numberFr(data.weightedLevel, 1)} suffix=" / 5" label="Niveau moyen pondéré"
                sub={simulation.result?.simulatedWeightedLevel != null
                  ? `Simulé : ${numberFr(simulation.result.simulatedWeightedLevel, 1)} / 5`
                  : 'Pondéré par la criticité des services'} />
              <Kpi value={data.highIndex} suffix=" / 100" label="Indice des services de criticité Élevée"
                sub={plural(high, 'service de criticité Élevée', 'services de criticité Élevée')} />
              <Kpi value={target?.index ?? null} suffix=" / 100" label="Objectif" alert={target?.overdue ? 'En retard' : null}
                sub={target ? `${target.reached ? 'Atteint' : `Échéance : ${calendarFr(target.dueOn)}`}${target.gap != null ? ` · écart : ${signed(target.gap)}` : ''}`
                  : targetPerimeter ? 'Aucun objectif fixé' : 'Se fixe par périmètre'} />
            </div>

            <PostureGauge index={data.index} target={target} simulation={asked.length > 0 ? simulation : null} />

            <p className="muted small capacity-formula">
              Indice = {data.formula}. Les niveaux vont de 0 à 5 et se cumulent. L’indice se lit dans le temps : il ne compare pas deux
              organisations et ne garantit rien.
            </p>

            <HealthRail
              data={data}
              services={services}
              perimeter={perimeter}
              proofOnly={proofOnly}
              onToggleProofFilter={() => {
                setProofOnly(v => !v)
                if (activeTab !== 'pilotage') set('tab', 'pilotage')
              }}
            />
          </section>

          <Tabs ids={tabIds} tabs={tabs} current={activeTab} onSelect={id => set('tab', id === 'pilotage' ? '' : id)} label="Vues du poste de pilotage" />

          {activeTab === 'pilotage' && (
            <div {...tabIds.panel('pilotage')} className="capacity-tab-panel">
              {targetPerimeter
                ? <Target perimeter={targetPerimeter} name={perimeterName(perimeters, targetPerimeter)} target={target} onChanged={read} />
                : managed.length > 1 && <p className="muted">L’objectif se fixe par périmètre : choisissez un périmètre pour le lire ou le fixer.</p>}

              {/* #801 : la matrice reçoit la plus large des deux colonnes (`split`), pour tenir en 1 024 px. */}
              <div className="report-grid split">
                <InteractiveLevelBars
                  levels={levels}
                  services={services}
                  choices={choices}
                  activeLevel={!criticality ? level : ''}
                  onSelectLevel={lv => setMany([['criticality', ''], ['level', lv]])}
                />
                <section className="card" aria-label="Services par criticité et par niveau">
                  <div className="card-head tight-head">
                    <div>
                      <h2 className="card-title tight">Par criticité et par niveau</h2>
                      <p className="muted small">Cliquez une case pour filtrer les priorités.</p>
                    </div>
                    {hasFilters && (
                      <button type="button" className="btn ghost small" onClick={() => { setMany([['criticality', ''], ['level', '']]); setProofOnly(false); setQuery('') }}>
                        Tout afficher
                      </button>
                    )}
                  </div>
                  <DataTable compact cards={false} className="matrix" caption="Nombre de services par criticité et par niveau de préparation" rows={data.byCriticality}
                    rowKey={r => r.criticality} columns={[
                      { h: 'Criticité', rowHeader: true, v: r => r.criticality },
                      ...levels.map(l => ({
                        key: 'n' + l.level,
                        h: `Niv. ${l.level}`,
                        v: r => {
                          const count = r.counts[l.level] || 0
                          const pressed = criticality === r.criticality && level === String(l.level)
                          return (
                            <button
                              type="button"
                              className={`matrix-cell ${heatTone(r.criticality, l.level, count)}${pressed ? ' is-selected' : ''}`}
                              aria-label={`${r.criticality}, niveau ${l.level} : ${plural(count, 'service', 'services')}`}
                              aria-pressed={pressed}
                              onClick={() => toggleMatrixCell(r.criticality, l.level)}
                            >
                              {count}
                            </button>
                          )
                        },
                      })),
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
                    <input
                      type="search"
                      className="capacity-search"
                      aria-label="Filtrer par service ou référence"
                      placeholder="Service ou référence…"
                      value={query}
                      onChange={e => setQuery(e.target.value)}
                    />
                    <select aria-label="Criticité" value={criticality} onChange={e => set('criticality', e.target.value)}>
                      <option value="">Toutes les criticités</option>
                      {CRITICALITIES.map(c => <option key={c} value={c}>{c}</option>)}
                    </select>
                    <select aria-label="Niveau" value={level} onChange={e => set('level', e.target.value)}>
                      <option value="">Tous les niveaux</option>
                      {levels.map(l => <option key={l.level} value={l.level}>{l.level} · {l.name}</option>)}
                    </select>
                    {proofToConfirmCount > 0 && (
                      <button type="button" className={'btn small' + (proofOnly ? '' : ' ghost')} aria-pressed={proofOnly} onClick={() => setProofOnly(v => !v)}>
                        Preuves à confirmer ({proofToConfirmCount})
                      </button>
                    )}
                  </div>
                </div>

                {((target && data.index != null && data.index < target.index) || hasHighUnderThree) && (
                  <div className="capacity-presets">
                    <span className="muted small">Simulation guidée :</span>
                    {target && data.index != null && data.index < target.index && (
                      <button type="button" className="btn ghost small" onClick={() => setChoices(minimalPathToTarget(services, target.index))}>
                        Chemin minimal vers l’objectif ({target.index})
                      </button>
                    )}
                    {hasHighUnderThree && (
                      <button type="button" className="btn ghost small" onClick={() => setChoices(highUnderThreePreset(services))}>
                        +1 niv. sur Élevée &lt; 3
                      </button>
                    )}
                  </div>
                )}

                {asked.length > 0 && <Simulation {...simulation} count={asked.length} onClear={() => setChoices({})} />}

                <div className={'capacity-priorities-wrap' + (selectedService ? ' has-drawer' : '')}>
                  <div className="capacity-priorities-main">
                    <DataTable label="Priorités" className="capacity-priorities" rows={shown}
                      empty={services.length ? 'Aucun service ne répond à ces filtres.' : 'Aucun service En service dans ce champ.'} columns={[
                        {
                          h: 'Service',
                          cell: 'title',
                          v: s => (
                            <span className="capacity-service-cell">
                              <Link to={'/services/' + s.id}><b>{s.reference}</b> {s.title}</Link>
                              <button
                                ref={el => { inspectRefs.current[s.id] = el }}
                                type="button"
                                className="btn ghost small capacity-inspect-btn"
                                aria-label={`Détail de ${s.title}`}
                                aria-expanded={selectedServiceId === s.id}
                                onClick={() => setSelectedServiceId(cur => (cur === s.id ? null : s.id))}
                              >
                                {selectedServiceId === s.id ? 'Fermer' : 'Détail'}
                              </button>
                            </span>
                          ),
                        },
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
                  </div>
                  {selectedService && (
                    <ServiceDrawer
                      service={selectedService}
                      levels={levels}
                      simulatedLevel={choices[selectedService.id]}
                      onSimulate={choose}
                      onClose={closeDrawer}
                    />
                  )}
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
              <Declared declared={data.declared} services={services} />
            </div>
          )}
        </div>)}
    </>
  )
}
