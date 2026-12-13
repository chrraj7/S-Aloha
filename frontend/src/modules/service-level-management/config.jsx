import { api } from '../../api'
import { titleField, descriptionField, ownerField, calendarFr } from '../../core/fields'

// Service level management (ITIL): set clear, business-based targets
// for service levels, and assess delivery against these targets.
export const serviceConfig = {
  // F15, step 6: target record (action header, information in reading mode by blocks).
  // Intent of the step (main button of the record): a step that stops or goes back is never the filled button.
  stepIntent: (from, to) => ({ Retired: 'stop', 'In design': 'back' }[to]),
  stepLabel: (from, to) => ({ 'In service': 'Put in service', Retired: 'Remove', 'In design': 'Back to design' }[to]),
  title: 'Service catalogue',
  sub: 'Services delivered to the business, with their criticality and their service hours. Maintained by managers.',
  api: api.services, basePath: '/services', linkType: 'service', managerOnly: true,
  createLabel: '+ New service', createTitle: 'New service', titleLabel: 'Service',
  empty: 'No service in the catalogue.', statusAtCreation: 'In design (default)',
  statuses: [{ value: 'In design', tone: 'new' }, { value: 'In service', tone: 'done' }, { value: 'Retired', tone: 'closed' }],
  fields: [
    titleField('Service name', 'E.g.: Mail'),
    { key: 'criticality', label: 'Criticality', type: 'select', options: ['Low', 'Medium', 'High'], required: true, default: 'Medium' },
    { key: 'serviceHours', label: 'Service hours (label)', placeholder: 'E.g.: Mon–Fri 7am–7pm' },
    // SLM-14: structured service hours; all empty = 24/7. SLA times are counted within them.
    { key: 'workingDays', label: 'Working days', placeholder: '1,2,3,4,5 (1 = Monday … 7 = Sunday); empty: all' },
    { key: 'openingTime', label: 'Opening', type: 'time' },
    { key: 'closingTime', label: 'Closing', type: 'time' },
    // ORG-15: without a time zone, the service follows the organisation's.
    { key: 'timeZone', label: 'Time zone', placeholder: 'Europe/Paris, Indian/Antananarivo… (empty: the organisation\'s)' },
    { key: 'holidays', label: 'Public holidays', type: 'textarea', rows: 2, placeholder: 'YYYY-MM-DD, one per line or separated by spaces' },
    // CAR-04: continuity targets of the service, compared with those of its applications and data.
    { key: 'rtoHours', label: 'Target RTO (hours)', type: 'number', hint: 'Maximum acceptable downtime.' },
    { key: 'rpoHours', label: 'Target RPO (hours)', type: 'number', hint: 'Acceptable data loss.' },
    ownerField('Service owner'),
    descriptionField('Description', 'What the service brings to users', 3),
  ],
  columns: [
    { h: 'Criticality', v: r => r.criticality },
    { h: 'Service hours', fold: true, v: r => r.serviceHours || '—' },
    { h: 'Owner', fold: true, v: r => r.ownerDisplayName || '—' },
  ],
  linkHint: 'CIs that support the service, requests that concern it…',
  // ORG-16: the organisation's working calendar prefills a new service.
  createDefaults: () => api.organisation.calendar()
    .then(c => ({ workingDays: c.workingDays, openingTime: c.openingTime, closingTime: c.closingTime, holidays: c.holidays })),
}

const hours = (p) => ({ key: 'resolutionHours' + p, label: `Resolution ${p} (hours)`, type: 'number' })
// SLM-13: response times, optional; when given, they are complete and do not exceed the resolution.
const response = (p) => ({ key: 'responseHours' + p, label: `Response ${p} (hours)`, type: 'number' })

/** SLA configuration: the list of catalogue services feeds the choice of service. */
export const agreementConfig = (services) => ({
  // F15, step 6: target record (action header, information in reading mode by blocks).
  // Intent of the step (main button of the record): a step that stops or goes back is never the filled button.
  stepIntent: (from, to) => ({ Expired: 'stop', Draft: 'back' }[to]),
  stepLabel: (from, to) => ({ 'Active': 'Put in force', Expired: 'Mark expired', Draft: 'Back to draft' }[to]),
  title: 'Agreements (SLA)',
  sub: 'Service level agreements: targets agreed with customers (availability, response and resolution times by priority) and reviews.',
  api: api.agreements, basePath: '/agreements', linkType: 'agreement', managerOnly: true,
  createLabel: '+ New SLA', createTitle: 'New service level agreement',
  empty: 'No SLA recorded.',
  statuses: [{ value: 'Draft', tone: 'new' }, { value: 'Active', tone: 'done' }, { value: 'Expired', tone: 'closed' }],
  fields: [
    titleField('Title', 'E.g.: Mail SLA — Finance department'),
    { key: 'serviceId', label: 'Service', type: 'select', required: true, numeric: true, default: services[0]?.id,
      options: services.map(s => ({ value: s.id, label: `${s.title} (${s.reference})` })) },
    { key: 'customer', label: 'Customer', placeholder: 'Department, entity, business…' },
    { key: 'availabilityTarget', label: 'Target availability (%)', type: 'number' },
    // SLM-20, SLM-23: without a target, compliance is measured but no alert is raised.
    { key: 'complianceTarget', label: 'Compliance target (% of incidents resolved on time)', type: 'number' },
    hours('P1'), hours('P2'), hours('P3'), hours('P4'),
    response('P1'), response('P2'), response('P3'), response('P4'),
    { key: 'validFrom', label: 'Valid from', type: 'date' },
    { key: 'validTo', label: 'to', type: 'date' },
    { key: 'reviewDate', label: 'Next review', type: 'date' },
    ownerField('Agreement owner'),
    descriptionField('Commitments and exclusions', undefined, 3),
  ],
  columns: [
    { h: 'Service', v: r => r.service?.title ?? '—' },
    { h: 'Customer', fold: true, v: r => r.customer || '—' },
    { h: 'Availability', fold: true, v: r => (r.availabilityTarget != null ? r.availabilityTarget + ' %' : '—') },
    { h: 'Review', v: r => calendarFr(r.reviewDate) },
  ],
  linkHint: 'Services and CIs covered by the agreement…',
})
