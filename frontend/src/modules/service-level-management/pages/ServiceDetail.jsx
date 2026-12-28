import React, { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { api } from '../../../api'
import RecordDetail from '../../../core/components/RecordDetail'
import { calendarFr } from '../../../core/fields'
import { serviceConfig } from '../config'
import CmdbMapPanel from '../../service-configuration-management/map/CmdbMapPanel'
import ServiceReconstruction from '../../service-configuration-management/components/ServiceReconstruction'
import DataTable from '../../../core/components/DataTable'
import ServiceProof from '../../service-continuity-management/components/ServiceProof'

/** Accords de niveau de service rattachés au service. */
function Agreements({ service }) {
  return (
    <div className="card">
      <h3 className="card-title">Accords de niveau de service ({service.agreements.length})</h3>
      {service.agreements.length === 0
        ? <p className="secondary small">Aucun SLA pour ce service. <Link to="/agreements">Créer un SLA →</Link></p>
        : <DataTable wrap={false} rows={service.agreements} columns={[
          { h: 'Référence', cell: 'ref', v: a => <Link to={'/agreements/' + a.id}><b>{a.reference}</b></Link> },
          { h: 'Intitulé', cell: 'title', v: a => a.title },
          { h: 'Client', v: a => a.customer },
          { h: 'Disponibilité', v: a => a.availabilityTarget != null ? a.availabilityTarget + ' %' : null },
          { h: 'Revue', v: a => calendarFr(a.reviewDate) },
          { h: 'Statut', cell: 'status', v: a => a.status },
        ]} />}
    </div>
  )
}

/** CFG-18, CAR-09 : un service En service dont un CI de sa carte est Hors service est signalé « dégradé », avec le chemin. */
export function Degradation({ service }) {
  const [d, setD] = useState(null)
  useEffect(() => { Promise.resolve().then(() => api.services.degradation(service.id)).then(setD).catch(() => setD(null)) }, [service.id, service.status])
  if (!d?.degraded) return null
  // PER-08, CAR-08 : un CI d'un autre périmètre compte, sans référence ni lien.
  const name = c => c.hidden ? <i>{c.title}</i> : <><Link to={'/configuration/' + c.id}>{c.reference}</Link> {c.title}</>
  return (
    <div className="notice warn gap-above" role="alert">
      <b>Service dégradé</b> : {d.cis.length === 1 ? 'un CI dont il dépend est' : `${d.cis.length} CI dont il dépend sont`} hors service —{' '}
      {d.cis.map((c, i) => <React.Fragment key={i}>{i > 0 && ', '}{name(c)}
        {c.path?.length > 1 && <span className="secondary">
          {' '}(par {c.path.slice(0, -1).map((s, j) => <React.Fragment key={j}>{j > 0 && ' → '}{s.hidden ? <i>{s.title}</i> : s.reference}</React.Fragment>)})
        </span>}</React.Fragment>)}.
    </div>
  )
}

export default function ServiceDetail() {
  return <RecordDetail config={serviceConfig} tab={[{ label: 'Accords (SLA)', render: r => <Agreements service={r} /> }, {
    // CAR-05 : la carte du service, du métier à l'infrastructure.
    label: 'Cartographie',
    render: r => <CmdbMapPanel reloadKey={r.id} csvName={`tafarina-cartographie-${r.reference}.csv`} load={() => api.services.map(r.id)} />,
  }, {
    // CAR-16, CAR-18 : ordre et durée de reconstruction du service.
    label: 'Reconstruction',
    render: r => <ServiceReconstruction service={r} />,
  }]}>
    {r => <><Degradation service={r} /><ServiceProof service={r} /></>}
  </RecordDetail>
}
