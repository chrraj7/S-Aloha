import React, { useEffect, useId, useRef, useState } from 'react'
import { Link, useSearchParams } from 'react-router-dom'
import { api, getUser } from '../../../api'
import { dateFr, dateTimeFr, calendarFr, todayIso } from '../../../core/fields'
import PerimeterSelect from '../../../core/components/PerimeterSelect'
import usePerimeters, { perimeterName } from '../../../core/usePerimeters'
import useManagesPerimeter from '../../../core/useManagesPerimeter'
import { useFeatures } from '../../../core/features'
import { JOB_TONES, SOURCE_LABELS } from '../config'
import Notice from '../../../core/components/Notice'
import { confirmAction } from '../../../core/components/ConfirmDialog'
import Tabs, { useTabs } from '../../../core/components/Tabs'
import Loading from '../../../core/components/Loading'
import CopyButton from '../../../core/components/CopyButton'
import DataTable from '../../../core/components/DataTable'
import EmptyState from '../../../core/components/EmptyState'

/**
 * Date et cause d'une révocation, date et auteur d'un accord, date d'enrôlement (#990) : de quoi relire les révocations
 * et rapprocher un agent remplacé de celui qui l'a remplacé. Un réenrôlement révoque l'agent en place sous le nom
 * « Réenrôlement » (`AgentsController.ApproveAgents`), qui n'est pas une personne.
 */
function AgentHistory({ agent: a }) {
  const revoked = a.revokedAt && (a.revokedBy === 'Réenrôlement'
    ? `Révoqué le ${dateTimeFr(a.revokedAt)}, remplacé par un réenrôlement`
    : `Révoqué le ${dateTimeFr(a.revokedAt)}${a.revokedBy ? `, par ${a.revokedBy}` : ''}`)
  const approved = a.approvedAt && `Accordé le ${dateTimeFr(a.approvedAt)}${a.approvedBy ? `, par ${a.approvedBy}` : ''}`
  return <>
    {revoked && <div className="small">{revoked}</div>}
    {approved && <div className="small muted">{approved}</div>}
    {a.enrolledAt && <div className="small muted">Enrôlé le {dateTimeFr(a.enrolledAt)}</div>}
  </>
}

const SSH_HELP = 'Inventaire en lecture seule, sans sudo : système, constructeur, logiciels installés, services actifs, ports en écoute, connexions établies (flux proposés). '
  + 'La clé d’hôte est retenue au premier contact ; si elle change, l’hôte est refusé jusqu’à acceptation par l’Admin.'
/** Types de scan : cible attendue et types d'identifiant du coffre utilisables. */
const SCAN_TYPES = {
  IpSweep: { label: 'Balayage IP', target: 'Réseau CIDR (/24 au plus) ou adresse, ex. 192.168.1.0/24', credentials: [],
    help: 'Ping et sondage TCP des ports témoins, nom par DNS inverse, bannières SSH et HTTP des ports ouverts. Sans identifiant.' },
  Snmp: { label: 'SNMP v2c ou v3', target: 'Réseau CIDR (/24 au plus) ou adresse', credentials: ['SnmpV3', 'SnmpV2c'],
    help: 'Lecture seule (sysDescr, sysName, sysLocation, n° de série, interfaces) avec une communauté v2c ou un utilisateur v3 du coffre.' },
  ActiveDirectory: { label: 'Active Directory', target: 'BaseDN facultatif (sinon celle de l’annuaire configuré)', credentials: ['WindowsDomain'],
    help: 'Comptes d’ordinateur actifs. Compte de domaine du coffre facultatif (sinon le compte de service de l’API).' },
  Ssh: { label: 'Inventaire SSH (Linux, Unix)', target: 'Réseau CIDR (/24 au plus) ou adresse', credentials: ['Ssh'], help: SSH_HELP },
  Proxmox: { label: 'Proxmox VE', target: 'Adresse de l’API, ex. https://pve.corp.local:8006', credentials: ['ProxmoxToken'],
    help: 'Nœuds, machines virtuelles et conteneurs, avec un jeton d’API en lecture seule (rôle PVEAuditor). Relation « Héberge » proposée.' },
  WinRm: { label: 'Inventaire WinRM (Windows)', target: 'Réseau CIDR (/24 au plus) ou adresse', credentials: ['WindowsDomain'],
    help: 'WS-Management sur HTTPS (5986), compte de domaine ou local membre de « Remote Management Users » et autorisé à lire WMI : système, '
      + 'constructeur, ports en écoute, connexions (flux proposés). Logiciels et services actifs : en général, compte administrateur de l’hôte.' },
  VCenter: { label: 'VMware vCenter', target: 'Adresse de vCenter, ex. https://vcenter.corp.local', credentials: ['VCenter'],
    help: 'Hôtes ESXi et machines virtuelles (vCenter 7 et suivants), avec un compte en lecture seule. Relation « Héberge » proposée.' },
}
const CREDENTIAL_TYPES = {
  SnmpV3: { label: 'Utilisateur SNMP v3', secret: 'Phrase d’authentification' },
  SnmpV2c: { label: 'Communauté SNMP v2c', secret: 'Communauté' },
  WindowsDomain: { label: 'Compte de domaine Windows', secret: 'Mot de passe' },
  Ssh: { label: 'Compte SSH', secret: 'Mot de passe' },
  ProxmoxToken: { label: 'Jeton d’API Proxmox VE', secret: 'Secret du jeton' },
  VCenter: { label: 'Compte vCenter', secret: 'Mot de passe' },
}
// SNMP v3 (CFG-51) : MD5 et DES, cassés, ne sont pas proposés.
const V3_AUTH = [{ value: 'SHA256', label: 'SHA-256 (recommandé)' }, { value: 'SHA384', label: 'SHA-384' },
  { value: 'SHA512', label: 'SHA-512' }, { value: 'SHA1', label: 'SHA-1 (équipements anciens)' }]
const V3_PRIV = [{ value: 'AES', label: 'AES-128 (recommandé)' }, { value: 'AES192', label: 'AES-192' },
  { value: 'AES256', label: 'AES-256' }, { value: 'None', label: 'Aucun (authentification seule)' }]
const BUSY = ['En file', 'En cours']
const blankJob = { name: '', scanType: 'IpSweep', targetRange: '', portList: '', credentialId: '', frequencyHours: 24,
  windowStart: '20:00', windowEnd: '06:00', isActive: true, assistedCmdb: false }

/** Types de scan sans identifiant du coffre : les seuls qu'un gestionnaire crée lui-même (CFG-46). */
const OPEN_SCAN_TYPES = ['IpSweep', 'ActiveDirectory']

function JobForm({ job, credentials, isAdmin, onSaved, onCancel }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const perimeters = usePerimeters().filter(p => ['Admin', 'Manager'].includes(p.role))
  const [f, setF] = useState(() => job ? { ...blankJob, ...job, credentialId: job.credentialId ?? '', portList: job.portList ?? '',
    windowStart: job.windowStart ?? '', windowEnd: job.windowEnd ?? '' } : blankJob)
  const [perimeterId, setPerimeterId] = useState(job?.perimeterId ?? null)
  const [error, setError] = useState('')
  const cmdb = useFeatures().has('assisted-cmdb')
  // CMA-12 : l'aide au sas coupée par l'Admin, l'option est masquée (sans effet) ; illisible, elle reste offerte.
  const [stagingHelp, setStagingHelp] = useState(true)
  useEffect(() => {
    if (!cmdb) return
    Promise.resolve().then(() => api.assistedCmdb.settings()).then(s => setStagingHelp(s.stagingHelp !== false)).catch(() => setStagingHelp(true))
  }, [cmdb])
  const assisted = cmdb && stagingHelp
  // Un seul périmètre géré (parmi d'autres consultés) : pas de choix à faire, il est retenu d'office.
  useEffect(() => { if (!job && perimeterId === null && perimeters.length === 1) setPerimeterId(perimeters[0].id) }, [perimeters.length])
  const set = patch => setF(prev => ({ ...prev, ...patch }))
  const type = SCAN_TYPES[f.scanType]
  // CFG-46 : une tâche qui utilise un identifiant du coffre est fixée par l'Admin (type, cible,
  // port, identifiant) ; le gestionnaire la renomme, la planifie, l'active et la lance.
  const locked = !isAdmin && !!job?.credentialId
  const scanTypes = Object.entries(SCAN_TYPES).filter(([k]) => isAdmin || locked || OPEN_SCAN_TYPES.includes(k))
  const usable = credentials.filter(c => type.credentials.includes(c.credentialType) && (!perimeterId || c.perimeterId === perimeterId))
  const save = () => {
    const dto = { ...f, credentialId: f.credentialId ? Number(f.credentialId) : null, frequencyHours: Number(f.frequencyHours) || 0,
      windowStart: f.windowStart || null, windowEnd: f.windowEnd || null, perimeterId }
    ;(job ? api.discovery.jobs.update(job.id, dto) : api.discovery.jobs.create(dto)).then(onSaved).catch(e => setError(e.message))
  }
  return (
    <div className="card gap-below">
      <h3 className="card-title">{job ? `Modifier « ${job.name} »` : 'Nouvelle tâche de scan'}</h3>
      {error && <div className="error" role="alert">{error}</div>}
      {!job && <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />}
      <div className="form-grid">
        <div className="field"><label htmlFor={fid + '-1'}>Nom *</label>
          <input id={fid + '-1'} value={f.name} onChange={e => set({ name: e.target.value })} placeholder="Ex. : Réseau du siège" /></div>
        <div className="field"><label htmlFor={fid + '-2'}>Type de scan *</label>
          <select id={fid + '-2'} value={f.scanType} onChange={e => set({ scanType: e.target.value, credentialId: '' })} disabled={locked}>
            {scanTypes.map(([k, t]) => <option key={k} value={k}>{t.label}</option>)}
          </select>
          <small className="field-hint">{type.help}</small></div>
        {locked && <p className="field full field-hint" id={fid + '-fixe'}>Ce scan utilise un identifiant du coffre : son type, sa cible, son port
          et son identifiant sont fixés par l’Admin. Vous le renommez, le planifiez, l’activez ou le lancez.</p>}
        {!isAdmin && !locked && <p className="field full field-hint">Les scans qui utilisent un identifiant du coffre (SNMP, SSH, WinRM,
          Proxmox VE, vCenter) sont créés par l’Admin ; vous les lancez et les planifiez ensuite.</p>}
        <div className="field full"><label htmlFor={fid + '-3'}>Cible{f.scanType !== 'ActiveDirectory' && ' *'}</label>
          <input id={fid + '-3'} value={f.targetRange} onChange={e => set({ targetRange: e.target.value })} placeholder={type.target}
            disabled={locked} aria-describedby={locked ? fid + '-fixe' : undefined} /></div>
        {f.scanType === 'IpSweep' && <div className="field full"><label htmlFor={fid + '-4'}>Ports TCP sondés</label>
          <input id={fid + '-4'} value={f.portList} onChange={e => set({ portList: e.target.value })} placeholder="Par défaut : 22,80,443,135,445,3389,5985,9100" />
          <small className="field-hint">Séparés par des virgules, 50 au plus.</small></div>}
        {['Ssh', 'WinRm'].includes(f.scanType) && <div className="field"><label htmlFor={fid + '-5'}>{f.scanType === 'Ssh' ? 'Port SSH' : 'Port WinRM (HTTPS)'}</label>
          <input id={fid + '-5'} value={f.portList} onChange={e => set({ portList: e.target.value })} placeholder={f.scanType === 'Ssh' ? '22' : '5986'} inputMode="numeric"
            disabled={locked} aria-describedby={locked ? fid + '-fixe' : undefined} /></div>}
        {type.credentials.length > 0 && (isAdmin || locked) && <div className="field"><label htmlFor={fid + '-6'}>Identifiant du coffre{f.scanType !== 'ActiveDirectory' && ' *'}</label>
          <select id={fid + '-6'} value={f.credentialId} onChange={e => set({ credentialId: e.target.value })} disabled={locked}
            aria-describedby={locked ? fid + '-fixe' : undefined}>
            <option value="">{f.scanType === 'ActiveDirectory' ? 'Compte de service de l’API' : '— Choisir —'}</option>
            {usable.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          {usable.length === 0 && <small className="field-hint">Aucun identifiant « {type.credentials.map(t => CREDENTIAL_TYPES[t].label).join(' » ou « ')} » : l’Admin l’ajoute dans l’onglet Identifiants.</small>}
        </div>}
        <div className="field"><label htmlFor={fid + '-7'}>Fréquence (heures)</label>
          <input id={fid + '-7'} type="number" min="0" value={f.frequencyHours} onChange={e => set({ frequencyHours: e.target.value })} />
          <small className="field-hint">0 : lancement manuel seulement.</small></div>
        <div className="field"><span className="field-label">Fenêtre de scan</span>
          <span className="time-range">
            <input type="time" value={f.windowStart} onChange={e => set({ windowStart: e.target.value })} aria-label="Début de la fenêtre" />
            à <input type="time" value={f.windowEnd} onChange={e => set({ windowEnd: e.target.value })} aria-label="Fin de la fenêtre" />
          </span>
          <small className="field-hint">Heure locale ; hors heures ouvrées de préférence. Vide : à toute heure.</small></div>
        <div className="field"><span className="field-label">État</span>
          <label className="check"><input type="checkbox" checked={f.isActive} onChange={e => set({ isActive: e.target.checked })} /> Active (lancements planifiés)</label></div>
        {/* CMA-08 : à la fin de la tâche, la CMDB assistée propose un CI candidat ou un type pour les actifs laissés au sas. */}
        {assisted && <div className="field"><span className="field-label">CMDB assistée</span>
          <label className="check"><input type="checkbox" checked={!!f.assistedCmdb} onChange={e => set({ assistedCmdb: e.target.checked })} /> Analyser avec la CMDB assistée</label>
          <small className="field-hint">Pour les actifs laissés au sas : un CI candidat ou un type, à décider sur la fiche de l’actif.</small></div>}
      </div>
      <div className="actions">
        <button className="btn" onClick={save} disabled={!f.name.trim()}>Enregistrer</button>
        <button className="btn ghost" onClick={onCancel}>Annuler</button>
      </div>
    </div>
  )
}

/** Tâches de scan (CFG-46) : planification, lancement immédiat, suivi du dernier passage. */
function Jobs({ isAdmin }) {
  const [jobs, setJobs] = useState(null)
  const [credentials, setCredentials] = useState([])
  const [editing, setEditing] = useState(null)       // null, 'new' ou une tâche
  const [error, setError] = useState('')
  const perimeters = usePerimeters()
  const timer = useRef(null)
  const load = () => api.discovery.jobs.list().then(setJobs).catch(e => setError(e.message))
  useEffect(() => {
    load()
    api.discovery.credentials.list().then(r => setCredentials(r.items)).catch(() => setCredentials([]))
  }, [])
  // Un scan en file ou en cours : l'écran se rafraîchit jusqu'à la fin.
  useEffect(() => {
    clearTimeout(timer.current)
    if (jobs?.some(j => BUSY.includes(j.lastStatus))) timer.current = setTimeout(load, 3000)
    return () => clearTimeout(timer.current)
  }, [jobs])

  const run = j => api.discovery.jobs.run(j.id).then(load).catch(e => setError(e.message))
  const remove = j => confirmAction({ title: `Supprimer la tâche « ${j.name} » ?`, body: 'Les actifs déjà découverts restent dans le sas.', confirmLabel: 'Supprimer', danger: true })
    .then(ok => ok && api.discovery.jobs.remove(j.id).then(load).catch(e => setError(e.message)))
  const saved = () => { setEditing(null); load() }

  return (
    <>
      {error && <div className="error" role="alert">{error}</div>}
      {editing ? <JobForm job={editing === 'new' ? null : editing} credentials={credentials} isAdmin={isAdmin} onSaved={saved} onCancel={() => setEditing(null)} />
        : <div className="toolbar">
            {/* Liste vide : l'état vide, dessous, porte déjà le bouton de création — un seul bouton plein pour une action. */}
            {jobs?.length !== 0 && <button className="btn" onClick={() => setEditing('new')}>+ Nouvelle tâche de scan</button>}
            <Link className="btn ghost push-right" to="/configuration/staging">Ouvrir le sas de staging</Link></div>}
      {jobs?.length === 0 && !editing && (
        <EmptyState title="Aucune tâche de scan" action={<button className="btn" onClick={() => setEditing('new')}>Créer une première tâche</button>}>
          Commencez par un balayage IP d’un réseau de /24 : les équipements trouvés arrivent dans le sas de staging, sans rien modifier dans la CMDB.</EmptyState>
      )}
      {jobs?.length > 0 && (
        <DataTable rows={jobs} columns={[
          { h: 'Tâche', v: j => <><b>{j.name}</b><div className="muted small">{SCAN_TYPES[j.scanType]?.label ?? j.scanType}
            {j.credential && ` · ${j.credential.name}`}{perimeters.length > 1 && ` · ${perimeterName(perimeters, j.perimeterId)}`}</div></> },
          { h: 'Cible', className: 'mono small', v: j => j.targetRange || 'Annuaire configuré' },
          { h: 'Planification', className: 'small', v: j => <>{!j.isActive ? 'Désactivée' : j.frequencyHours === 0 ? 'Manuelle' : `Toutes les ${j.frequencyHours} h`}
            {j.isActive && j.frequencyHours > 0 && j.windowStart && <div className="muted">entre {j.windowStart} et {j.windowEnd}</div>}</> },
          { h: 'Dernier passage', cell: 'wide', v: j => <><span className={'badge ' + (JOB_TONES[j.lastStatus] ?? 't-closed')}>{j.lastStatus}</span>
            {j.lastRunAt && <div className="muted small">{dateTimeFr(j.lastRunAt)}{j.lastFoundCount != null && ` · ${j.lastFoundCount} équipement(s)`}</div>}
            {j.lastError && <div className="small text-danger">{j.lastError}</div>}</> },
          { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: j => <>
            <button className="btn small" onClick={() => run(j)} disabled={BUSY.includes(j.lastStatus)}>
              {BUSY.includes(j.lastStatus) ? j.lastStatus + '…' : 'Lancer'}</button>
            <button className="btn ghost small" onClick={() => setEditing(j)}>Modifier</button>
            {isAdmin && <button className="btn ghost small danger" onClick={() => remove(j)} aria-label={`Supprimer ${j.name}`}>Supprimer</button>}</> },
        ]} />
      )}
    </>
  )
}

function CredentialForm({ credential, onSaved, onCancel }) {
  const fid = useId() // libellés associés à leurs champs (accessibilité)
  const perimeters = usePerimeters()
  const [f, setF] = useState({ name: credential?.name ?? '', credentialType: credential?.credentialType ?? 'SnmpV2c',
    username: credential?.username ?? '', domain: credential?.domain ?? '', secret: '',
    authProtocol: credential?.authProtocol ?? 'SHA256', privProtocol: credential?.privProtocol ?? 'AES', privacySecret: '',
    sshMethod: 'password', privateKey: '', keyPassphrase: '' })
  const [perimeterId, setPerimeterId] = useState(null)
  const [error, setError] = useState('')
  const set = patch => setF(prev => ({ ...prev, ...patch }))
  const kind = CREDENTIAL_TYPES[f.credentialType]
  // SSH : seul le moyen choisi (mot de passe ou clé) part vers l'API.
  const payload = () => {
    const { sshMethod, ...dto } = f
    if (f.credentialType !== 'Ssh') return { ...dto, privateKey: null, keyPassphrase: null }
    return sshMethod === 'key' ? { ...dto, secret: null } : { ...dto, privateKey: null, keyPassphrase: null }
  }
  const save = () => (credential ? api.discovery.credentials.update(credential.id, payload())
    : api.discovery.credentials.create({ ...payload(), perimeterId })).then(onSaved).catch(e => setError(e.message))
  const sshKey = f.credentialType === 'Ssh' && f.sshMethod === 'key'
  return (
    <div className="card gap-below">
      <h3 className="card-title">{credential ? `Modifier « ${credential.name} »` : 'Nouvel identifiant'}</h3>
      {error && <div className="error" role="alert">{error}</div>}
      {!credential && <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />}
      <div className="form-grid">
        <div className="field"><label htmlFor={fid + '-8'}>Nom *</label>
          <input id={fid + '-8'} value={f.name} onChange={e => set({ name: e.target.value })} placeholder="Ex. : Communauté SNMP du siège" /></div>
        <div className="field"><label htmlFor={fid + '-9'}>Type *</label>
          <select id={fid + '-9'} value={f.credentialType} onChange={e => set({ credentialType: e.target.value })} disabled={credential?.usedBy > 0}>
            {Object.entries(CREDENTIAL_TYPES).map(([k, t]) => <option key={k} value={k}>{t.label}</option>)}
          </select></div>
        {f.credentialType === 'WindowsDomain' && <>
          <div className="field"><label htmlFor={fid + '-10'}>Compte *</label>
            <input id={fid + '-10'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="svc-decouverte" autoComplete="off" /></div>
          <div className="field"><label htmlFor={fid + '-11'}>Domaine</label>
            <input id={fid + '-11'} value={f.domain} onChange={e => set({ domain: e.target.value })} placeholder="MONDOMAINE" autoComplete="off" /></div>
        </>}
        {f.credentialType === 'ProxmoxToken' && <div className="field"><label htmlFor={fid + '-12'}>Identifiant du jeton *</label>
          <input id={fid + '-12'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="inventaire@pve!tafarina" autoComplete="off" />
          <small className="field-hint">utilisateur@royaume!nom du jeton ; rôle PVEAuditor suffisant.</small></div>}
        {f.credentialType === 'VCenter' && <div className="field"><label htmlFor={fid + '-13'}>Compte *</label>
          <input id={fid + '-13'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="inventaire@vsphere.local" autoComplete="off" />
          <small className="field-hint">Rôle Lecture seule suffisant.</small></div>}
        {f.credentialType === 'Ssh' && <>
          <div className="field"><label htmlFor={fid + '-14'}>Compte *</label>
            <input id={fid + '-14'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="svc-inventaire" autoComplete="off" />
            <small className="field-hint">Compte sans droits d’administration : l’inventaire n’utilise pas sudo.</small></div>
          <div className="field"><label htmlFor={fid + '-15'}>Authentification</label>
            <select id={fid + '-15'} value={f.sshMethod} onChange={e => set({ sshMethod: e.target.value })} aria-label="Authentification SSH">
              <option value="password">Mot de passe</option>
              <option value="key">Clé privée</option>
            </select></div>
        </>}
        {sshKey && <>
          <div className="field full"><label htmlFor={fid + '-16'}>Clé privée{!credential && ' *'}</label>
            <textarea id={fid + '-16'} rows={5} value={f.privateKey} onChange={e => set({ privateKey: e.target.value })} spellCheck={false}
              placeholder={credential ? 'Laisser vide pour conserver la clé actuelle' : '-----BEGIN OPENSSH PRIVATE KEY-----'} aria-label="Clé privée" />
            <small className="field-hint">OpenSSH ou PEM ; chiffrée dès l’enregistrement, jamais réaffichée.</small></div>
          <div className="field"><label htmlFor={fid + '-17'}>Phrase de la clé</label>
            <input id={fid + '-17'} type="password" value={f.keyPassphrase} onChange={e => set({ keyPassphrase: e.target.value })} autoComplete="new-password"
              placeholder="Si la clé est protégée" aria-label="Phrase de la clé" /></div>
        </>}
        {f.credentialType === 'SnmpV3' && <>
          <div className="field"><label htmlFor={fid + '-18'}>Utilisateur (securityName) *</label>
            <input id={fid + '-18'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="svc-snmp" autoComplete="off" /></div>
          <div className="field"><label htmlFor={fid + '-19'}>Authentification</label>
            <select id={fid + '-19'} value={f.authProtocol} onChange={e => set({ authProtocol: e.target.value })}>
              {V3_AUTH.map(p => <option key={p.value} value={p.value}>{p.label}</option>)}
            </select></div>
          <div className="field"><label htmlFor={fid + '-20'}>Chiffrement</label>
            <select id={fid + '-20'} value={f.privProtocol} onChange={e => set({ privProtocol: e.target.value })}>
              {V3_PRIV.map(p => <option key={p.value} value={p.value}>{p.label}</option>)}
            </select></div>
        </>}
        {!sshKey && <div className="field"><label htmlFor={fid + '-21'}>{kind.secret}{!credential && ' *'}</label>
          <input id={fid + '-21'} type="password" value={f.secret} onChange={e => set({ secret: e.target.value })} autoComplete="new-password"
            placeholder={credential ? 'Laisser vide pour conserver l’actuel' : ''} />
          <small className="field-hint">Chiffré dès l’enregistrement ; jamais réaffiché.{f.credentialType === 'SnmpV3' && ' 8 caractères au moins.'}</small></div>}
        {f.credentialType === 'SnmpV3' && f.privProtocol !== 'None' && (
          <div className="field"><label htmlFor={fid + '-22'}>Phrase de chiffrement{!credential && ' *'}</label>
            <input id={fid + '-22'} type="password" value={f.privacySecret} onChange={e => set({ privacySecret: e.target.value })} autoComplete="new-password"
              placeholder={credential ? 'Laisser vide pour conserver l’actuelle' : ''} />
            <small className="field-hint">8 caractères au moins.</small></div>
        )}
      </div>
      <div className="actions">
        <button className="btn" onClick={save} disabled={!f.name.trim() || (!credential && !(sshKey ? f.privateKey.trim() : f.secret))}>Enregistrer</button>
        <button className="btn ghost" onClick={onCancel}>Annuler</button>
      </div>
    </div>
  )
}

/** Coffre d'identifiants (CFG-45), Admin : communautés SNMP v2c, utilisateurs SNMP v3, comptes de domaine. */
function Credentials() {
  const [data, setData] = useState(null)
  const [editing, setEditing] = useState(null)
  const [error, setError] = useState('')
  const load = () => api.discovery.credentials.list().then(setData).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const remove = c => confirmAction({ title: `Supprimer « ${c.name} » du coffre ?`, confirmLabel: 'Supprimer', danger: true })
    .then(ok => ok && api.discovery.credentials.remove(c.id).then(load).catch(e => setError(e.message)))
  if (!data) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  return (
    <>
      {error && <div className="error" role="alert">{error}</div>}
      {!data.vaultConfigured && <div className="notice warn">
        Le coffre n’est pas configuré : définir <code>Discovery:VaultKey</code> (32 caractères au moins) dans la configuration de l’API
        avant d’enregistrer un identifiant. Ne plus la changer ensuite : les secrets déjà chiffrés deviendraient illisibles.
      </div>}
      {editing ? <CredentialForm credential={editing === 'new' ? null : editing} onSaved={() => { setEditing(null); load() }} onCancel={() => setEditing(null)} />
        : <div className="toolbar"><button className="btn" onClick={() => setEditing('new')} disabled={!data.vaultConfigured}>+ Nouvel identifiant</button></div>}
      <DataTable rows={data.items} columns={[
        { h: 'Identifiant', v: c => <b>{c.name}</b> },
        { h: 'Type', v: c => <>{CREDENTIAL_TYPES[c.credentialType]?.label ?? c.credentialType}{c.credentialType === 'SnmpV3' && <div className="muted small">{c.authProtocol} · {c.privProtocol === 'None' ? 'sans chiffrement' : c.privProtocol}</div>}</> },
        { h: 'Compte', v: c => c.username ? `${c.domain ? c.domain + '\\' : ''}${c.username}` : null },
        { h: 'Secret', className: 'small', v: c => c.hasSecret ? <>Enregistré, chiffré{c.secretChangedAt && <div className="muted">changé le {dateFr(c.secretChangedAt)}</div>}</> : 'Absent' },
        { h: 'Utilisé par', v: c => c.usedBy ? `${c.usedBy} tâche(s)` : null },
        { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: c => <>
          <button className="btn ghost small" onClick={() => setEditing(c)}>Modifier ou remplacer le secret</button>
          <button className="btn ghost small danger" onClick={() => remove(c)} disabled={c.usedBy > 0}
            title={c.usedBy > 0 ? 'Utilisé par des tâches de scan' : undefined}>Supprimer</button></> },
      ]} empty="Aucun identifiant. Un scan SNMP exige une communauté v2c ou un utilisateur v3 ; un scan de l’annuaire peut utiliser un compte de domaine dédié." />
    </>
  )
}

/** Fins de support (CFG-47) : produits et date de fin de support, rapprochés du système des CI. */
function EndOfLife({ canEdit }) {
  const [rules, setRules] = useState(null)
  const [f, setF] = useState({ product: '', endOfSupport: '', notes: '' })
  const [error, setError] = useState('')
  const load = () => api.discovery.endOfLife.list().then(setRules).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const add = () => api.discovery.endOfLife.create({ ...f, endOfSupport: f.endOfSupport || null })
    .then(() => { setF({ product: '', endOfSupport: '', notes: '' }); setError(''); load() }).catch(e => setError(e.message))
  const remove = r => confirmAction({ title: `Retirer la fin de support de « ${r.product} » ?`, confirmLabel: 'Retirer' })
    .then(ok => ok && api.discovery.endOfLife.remove(r.id).then(load).catch(e => setError(e.message)))
  const today = todayIso()   // ORG-12 : le jour de l'organisation
  return (
    <>
      <p className="muted small tab-intro">
        Un CI dont le système, le constructeur ou le modèle contient le produit est en fin de support à cette date ; il apparaît
        dans l’inventaire et le tableau de bord (obsolescence, NIS 2). Nommer le produit comme il figure dans le système des CI.
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      {canEdit && (
        <div className="toolbar">
          <input className="eol-product" placeholder="Produit, ex. Windows Server 2012" value={f.product}
            onChange={e => setF({ ...f, product: e.target.value })} aria-label="Produit" />
          <input type="date" className="eol-date" value={f.endOfSupport} onChange={e => setF({ ...f, endOfSupport: e.target.value })} aria-label="Fin de support" />
          <input className="eol-note" placeholder="Note (facultatif)" value={f.notes} onChange={e => setF({ ...f, notes: e.target.value })} aria-label="Note" />
          <button className="btn" onClick={add} disabled={!f.product.trim() || !f.endOfSupport}>Ajouter</button>
        </div>
      )}
      <DataTable compact rows={rules ?? []} empty={rules ? 'Aucune fin de support enregistrée.' : undefined} columns={[
        { h: 'Produit', v: r => <b>{r.product}</b> },
        { h: 'Fin de support', v: r => <>{calendarFr(r.endOfSupport)} {r.endOfSupport.slice(0, 10) < today && <span className="badge t-bad">Dépassée</span>}</> },
        { h: 'Note', className: 'small', cell: 'wide', v: r => r.notes },
        canEdit && { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: r => <button className="btn ghost small danger" onClick={() => remove(r)}>Retirer</button> },
      ]} />
    </>
  )
}

/**
 * Clés d'hôte SSH (CFG-53) : retenues au premier contact. Une clé changée bloque l'inventaire de
 * l'hôte (usurpation possible) jusqu'à ce que l'Admin, après vérification, l'accepte.
 */
function SshHostKeys({ isAdmin }) {
  const [keys, setKeys] = useState(null)
  const [error, setError] = useState('')
  const load = () => api.discovery.sshHostKeys.list().then(setKeys).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const accept = k => confirmAction(k.protocol === 'tls'
    ? { title: `Accepter le nouveau certificat de ${k.host} ?`, body: 'Vérifiez d’abord son empreinte SHA-256 sur l’hyperviseur.', confirmLabel: 'Accepter' }
    : { title: `Accepter la nouvelle clé de ${k.host} ?`, body: 'Vérifiez d’abord son empreinte sur le serveur (ssh-keygen -lf).', confirmLabel: 'Accepter' })
    .then(ok => ok && api.discovery.sshHostKeys.accept(k.id).then(load).catch(e => setError(e.message)))
  const forget = k => confirmAction({ title: `Oublier ${k.host} ?`, body: 'Sa prochaine clé sera retenue sans contrôle.', confirmLabel: 'Oublier', danger: true })
    .then(ok => ok && api.discovery.sshHostKeys.forget(k.id).then(load).catch(e => setError(e.message)))
  return (
    <>
      <p className="muted small tab-intro">
        La clé de chaque serveur SSH, et le certificat d’un hyperviseur que l’autorité de certification ne garantit pas (autosigné), sont
        retenus au premier contact. S’ils changent (réinstallation, ou serveur usurpé), l’identifiant n’est pas envoyé et l’hôte n’est
        plus inventorié tant que l’Admin n’a pas accepté la nouvelle clé.
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      <DataTable compact rows={keys ?? []} empty={keys ? 'Aucune clé ni aucun certificat retenu.' : undefined} columns={[
        { h: 'Hôte', v: k => <><b>{k.host}</b>{k.port !== 22 && <span className="muted">:{k.port}</span>}</> },
        { h: 'Type', className: 'small', v: k => k.protocol === 'tls' ? 'Certificat TLS' : 'Clé SSH' },
        { h: 'Clé retenue', className: 'small', cell: 'wide', v: k => <code>{k.algorithm} SHA256:{k.fingerprint}</code> },
        { h: 'État', cell: 'status', v: k => k.changed
          ? <><span className="badge t-bad">{k.protocol === 'tls' ? 'Certificat changé' : 'Clé changée'}</span><div className="small"><code>{k.pendingAlgorithm} SHA256:{k.pendingFingerprint}</code></div></>
          : <span className="badge t-done">De confiance</span> },
        { h: 'Vue le', className: 'small', v: k => dateTimeFr(k.changed ? k.pendingSeenAt : k.lastSeenAt) },
        isAdmin && { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: k => <>
          {k.changed && <button className="btn small" onClick={() => accept(k)}>{k.protocol === 'tls' ? 'Accepter le nouveau certificat' : 'Accepter la nouvelle clé'}</button>}
          <button className="btn ghost small" onClick={() => forget(k)}>Oublier</button></> },
      ]} />
    </>
  )
}

const VALIDITY = [1, 7, 30, 90]
// CFG-59 : l'API accorde 500 identités au plus par envoi ; au-delà, l'accord groupé envoie par lots.
const APPROVAL_BATCH = 500
const shortName = host => host.split('.')[0].toLowerCase()

/**
 * Accord groupé : identités en attente qui s'accordent ensemble, et celles qui partagent leur nom court
 * dans un même périmètre — accordées ensemble, seule la dernière enrôlée resterait active (chacune
 * remplace l'agent en place sous ce nom) : elles s'accordent une à une.
 */
function groupApproval(pending) {
  const count = new Map()
  const key = a => `${a.perimeterId}|${shortName(a.hostname)}`
  pending.forEach(a => count.set(key(a), (count.get(key(a)) ?? 0) + 1))
  return { together: pending.filter(a => count.get(key(a)) === 1), oneByOne: pending.filter(a => count.get(key(a)) > 1) }
}

/**
 * Agents d'inventaire (CFG-58 à CFG-62, ADR-0026) : jetons d'enrôlement, affichés une seule fois ;
 * agents des périmètres gérés, avec leur actif du sas et leur motif de relance ; accord, un à un ou
 * groupé, des identités en attente (CFG-59 : nom déjà connu du périmètre) ; fréquence d'envoi de chaque
 * périmètre. L'agent joint Tafarina depuis le réseau de l'organisation.
 */
function Agents() {
  const fid = useId()
  const perimeters = usePerimeters().filter(p => ['Admin', 'Manager'].includes(p.role))
  const [data, setData] = useState(null)
  const [tokens, setTokens] = useState(null)
  const [error, setError] = useState('')
  const [form, setForm] = useState({ name: '', validityDays: 7, maxUses: 100 })
  const [perimeterId, setPerimeterId] = useState(null)
  const [secret, setSecret] = useState(null)
  const load = () => Promise.all([api.discovery.agents.list(), api.discovery.agents.tokens()])
    .then(([d, t]) => { setData(d); setTokens(t) }).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const run = p => { setError(''); return p.then(load).catch(e => setError(e.message)) }
  const create = () => run(api.discovery.agents.createToken({ ...form, perimeterId: perimeterId ?? perimeters[0]?.id })
    .then(r => { setSecret(r.token); setForm(f => ({ ...f, name: '' })) }))
  const revokeToken = t => confirmAction({ title: `Révoquer le jeton « ${t.name} » ?`, body: 'Plus aucun poste ne pourra s’enrôler avec ; les agents déjà enrôlés continuent.', confirmLabel: 'Révoquer', danger: true })
    .then(ok => ok && run(api.discovery.agents.revokeToken(t.id)))
  const revoke = a => confirmAction({ title: `Révoquer l’agent de ${a.hostname} ?`, body: 'Son prochain rapport sera refusé ; son actif reste au sas. Le poste devra être réenrôlé.', confirmLabel: 'Révoquer', danger: true })
    .then(ok => ok && run(api.discovery.agents.revoke(a.id)))
  // CFG-59 : l'accord remplace l'agent en place sous ce nom ; il se confirme, comme le refus.
  const approve = list => confirmAction({
    title: list.length > 1 ? `Accorder les ${list.length} agents en attente ?` : `Accorder l’agent de ${list[0].hostname} ?`,
    body: 'Ce nom est déjà connu du périmètre : accordée, l’identité remplace l’agent en place sous ce nom, révoqué, et ses rapports tiennent à jour l’actif et le CI. N’accordez qu’un poste que vous avez installé.',
    confirmLabel: 'Accorder' }).then(ok => ok && run((async () => {
      const ids = list.map(a => a.id)
      for (let i = 0; i < ids.length; i += APPROVAL_BATCH) await api.discovery.agents.approve(ids.slice(i, i + APPROVAL_BATCH))
    })()))
  const refuse = a => confirmAction({ title: `Refuser l’agent de ${a.hostname} ?`, body: 'Son identité est révoquée ; l’agent en place sous ce nom continue.', confirmLabel: 'Refuser', danger: true })
    .then(ok => ok && run(api.discovery.agents.revoke(a.id)))
  const saveInterval = (p, hours) => run(api.discovery.agents.setInterval(p.id, Number(hours)))
  if (!data || !tokens) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const many = data.perimeters.length > 1
  const { together, oneByOne } = groupApproval(data.agents.filter(a => a.pendingSince && !a.revokedAt))
  return (
    <>
      <p className="muted small tab-intro">
        Pour les postes que la découverte n’interroge pas (pare-feu entrant, ni compte WinRM ni compte SSH) : l’agent, installé en service sur le
        poste, envoie son inventaire au sas de staging. Il joint Tafarina depuis le réseau de l’organisation, sur site ou par son VPN ; rien
        n’est exposé sur Internet. Il s’enrôle une fois avec un jeton du périmètre, puis rapporte avec sa propre identité.
      </p>
      {error && <Notice tone="error">{error}</Notice>}

      <h3 className="agents-heading first">Jetons d’enrôlement</h3>
      <div className="setup-form">
        <div className="field"><label htmlFor={fid + '-n'}>Nom du jeton</label>
          <input id={fid + '-n'} value={form.name} maxLength={100} placeholder="Ex. : postes du siège" onChange={e => setForm({ ...form, name: e.target.value })} /></div>
        <div className="field"><label htmlFor={fid + '-v'}>Validité</label>
          <select id={fid + '-v'} value={form.validityDays} onChange={e => setForm({ ...form, validityDays: Number(e.target.value) })}>
            {VALIDITY.map(d => <option key={d} value={d}>{d} jour{d > 1 ? 's' : ''}</option>)}</select></div>
        <div className="field"><label htmlFor={fid + '-u'}>Enrôlements permis</label>
          <input id={fid + '-u'} type="number" min={1} max={10000} value={form.maxUses} onChange={e => setForm({ ...form, maxUses: Number(e.target.value) })} /></div>
        <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />
        <button className="btn" onClick={create} disabled={!form.name.trim() || (perimeters.length > 1 && !perimeterId)}>Créer un jeton</button>
      </div>
      {secret && <div className="notice warn agent-secret" role="alert">
        <b>Copiez ce jeton maintenant : il ne sera plus affiché.</b> Il sert à l’installation de l’agent, puis s’efface du poste.<br />
        <code data-testid="agent-token">{secret}</code> <CopyButton text={secret} label="Copier le jeton" />{' '}
        <button className="btn ghost small" onClick={() => setSecret(null)}>J’ai copié le jeton</button>
      </div>}
      <DataTable compact wrap="table-wrap agent-tokens" rows={tokens} empty="Aucun jeton." columns={[
        { h: 'Jeton', v: t => <><b>{t.name}</b><div className="small muted">{t.createdBy}</div></> },
        many && { h: 'Périmètre', className: 'small', v: t => perimeterName(perimeters, t.perimeterId) },
        { h: 'Expire le', className: 'small', v: t => dateTimeFr(t.expiresAt) },
        { h: 'Enrôlements', className: 'small', v: t => `${t.uses} / ${t.maxUses}` },
        { h: 'État', cell: 'status', v: t => <span className={'badge ' + (t.state === 'Actif' ? 't-done' : 't-closed')}>{t.state}</span> },
        { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: t => t.state !== 'Révoqué' && <button className="btn ghost small" onClick={() => revokeToken(t)}>Révoquer</button> },
      ]} />

      <h3 className="agents-heading">Agents</h3>
      {together.length > 1 && <p className="small">{together.length} agents attendent un accord.{' '}
        <button className="btn ghost small" onClick={() => approve(together)}>Accorder les {together.length} agents en attente</button></p>}
      {oneByOne.length > 0 && <p className="small" role="note">
        {oneByOne.length} identités en attente partagent un même nom dans leur périmètre ({[...new Set(oneByOne.map(a => a.hostname))].join(', ')}) :
        elles ne font pas partie de l’accord groupé et s’accordent une à une, chaque accord remplaçant l’agent en place sous ce nom.</p>}
      <DataTable compact rows={data.agents} empty="Aucun agent enrôlé." columns={[
        { h: 'Poste', v: a => <><b>{a.hostname}</b><div className="small muted">{a.operatingSystem}</div></> },
        many && { h: 'Périmètre', className: 'small', v: a => perimeterName(perimeters, a.perimeterId) },
        { h: 'Version', className: 'small', v: a => a.agentVersion },
        { h: 'Dernier rapport', className: 'small', v: a => a.lastReportAt ? dateTimeFr(a.lastReportAt) : <span className="muted">aucun</span> },
        { h: 'Actif du sas', className: 'small', v: a => a.asset && <><Link to={`/configuration/staging/${a.asset.id}`}>{a.asset.hostname ?? a.asset.ipAddress}</Link>
          <div className="muted">{a.asset.status}</div></> },
        { h: 'Suivi', cell: 'status', v: a => <>{a.revokedAt ? <span className="badge t-closed">Révoqué</span>
          : a.pendingSince ? <span className="badge t-wait" title={`Depuis le ${dateTimeFr(a.pendingSince)}`}>En attente d’accord</span>
          : a.followUp ? <span className="badge t-wait" title={a.followUp}>À suivre</span> : <span className="badge t-done">Actif</span>}
          {!a.revokedAt && a.followUp && <div className="small">{a.followUp}</div>}
          <AgentHistory agent={a} /></> },
        { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: a => a.revokedAt ? null : a.pendingSince
          ? <><button className="btn ghost small" onClick={() => approve([a])}>Accorder</button>{' '}
            <button className="btn ghost small" onClick={() => refuse(a)}>Refuser</button></>
          : <button className="btn ghost small" onClick={() => revoke(a)}>Révoquer</button> },
      ]} />

      <h3 className="agents-heading">Fréquence d’envoi</h3>
      <p className="muted small">L’agent envoie au démarrage du poste, puis à cet intervalle (1 à 168 heures) ; Tafarina {data.apiVersion && `${data.apiVersion} `}signale
        les agents d’une version antérieure.</p>
      {data.perimeters.map(p => (
        <div key={p.id} className="field agent-interval">
          <label htmlFor={`${fid}-i${p.id}`}>{many ? p.name : 'Intervalle'} (heures)</label>
          <input id={`${fid}-i${p.id}`} type="number" min={1} max={168} defaultValue={p.intervalHours}
            onBlur={e => Number(e.target.value) !== p.intervalHours && saveInterval(p, e.target.value)} />
        </div>))}
    </>
  )
}

const IEEE_OUI_URL = 'https://standards-oui.ieee.org/oui/oui.csv'

/**
 * Constructeurs par préfixe MAC (CFG-50) : la base n'est pas fournie avec Tafarina ; l'Admin
 * importe le registre public de l'IEEE, et l'importe de nouveau pour la tenir à jour.
 */
function MacVendors({ isAdmin }) {
  const [status, setStatus] = useState(null)
  const [report, setReport] = useState(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState('')
  const file = useRef(null)
  const load = () => api.discovery.macVendors.get().then(setStatus).catch(e => setError(e.message))
  useEffect(() => { load() }, [])
  const importFile = async file => {
    if (!file) return
    setBusy(true); setReport(null); setError('')
    try {
      setReport(await api.discovery.macVendors.import(await file.text()))
      await load()
    } catch (e) { setError(e.message) } finally { setBusy(false) }
  }
  return (
    <>
      <p className="muted small tab-intro">
        Le constructeur d’un équipement découvert sans SNMP se déduit du préfixe de son adresse MAC (OUI). Les adresses
        aléatoires (téléphones, machines virtuelles) n’en ont pas. La base vient du registre public de
        l’<a href={IEEE_OUI_URL} target="_blank" rel="noreferrer">IEEE</a> (fichier <code>oui.csv</code>) ; un nouvel import la remplace.
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      {status && (
        <p className="oui-status">
          {status.count === 0
            ? 'Aucun préfixe importé : le constructeur ne vient que de SNMP et des bannières.'
            : <><b>{status.count.toLocaleString('fr-FR')}</b> préfixe(s) · dernier import le {dateTimeFr(status.lastImport)}</>}
        </p>
      )}
      {isAdmin
        // Constat 44 : un bouton, atteignable au clavier, ouvre le sélecteur ; le champ fichier reste caché.
        ? <>
            <button type="button" className="btn ghost" onClick={() => file.current?.click()} disabled={busy} aria-busy={busy || undefined}>
              {busy ? 'Import en cours…' : 'Importer oui.csv'}
            </button>
            <input ref={file} type="file" accept=".csv,text/csv" hidden tabIndex={-1} disabled={busy} aria-label="Fichier oui.csv"
              onChange={e => { importFile(e.target.files[0]); e.target.value = '' }} />
          </>
        : <p className="muted small">L’import est réservé aux administrateurs.</p>}
      {report && (
        <div className="notice ok oui-report" role="status">
          Import terminé : {report.imported.toLocaleString('fr-FR')} préfixe(s), {report.skipped} ligne(s) écartée(s) (autre registre ou mal formée).
        </div>
      )}
    </>
  )
}

/**
 * Paramétrage → Découverte du réseau (Manager, Admin) : tâches de scan, coffre
 * d'identifiants (Admin) et référentiel des fins de support.
 */
export default function DiscoverySettings() {
  const [params, setParams] = useSearchParams()
  const tabIds = useTabs()
  const role = getUser()?.role
  const isAdmin = role === 'Admin'
  const canEditEol = useManagesPerimeter()
  const tabs = [
    { id: 'jobs', label: 'Tâches de scan' },
    isAdmin && { id: 'credentials', label: 'Identifiants (coffre)' },
    { id: 'eol', label: 'Fins de support' },
    { id: 'ssh', label: 'Clés et certificats' },
    (isAdmin || canEditEol) && { id: 'agents', label: 'Agents d’inventaire' },
    { id: 'oui', label: 'Constructeurs (OUI)' },
  ].filter(Boolean)
  const tab = tabs.find(t => t.id === params.get('tab')) ?? tabs[0]
  return (
    <>
      <h1 className="page-title">Découverte du réseau</h1>
      <p className="page-sub">
        Ce que la découverte parcourt ({Object.values(SOURCE_LABELS).join(', ')}), avec quels identifiants et à quelle heure ;
        les équipements trouvés attendent dans le sas de staging.
      </p>
      <Tabs ids={tabIds} tabs={tabs} current={tab.id} label="Découverte du réseau"
        onSelect={id => setParams(id === 'jobs' ? {} : { tab: id }, { replace: true })} />
      <div {...tabIds.panel(tab.id)}>
        {tab.id === 'jobs' && <Jobs isAdmin={isAdmin} />}
        {tab.id === 'credentials' && <Credentials />}
        {tab.id === 'eol' && <EndOfLife canEdit={canEditEol} />}
        {tab.id === 'ssh' && <SshHostKeys isAdmin={isAdmin} />}
        {tab.id === 'agents' && <Agents />}
        {tab.id === 'oui' && <MacVendors isAdmin={isAdmin} />}
      </div>
    </>
  )
}
