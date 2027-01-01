import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import { downloadCsv, date } from '../../../core/pages/reporting/exportCsv'
import Notice from '../../../core/components/Notice'
import Loading from '../../../core/components/Loading'
import DataTable from '../../../core/components/DataTable'

/**
 * NIS-17 : export pour les auditeurs — une ligne par exigence évaluée (score, justification,
 * écart, action liée), CSV « ; » et BOM UTF-8 comme les exports du reporting.
 */
export async function exportAssessment(id) {
  const x = await api.assessments.export(id)
  downloadCsv(`${x.reference}-synthese.csv`, [{
    title: `${x.reference} — ${x.title} (${x.entityCategory}, ${x.referentialVersion}, ${x.status}${x.validatedAt ? ' le ' + date(x.validatedAt) : ''})`
      + (x.maturity ? ` — maturité ${x.maturity.level} ${x.maturity.name}, ${maturityRule(x.maturityRule)}` : ''),
    header: ['Exigence', 'Objectif', 'Pilier', 'Thématique', 'Score', 'Non applicable', 'Justification', 'Écart', 'Action liée', 'Statut de l\'action', 'Preuves', 'Niveau'],
    rows: x.rows.map(r => [r.code, `${r.objectiveId}. ${r.objectiveTitle}`, r.pillar, r.theme, r.score,
      r.notApplicable ? 'Oui' : '', r.justification, r.gap, r.action, r.actionStatus, r.evidence, r.level])
  }])
}

const pct = (p) => (p === null || p === undefined ? '—' : `${p.toLocaleString('fr-FR')} %`)

/** NIS-28 : règle appliquée à la maturité. */
export const maturityRule = (rule) => rule === 'Niveaux' ? 'par niveaux' : 'par seuils de score'

function Bar({ label, percent, sub, stacked }) {
  return (
    <div className={'bar-row' + (stacked ? ' stacked' : '')}>
      <span className="lbl" title={label}>{label}</span>
      {/* F15, constat 62 : sans réponse, ni amorce de barre ni « — » qui ressemble à une valeur. */}
      {percent === null || percent === undefined
        ? <span className="bar-track muted small">Pas encore évalué</span>
        : <><div className="bar-track"><div className="bar" style={{ width: percent + '%' }} /></div>
          <span className="val">{pct(percent)}</span></>}
      {sub && <span className="muted small bar-sub">{sub}</span>}
    </div>
  )
}

/**
 * Synthèse d'une évaluation (NIS-10 à NIS-13) : score, maturité, couverture,
 * scores par pilier et par objectif, écarts — chacun pouvant devenir une
 * action d'amélioration reliée (NIS-15).
 */
export default function Synthesis({ assessment, onChanged }) {
  const [s, setS] = useState(null)
  const [error, setError] = useState('')
  const [created, setCreated] = useState({})
  const [exportError, setExportError] = useState('')
  const load = () => api.assessments.score(assessment.id).then(setS).catch(e => setError(e.message))
  useEffect(() => { load() }, [assessment.id])
  if (error) return <Notice tone="error">{error}</Notice>
  if (!s) return <Loading />

  const act = (code) => api.assessments.createImprovement(assessment.id, code)
    .then(r => { setCreated(c => ({ ...c, [code]: r })); onChanged(); load() })
    .catch(e => setCreated(c => ({ ...c, [code]: { error: e.message } })))

  return (
    <>
      <div className="kpi-row">
        <div className="kpi"><div className="n">{pct(s.percent)}</div><div className="l">Score de conformité</div></div>
        <div className="kpi"><div className="n">{s.maturity ? `${s.maturity.level}/5` : '—'}</div>
          <div className="l">Maturité{s.maturity && ` : ${s.maturity.name}`}
            {s.maturityRule && <div className="small muted">{maturityRule(s.maturityRule)}</div>}</div></div>
        <div className="kpi"><div className="n">{s.answered}/{s.applicable}</div><div className="l">Exigences répondues</div></div>
        <div className="kpi"><div className="n">{s.gaps.length}</div><div className="l">Écarts</div></div>
      </div>

      {/* NIS-28 : une partie seulement des exigences a un niveau ; la maturité reste par seuils. */}
      {s.withoutLevel > 0 && (
        <Notice tone="info">
          Maturité calculée par seuils de score : {s.withoutLevel} exigence(s) évaluée(s) sans niveau. Quand toutes
          en ont un (Paramétrage › Référentiel NIS 2), la maturité se calcule par niveaux.
        </Notice>
      )}

      {/* Audit de design, A46 : les piliers (quatre lignes) au-dessus, sur toute la largeur, puis les objectifs
          sur deux colonnes — plus de demi-écran vide à côté d'une longue liste. */}
      <div className="card">
        <h3 className="card-title">Par pilier</h3>
        <div className="bars-2">
          {s.pillars.map(p => <Bar key={p.pillar} label={p.pillar} percent={p.percent} />)}
        </div>
      </div>
      <div className="card synthesis-objectives">
        <h3 className="card-title">Par objectif de sécurité</h3>
        <div className="bars-2">
          {s.objectives.map(o => <Bar key={o.id} stacked label={`${o.id}. ${o.title}`} percent={o.percent} sub={`${o.answered}/${o.applicable}`} />)}
        </div>
      </div>

      <div className="card gap-above">
        <div className="gaps-head">
          <h3 className="gaps-title">Écarts ({s.gaps.length})</h3>
          <button className="btn ghost small" onClick={() => exportAssessment(assessment.id).catch(e => setExportError(e.message))}>Exporter la synthèse (CSV)</button>
        </div>
        {exportError && <div className="error small" role="alert">{exportError}</div>}
        <p className="muted small para-gap">
          Exigences notées sous 3, de l'écart le plus fort au plus faible. Chacune peut ouvrir une action au registre d'amélioration continue ; la colonne Action suit le plan de traitement.</p>
        {s.gaps.length === 0
          ? <p className="muted small">Aucun écart sur les exigences notées.</p>
          : <DataTable wrap={false} rows={s.gaps} rowKey={g => g.code} columns={[
            { h: 'Exigence', v: g => <b>{g.code}</b> },
            { h: 'Thématique', v: g => g.theme },
            { h: 'Score', v: g => `${g.score}/3` },
            { h: 'Écart', v: g => g.gap },
            { h: 'Action', cell: 'actions', style: { textAlign: 'right' }, v: g => {
              // NIS-14 : l'action liée et son statut ; celle qu'on vient de créer en attendant le rechargement.
              const c = g.action ?? created[g.code]
              // PER-08 : l'écart est traité par une action d'un autre périmètre, signalée sans lien.
              return <>{c?.hidden
                ? <span className="muted small other-perimeter">Action d'un autre périmètre</span>
                : c?.reference
                  ? <><Link to={'/improvements/' + c.id}>{c.reference}{c.status ? ` — ${c.status}` : ''} →</Link>
                    {/* NIS-15 : une seule action par écart ; abandonnée, elle se relance depuis sa fiche (#931). */}
                    {c.status === 'Abandonnée' && <div className="muted small">À reproposer depuis sa fiche pour traiter l'écart.</div>}</>
                  : <button className="btn ghost small" onClick={() => act(g.code)}>Créer une action d'amélioration</button>}
              {c?.error && <div className="error small gap-error" role="alert">{c.error}</div>}</>
            } },
          ]} />}
      </div>
    </>
  )
}
