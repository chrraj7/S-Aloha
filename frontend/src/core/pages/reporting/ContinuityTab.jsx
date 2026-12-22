import React from 'react'
import { Link } from 'react-router-dom'
import { HBars, Kpi } from './charts'
import { fmt } from './exportCsv'
import DataTable from '../../components/DataTable'

const ratio = (part, total) => `${part} sur ${total}`
const minutes = v => v == null ? null : v >= 90 ? `${fmt(v / 60)} h` : `${fmt(v, 0)} min`

/** Onglet Continuité (SCM-33) : les indicateurs de la gestion de la continuité des services, pour les gestionnaires. */
export default function ContinuityTab({ data: d }) {
  return (
    <div className="report-body">
      <div className="kpi-row">
        <Kpi value={d.index ?? '—'} suffix={d.index == null ? '' : ' / 100'} label="Indice de capacité de reconstruction"
          sub={d.highIndex == null ? 'À date' : `À date ; services de criticité Élevée : ${d.highIndex}`} />
        <Kpi value={fmt(d.programmeRate) ?? '—'} suffix={d.programmeRate == null ? '' : ' %'} label={`Réalisation du programme ${d.year}`}
          sub={`${ratio(d.realized, d.planned)} exercice(s) prévu(s), hors annulés`} />
        <Kpi value={fmt(d.coverageRate) ?? '—'} suffix={d.coverageRate == null ? '' : ' %'} label="Couverture des services à 12 mois"
          sub={`${ratio(d.covered, d.withTarget)} service(s) avec un RTO cible ; ${d.proven} éprouvé(s)`}
          alert={d.withTarget > d.covered ? `${d.withTarget - d.covered} service(s) à exercer` : null} />
        <Kpi value={fmt(d.rtoHeldRate) ?? '—'} suffix={d.rtoHeldRate == null ? '' : ' %'} label="Objectifs de reprise tenus"
          sub={`${ratio(d.rtoHeld, d.recoveriesMeasured)} reprise(s) mesurée(s), ${d.proofs} épreuve(s) sur la période`}
          alert={d.recoveriesMeasured > d.rtoHeld ? 'Des reprises ont dépassé leur RTO cible' : null} />
      </div>

      <div className="report-grid">
        <HBars title="Services par niveau de préparation" data={d.byLevel.some(l => l.count > 0) ? d.byLevel.map(l => ({ label: `${l.level} · ${l.name}`, count: l.count })) : []}
          empty="Aucun service En service dans le champ." note="À date. Le niveau 5, Éprouvé, se gagne par une épreuve dans les cibles depuis moins de 12 mois." />
        <HBars title="Constats par suite" data={d.findingsByFollowUp.map(f => ({ label: f.label, count: f.count }))}
          empty="Aucun constat sur les exercices réalisés de la période."
          note={d.findings > 0 ? `${ratio(d.findingsFollowed, d.findings)} constat(s) avec une suite ou acceptés ; ${d.findingsBySeverity.map(s => `${s.label} : ${s.followed} sur ${s.count}`).join(', ')}.` : undefined} />
      </div>

      <div className="card">
        <h3 className="card-title">Épreuves et exercices réalisés sur la période</h3>
        <DataTable compact rows={[
          { k: 'Marge de reprise', v: d.marginMedianPercent == null ? '—' : `${fmt(d.marginMedianPercent)} % du RTO cible en médiane, ${fmt(d.marginMaxPercent)} % au pire`,
            h: 'Temps de reprise mesuré / RTO cible : sous 100 %, la cible est tenue.' },
          { k: 'Temps de validation', v: d.validations === 0 ? '—' : `${minutes(d.validationMedianMinutes)} en médiane, ${minutes(d.validationMaxMinutes)} au pire`,
            h: `Reprise prononcée − remise en état, sur ${d.validations} reprise(s).` },
          { k: 'Dépendances découvertes', v: d.discoveredDependencies, h: 'Étapes ajoutées en cours d’opération pour un CI absent du plan.' },
          { k: 'Durées révisées', v: d.durationsFlagged === 0 ? '—' : `${ratio(d.durationsRetained + d.durationsDismissed, d.durationsFlagged)} (${fmt(d.durationsReviewedRate)} %)`,
            h: `À date : ${d.durationsRetained} retenue(s), ${d.durationsDismissed} écartée(s), ${d.durationsFlagged - d.durationsRetained - d.durationsDismissed} à revoir.` },
          { k: 'Délai du retour d’expérience', v: d.closed === 0 ? '—' : `${fmt(d.feedbackAverageDays)} j en moyenne, ${fmt(d.feedbackMaxDays, 0)} j au plus`,
            h: `Clôture − réalisation, sur ${d.closed} exercice(s) clos.` },
          { k: 'Participation', v: d.participantsDesignated === 0 ? '—' : `${ratio(d.participantsPresent, d.participantsDesignated)} (${fmt(d.participationRate)} %)`,
            h: 'Participants présents / participants désignés.' },
          { k: 'Constats sans suite', v: d.openFindings, h: `À date, tous exercices ; suites en retard : ${d.lateFollowUps}.` },
          { k: 'Préparation', v: d.preparationTotal == null ? '—' : `${d.preparationPercent == null ? '—' : `${fmt(d.preparationPercent)} %`} (${ratio(d.preparationReady, d.preparationTotal)})`,
            h: d.preparationTotal == null ? 'Se lit par périmètre : en choisir un.' : 'À date : points prêts et à jour / points actifs hors sans objet.' },
          { k: 'Dossier hors ligne', v: d.preparationTotal == null ? '—' : d.offlineKitAgeDays == null ? 'Jamais produit' : `${d.offlineKitAgeDays} j`,
            h: 'Âge du dernier dossier de reconstruction hors ligne produit pour le périmètre.' },
        ]} rowKey={r => r.k} columns={[
          { h: 'Indicateur', rowHeader: true, v: r => r.k },
          { h: 'Valeur', v: r => r.v },
          { h: 'Calcul', v: r => <span className="muted small">{r.h}</span> },
        ]} />
      </div>

      {d.discoveredByProof.length > 0 && <div className="card">
        <h3 className="card-title">Dépendances découvertes, par épreuve</h3>
        <DataTable compact rows={d.discoveredByProof} columns={[
          { h: 'Exercice', v: p => <Link to={`/continuity/exercises/${p.id}`}>{p.reference}</Link> },
          { h: 'Titre', v: p => p.title },
          { h: 'CI ajoutés au plan', className: 'c-num', v: p => p.count },
        ]} />
      </div>}
    </div>
  )
}

export const continuityCsv = (d) => [
  { title: 'Indicateurs', header: ['Indicateur', 'Valeur'], rows: [
    ['Indice de capacité de reconstruction (à date)', d.index], ['Indice des services de criticité Élevée', d.highIndex],
    [`Exercices prévus en ${d.year}, hors annulés`, d.planned], [`Exercices réalisés en ${d.year}`, d.realized], ['Réalisation du programme (%)', d.programmeRate],
    ['Services avec un RTO cible', d.withTarget], ['Services couverts depuis 12 mois', d.covered], ['Services éprouvés depuis 12 mois', d.proven], ['Couverture des services (%)', d.coverageRate],
    ['Épreuves de la période', d.proofs], ['Reprises mesurées', d.recoveriesMeasured], ['Reprises dans le RTO cible', d.rtoHeld], ['Objectifs de reprise tenus (%)', d.rtoHeldRate],
    ['Marge de reprise, médiane (% du RTO cible)', d.marginMedianPercent], ['Marge de reprise, pire cas (% du RTO cible)', d.marginMaxPercent],
    ['Temps de validation, médiane (minutes)', d.validationMedianMinutes], ['Temps de validation, pire cas (minutes)', d.validationMaxMinutes],
    ['Dépendances découvertes', d.discoveredDependencies],
    ['Durées à revoir signalées (à date)', d.durationsFlagged], ['Durées retenues', d.durationsRetained], ['Durées écartées', d.durationsDismissed], ['Durées révisées (%)', d.durationsReviewedRate],
    ['Exercices clos', d.closed], ['Délai du retour d’expérience, moyenne (jours)', d.feedbackAverageDays], ['Délai du retour d’expérience, maximum (jours)', d.feedbackMaxDays],
    ['Constats', d.findings], ['Constats avec une suite ou acceptés', d.findingsFollowed], ['Constats suivis (%)', d.findingsFollowedRate],
    ['Participants désignés', d.participantsDesignated], ['Participants présents', d.participantsPresent], ['Participation (%)', d.participationRate],
    ['Constats sans suite (à date)', d.openFindings], ['Suites en retard (à date)', d.lateFollowUps],
    ['Taux de préparation (%)', d.preparationPercent], ['Points de préparation prêts et à jour', d.preparationReady], ['Points de préparation comptés', d.preparationTotal],
    ['Âge du dossier hors ligne (jours)', d.offlineKitAgeDays]] },
  { title: 'Services par niveau', header: ['Niveau', 'Nom', 'Services'], rows: d.byLevel.map(l => [l.level, l.name, l.count]) },
  { title: 'Constats par gravité', header: ['Gravité', 'Constats', 'Suivis'], rows: d.findingsBySeverity.map(s => [s.label, s.count, s.followed]) },
  { title: 'Constats par suite', header: ['Suite', 'Constats'], rows: d.findingsByFollowUp.map(f => [f.label, f.count]) },
  { title: 'Dépendances découvertes par épreuve', header: ['Exercice', 'Titre', 'CI ajoutés au plan'], rows: d.discoveredByProof.map(p => [p.reference, p.title, p.count]) },
]
