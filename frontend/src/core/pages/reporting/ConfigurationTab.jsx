import React from 'react'
import { Link } from 'react-router-dom'
import { ColumnChart, HBars, Kpi, ReportHeading } from './charts'
import { date, dateTime, day, fmt, zoned } from './exportCsv'
import { calendarFr, dateTimeFr } from '../../fields'

const SOURCES = { IpSweep: 'Balayage IP', Snmp: 'SNMP', ActiveDirectory: 'Active Directory' }
const SUPPORT_TONE = { 'Fin de support dépassée': 't-bad', 'Fin de support proche': 't-wait' }

/** Onglet Configuration et inventaire (REP-50 à REP-53) : état de la CMDB à date, découverte de la période. */
export default function ConfigurationTab({ data }) {
  const { kpis, staging, resilience } = data
  return (
    <div className="report-body">
      <ReportHeading>CMDB</ReportHeading>
      <div className="kpi-row">
        <Kpi value={kpis.cis} label="CI en CMDB (non retirés)" sub={`${kpis.applications} application(s), ${kpis.hardware} actif(s) matériel(s)`} />
        <Kpi value={fmt(kpis.portfolioCoverage, 0)} suffix=" %" label="Portefeuille applicatif gouverné"
          sub="Code, direction, propriétaire métier, responsable DSI, criticité" />
        <Kpi value={kpis.supportPassed} label="Actifs en fin de support"
          alert={kpis.supportPassed > 0 ? 'Alerte : obsolescence (NIS 2)' : null}
          sub={kpis.supportNear ? `${kpis.supportNear} dans les 6 mois` : null} />
        {staging
          ? <Kpi value={staging.toReconcile + staging.conflicts} label="Actifs à traiter dans le sas"
              alert={staging.unknown > 0 ? `${staging.unknown} actif(s) inconnu(s)` : null}
              sub={<Link to="/configuration/staging">Ouvrir le sas de staging</Link>} />
          : <Kpi value={kpis.supportNear} label="Fins de support dans les 6 mois" />}
        {/* CFG-32, CFG-34 */}
        <Kpi value={fmt(kpis.accuracy, 0)} suffix=" %" label="Exactitude de la CMDB" sub={`CI en service vérifiés depuis moins de 12 mois, sur ${kpis.accuracyMeasured ?? 0} en service`} />
        <Kpi value={kpis.orphans} label="CI sans propriétaire ni relation" />
      </div>

      {/* CAR-20 : la résilience des périmètres gérés (gestionnaires). */}
      {resilience && <>
        <ReportHeading tone="teal">Résilience</ReportHeading>
        <div className="kpi-row">
          <Kpi value={fmt(resilience.mapped, 0)} suffix=" %" label="Services cartographiés"
            sub={`Au moins un CI, sur ${resilience.services} service(s) en service`} />
          <Kpi value={fmt(resilience.withTargets, 0)} suffix=" %" label="Services avec RTO et RPO cibles" />
          <Kpi value={resilience.exceedingRto} label="Services dont la reconstruction dépasse le RTO"
            alert={resilience.exceedingRto > 0 ? 'Alerte : continuité (NIS 2)' : null}
            sub={<Link to="/configuration/resilience?tab=services">Continuité des services</Link>} />
          <Kpi value={fmt(resilience.criticalComplete, 0)} suffix=" %" label="Composants critiques à fiche complète"
            sub={<Link to="/configuration/resilience">{resilience.critical} composant(s) critique(s)</Link>} />
          <Kpi value={fmt(resilience.testsUpToDate, 0)} suffix=" %" label="Tests de restauration à jour"
            sub={`Test réussi depuis moins de 12 mois, sur ${resilience.components} CI cartographié(s)`} />
        </div>
      </>}

      {/* CFG-33 */}
      {(data.topIncidentCis ?? []).length > 0 && <HBars title="CI les plus impliqués dans les incidents de la période"
        data={data.topIncidentCis.map(c => ({ label: `${c.reference} ${c.title}`, count: c.incidents }))} />}

      <div className="report-grid">
        <HBars title="CI par type" data={data.byType} empty="Aucun CI." />
        <HBars title="CI par environnement" data={data.byEnvironment} empty="Aucun CI." />
        <HBars title="CI par statut" data={data.byStatus} empty="Aucun CI." />
        <HBars title="Applications par criticité" data={data.byCriticality} empty="Aucune application." />
        <HBars title="Support des actifs matériels" data={data.support} empty="Aucun actif matériel."
          note="Date de la fiche du CI ou du référentiel des fins de support ; « proche » : moins de 6 mois." />
      </div>

      <ReportHeading tone="teal">Découverte et cycle de vie</ReportHeading>
      {staging && (
        <div className="report-grid wide">
          <ColumnChart title="Découverte" days={staging.discovered} series={[
            { key: 'discovered', label: 'Nouveaux actifs découverts', slot: 1 },
            { key: 'reconciled', label: 'Actifs rapprochés', slot: 2 },
          ]} />
          <HBars title="Actifs découverts par source" data={staging.bySource.map(s => ({ ...s, label: SOURCES[s.label] ?? s.label }))}
            empty="Aucun actif découvert." />
        </div>
      )}

      <div className="report-grid wide">
        <div className="card">
          <h3 className="card-title">Actifs en fin de support</h3>
          {data.obsolete.length === 0 ? <p className="muted small">Aucun actif en fin de support, ni dans les 6 mois.</p> : (
            <div className="table-scroll">
              <table className="compact">
                <thead><tr><th>CI</th><th>Type</th><th>Fin de support</th><th>Source</th></tr></thead>
                <tbody>{data.obsolete.map(o => (
                  <tr key={o.id}>
                    <td><Link to={'/configuration/' + o.id}>{o.reference}</Link> {o.title}</td><td>{o.ciType}</td>
                    <td><span className={'badge ' + (SUPPORT_TONE[o.state] ?? 't-closed')}>{calendarFr(o.date)}</span></td>
                    <td className="small">{o.source}</td>
                  </tr>))}</tbody>
              </table>
            </div>
          )}
        </div>
        {staging && (
          <div className="card">
            <h3 className="card-title">Actifs inconnus (Shadow IT)</h3>
            <p className="muted small" style={{ marginBottom: 8 }}>Vus sur le réseau, absents de l’annuaire et sans CI rapproché.</p>
            {staging.unknownAssets.length === 0 ? <p className="muted small">Aucun.</p> : (
              <div className="table-scroll">
                <table className="compact">
                  <thead><tr><th>Équipement</th><th>Type</th><th>Détecté le</th></tr></thead>
                  <tbody>{staging.unknownAssets.map(a => (
                    <tr key={a.id}>
                      <td><Link to={'/configuration/staging/' + a.id}>{a.hostname ?? a.ipAddress}</Link>{a.hostname && <span className="muted small"> {a.ipAddress}</span>}</td>
                      <td>{a.detectedType}</td><td className="small">{dateTimeFr(a.firstSeenAt)}</td>
                    </tr>))}</tbody>
                </table>
              </div>
            )}
          </div>
        )}
      </div>
    </div>
  )
}

const bars = (title, rows) => ({ title, header: ['Valeur', 'Nombre'], rows: rows.map(r => [r.label, r.count]) })

export const configurationCsv = (d) => [
  { title: 'Indicateurs clés', header: ['Indicateur', 'Valeur'], rows: [
    ['CI non retirés', d.kpis.cis], ['Applications', d.kpis.applications],
    ['Portefeuille applicatif gouverné (%)', d.kpis.portfolioCoverage], ['Actifs matériels', d.kpis.hardware],
    ['Fin de support dépassée', d.kpis.supportPassed], ['Fin de support dans les 6 mois', d.kpis.supportNear],
    ['Exactitude de la CMDB (%)', d.kpis.accuracy ?? ''], ['CI en service mesurés', d.kpis.accuracyMeasured ?? ''], ['CI sans propriétaire ni relation', d.kpis.orphans ?? ''],
    ...(d.staging ? [['Actifs à rapprocher', d.staging.toReconcile], ['Actifs en conflit', d.staging.conflicts],
      ['Actifs inconnus', d.staging.unknown]] : []),
    // CAR-20
    ...(d.resilience ? [['Services en service (résilience)', d.resilience.services], ['Services cartographiés (%)', d.resilience.mapped ?? ''],
      ['Services avec RTO et RPO cibles (%)', d.resilience.withTargets ?? ''], ['Services dont la reconstruction dépasse le RTO', d.resilience.exceedingRto],
      ['Composants critiques', d.resilience.critical], ['Composants critiques à fiche complète (%)', d.resilience.criticalComplete ?? ''],
      ['CI cartographiés', d.resilience.components], ['Tests de restauration à jour (%)', d.resilience.testsUpToDate ?? '']] : [])] },
  bars('CI par type', d.byType), bars('CI par environnement', d.byEnvironment), bars('CI par statut', d.byStatus),
  bars('Applications par criticité', d.byCriticality), bars('Support des actifs matériels', d.support),
  { title: 'CI les plus impliqués dans les incidents', header: ['Référence', 'CI', 'Type', 'Incidents'], rows: (d.topIncidentCis ?? []).map(c => [c.reference, c.title, c.ciType, c.incidents]) },
  { title: 'CI sans propriétaire ni relation', header: ['Référence', 'CI', 'Type', 'Statut'], rows: (d.orphanCis ?? []).map(c => [c.reference, c.title, c.ciType, c.status]) },
  { title: 'Actifs en fin de support', header: ['Référence', 'CI', 'Type', 'État', 'Date', 'Source'],
    rows: d.obsolete.map(o => [o.reference, o.title, o.ciType, o.state, day(o.date), o.source]) },
  ...(d.staging ? [
    { title: 'Découverte par jour', header: ['Jour', 'Nouveaux actifs', 'Rapprochés'],
      rows: d.staging.discovered.map(x => [date(x.date), x.discovered, x.reconciled]) },
    { title: 'Actifs inconnus', header: ['Nom d’hôte', 'Adresse IP', 'Type', 'Sources', zoned('Détecté le')],
      rows: d.staging.unknownAssets.map(a => [a.hostname, a.ipAddress, a.detectedType, a.sources, dateTime(a.firstSeenAt)]) },
  ] : []),
]
