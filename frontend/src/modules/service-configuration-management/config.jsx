import { api } from '../../api'
import { titleField, descriptionField, ownerField } from '../../core/fields'

export const CI_TYPES = ['Application', 'Server', 'Database', 'Network', 'Storage', 'Workstation', 'Software', 'Other', 'Data']
/** CFG-02 ; CAR-03 : « Possède », « Lit », « Écrit » vont d'une application vers des données. */
export const RELATION_TYPES = ['Depends on', 'Hosts', 'Part of', 'Connects to', 'Owns', 'Reads', 'Writes']
/** Types qui portent une identification réseau et matérielle (§ 3.2, § 3.4 de la pratique). */
export const HARDWARE_TYPES = ['Server', 'Network', 'Storage', 'Workstation']
/** CFG-44 : constructeur, numéro de série et emplacement exigés en service (un serveur peut être une VM). */
export const PHYSICAL_TYPES = ['Network', 'Storage', 'Workstation']
export const CRITICALITIES = ['Vital', 'Major', 'Standard', 'Minor']
export const APP_LIFECYCLES = ['Study', 'Development', 'Accreditation', 'In production', 'Deprecated', 'Retired']

const isApp = f => f.ciType === 'Application'
const isData = f => f.ciType === 'Data'
/** CAR-02 : une application et un jeu de données portent un RTO, un RPO et la sensibilité RGPD. */
const hasContinuity = f => isApp(f) || isData(f)
const isHardware = f => HARDWARE_TYPES.includes(f.ciType)
const IN_SERVICE = 'Required for a CI in service or out of service.'

// Gestion de la configuration des services (ITIL) : une information exacte
// et fiable sur les services et les CI, quand et où elle est nécessaire.
export const ciConfig = {
  // F15, étape 6 : fiche cible (en-tête d'action, informations en lecture par blocs).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => ({ 'Out of service': 'stop', Retired: 'stop', Scheduled: 'back' }[to]),
  stepLabel: (from, to) => ({ 'In service': 'Put in service', 'Out of service': 'Put out of service', Retired: 'Remove', Scheduled: 'Back to scheduled' }[to]),
  title: 'CI register',
  sub: 'Configuration items (CIs) and their dependencies: find a device, a piece of software or a service, and what depends on it.',
  api: api.configurationItems, basePath: '/configuration', linkType: 'ci',
  createLabel: '+ New CI', createTitle: 'New configuration item',
  empty: 'No configuration item recorded.', ownerLabel: 'That I own',
  titleLabel: 'Name', statusAtCreation: 'In service (default)',
  searchPlaceholder: 'Name, reference, application code, serial no., IP…',
  filter: { key: 'type', label: 'All types', options: CI_TYPES },
  statuses: [
    { value: 'Scheduled', tone: 'new' }, { value: 'In service', tone: 'done' },
    { value: 'Out of service', tone: 'wait' }, { value: 'Retired', tone: 'closed', manager: true },
  ],
  fields: [
    titleField('Name', 'Ex.: srv-erp-01'),
    { key: 'ciType', label: 'Type', type: 'select', options: CI_TYPES, required: true, default: 'Server' },
    { key: 'environment', label: 'Environment', type: 'select', options: ['Production', 'Acceptance', 'Development', 'Other'], required: true, default: 'Production' },
    { key: 'location', label: 'Emplacement', placeholder: 'Site > Building > Room > Rack > U, or cloud',
      hint: f => PHYSICAL_TYPES.includes(f.ciType) ? IN_SERVICE : null },
    ownerField('Owner'),
    descriptionField('Description', undefined, 3),

    // Identification technique (§ 3.2) : critères de rapprochement de la découverte (CFG-41).
    { key: '_tech', type: 'heading', label: 'Identification technique', when: isHardware },
    { key: 'ipAddress', label: 'IP address', placeholder: '10.0.0.12', when: isHardware },
    { key: 'macAddress', label: 'MAC address', placeholder: '00:1A:2B:3C:4D:5E', when: isHardware },
    { key: 'operatingSystem', label: 'Operating system / firmware', placeholder: 'Windows Server 2022, FortiOS 7.4…', when: isHardware },

    // Portefeuille applicatif (§ 3.3, CFG-43, CFG-48).
    { key: '_app', type: 'heading', label: 'Application portfolio', hint: 'Application governance.', when: isApp },
    { key: 'appCode', label: 'Application code', placeholder: 'E.g.: FIN or APP-FIN-001', hint: IN_SERVICE, when: isApp },
    { key: 'businessUnit', label: 'User department', placeholder: 'E.g.: Finance department', hint: IN_SERVICE, when: isApp },
    { key: 'businessOwnerId', nameKey: 'businessOwnerDisplayName', typeKey: 'businessOwnerType', label: 'Business owner',
      type: 'person', hint: IN_SERVICE, when: isApp },
    { key: 'technicalOwnerId', nameKey: 'technicalOwnerDisplayName', typeKey: 'technicalOwnerType', label: 'IT owner',
      type: 'person', hint: IN_SERVICE, when: isApp },
    { key: 'criticality', label: 'Criticality', type: 'select', options: CRITICALITIES, hint: IN_SERVICE, when: isApp },
    { key: 'appLifecycle', label: 'Application lifecycle', type: 'select', options: APP_LIFECYCLES,
      hint: 'Scheduled: study to accreditation; in service: in production or deprecated. Empty: derived from the status.', when: isApp },
    // Données (CAR-02) : un jeu de données, distinct du moteur « Base de données ».
    { key: '_data', type: 'heading', label: 'Data', hint: 'Continuity and sensitivity of the dataset.', when: isData },
    { key: 'rtoHours', label: 'RTO (hours)', type: 'number', when: hasContinuity },
    { key: 'rpoHours', label: 'RPO (hours)', type: 'number', when: hasContinuity },
    { key: 'gdprSensitive', label: 'GDPR', type: 'checkbox', checkboxLabel: 'Personal or sensitive data', when: hasContinuity },
    { key: 'nis2Scope', label: 'NIS 2', type: 'checkbox', checkboxLabel: 'Within the NIS 2 scope', when: isApp },

    // Actifs matériels (§ 3.4, CFG-44, CFG-47).
    { key: '_hw', type: 'heading', label: 'Hardware asset', hint: 'Identification and lifecycle.', when: isHardware },
    { key: 'vendor', label: 'Vendor', placeholder: 'Cisco, Dell, HPE…', when: isHardware,
      hint: f => PHYSICAL_TYPES.includes(f.ciType) ? IN_SERVICE : null },
    { key: 'model', label: 'Model', when: isHardware },
    { key: 'serialNumber', label: 'Serial number', when: isHardware,
      hint: f => PHYSICAL_TYPES.includes(f.ciType) ? IN_SERVICE : 'Optional for a virtual server.' },
    { key: 'purchaseDate', label: 'Acquisition date', type: 'date', when: isHardware },
    { key: 'warrantyExpiry', label: 'End of warranty', type: 'date', when: isHardware },
    { key: 'endOfSupport', label: 'Vendor end of support', type: 'date', when: isHardware },
  ],
  columns: [
    { h: 'Type', v: r => r.ciType },
    { h: 'Environment', fold: true, v: r => r.environment },
    { h: 'Owner', fold: true, v: r => r.ownerDisplayName || '—' },
  ],
  help: 'A CI in service has an owner. Two CIs that are not retired do not carry the same name in the same environment, nor the same application code or serial number.',
  linkHint: 'Services provided, incidents and changes affecting this CI…',
}

/** Libellés des sources de découverte et des types de scan. */
export const SOURCE_LABELS = { IpSweep: 'IP sweep', Snmp: 'SNMP', ActiveDirectory: 'Active Directory', Ssh: 'SSH', Proxmox: 'Proxmox VE', VCenter: 'vCenter', WinRm: 'WinRM', Agent: 'Inventory agent' }
export const RULE_LABELS = { SerialNumber: 'Serial number', MacAddress: 'MAC address', Hostname: 'Host name', IpAddress: 'IP address', None: 'None' }
/** Ton des statuts du sas de staging (badges). */
export const STAGING_TONES = { 'To reconcile': 't-progress', 'In conflict': 't-bad', 'Reconciled': 't-done', 'Ignored': 't-closed' }
export const JOB_TONES = { 'Never run': 't-closed', 'Queued': 't-new', 'In progress': 't-progress', 'Succeeded': 't-done', 'Failed': 't-bad' }
export const SUPPORT_TONES = { 'End of support passed': 't-bad', 'End of support near': 't-wait', 'Supported': 't-done', 'Not specified': 't-closed' }
export const WARRANTY_TONES = { 'Expired': 't-bad', 'Expiring soon': 't-wait', 'Under warranty': 't-done', 'Not specified': 't-closed' }
