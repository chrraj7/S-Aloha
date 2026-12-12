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

const SSH_HELP = 'Read-only inventory, without sudo: operating system, vendor, installed software, active services, listening ports, established connections (proposed flows). '
  + 'The host key is kept at the first contact; if it changes, the host is refused until the Admin accepts it.'
/** Types de scan : cible attendue et types d'identifiant du coffre utilisables. */
const SCAN_TYPES = {
  IpSweep: { label: 'IP sweep', target: 'CIDR network (/24 at most) or address, e.g. 10.0.1.0/24', credentials: [],
    help: 'Ping and TCP probe of witness ports, name by reverse DNS, SSH and HTTP banners of open ports. No credential.' },
  Snmp: { label: 'SNMP v2c or v3', target: 'CIDR network (/24 at most) or address', credentials: ['SnmpV3', 'SnmpV2c'],
    help: 'Read-only (sysDescr, sysName, sysLocation, serial no., interfaces) with a v2c community or a v3 user from the vault.' },
  ActiveDirectory: { label: 'Active Directory', target: 'Optional BaseDN (otherwise that of the configured directory)', credentials: ['WindowsDomain'],
    help: 'Active computer accounts. Domain account from the vault optional (otherwise the API service account).' },
  Ssh: { label: 'SSH inventory (Linux, Unix)', target: 'CIDR network (/24 at most) or address', credentials: ['Ssh'], help: SSH_HELP },
  Proxmox: { label: 'Proxmox VE', target: 'API address, e.g. https://pve.corp.local:8006', credentials: ['ProxmoxToken'],
    help: 'Nodes, virtual machines and containers, with a read-only API token (PVEAuditor role). “Hosts” relationship proposed.' },
  WinRm: { label: 'WinRM inventory (Windows)', target: 'CIDR network (/24 at most) or address', credentials: ['WindowsDomain'],
    help: 'WS-Management over HTTPS (5986), domain or local account member of “Remote Management Users” (NTLM): operating system, '
      + 'vendor, software, active services, listening ports, connections (proposed flows). To be validated on a real Windows.' },
  VCenter: { label: 'VMware vCenter', target: 'vCenter address, e.g. https://vcenter.corp.local', credentials: ['VCenter'],
    help: 'ESXi hosts and virtual machines (vCenter 7 and later), with a read-only account. “Hosts” relationship proposed.' },
}
const CREDENTIAL_TYPES = {
  SnmpV3: { label: 'SNMP v3 user', secret: 'Authentication passphrase' },
  SnmpV2c: { label: 'SNMP v2c community', secret: 'Community' },
  WindowsDomain: { label: 'Windows domain account', secret: 'Password' },
  Ssh: { label: 'SSH account', secret: 'Password' },
  ProxmoxToken: { label: 'Proxmox VE API token', secret: 'Token secret' },
  VCenter: { label: 'vCenter account', secret: 'Password' },
}
// SNMP v3 (CFG-51) : MD5 et DES, cassés, ne sont pas proposés.
const V3_AUTH = [{ value: 'SHA256', label: 'SHA-256 (recommended)' }, { value: 'SHA384', label: 'SHA-384' },
  { value: 'SHA512', label: 'SHA-512' }, { value: 'SHA1', label: 'SHA-1 (older devices)' }]
const V3_PRIV = [{ value: 'AES', label: 'AES-128 (recommended)' }, { value: 'AES192', label: 'AES-192' },
  { value: 'AES256', label: 'AES-256' }, { value: 'None', label: 'None (authentication only)' }]
const BUSY = ['Queued', 'In progress']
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
      <h3 className="card-title">{job ? `Edit “${job.name}”` : 'New scan job'}</h3>
      {error && <div className="error" role="alert">{error}</div>}
      {!job && <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />}
      <div className="form-grid">
        <div className="field"><label htmlFor={fid + '-1'}>Name *</label>
          <input id={fid + '-1'} value={f.name} onChange={e => set({ name: e.target.value })} placeholder="E.g.: Head office network" /></div>
        <div className="field"><label htmlFor={fid + '-2'}>Scan type *</label>
          <select id={fid + '-2'} value={f.scanType} onChange={e => set({ scanType: e.target.value, credentialId: '' })} disabled={locked}>
            {scanTypes.map(([k, t]) => <option key={k} value={k}>{t.label}</option>)}
          </select>
          <small className="field-hint">{type.help}</small></div>
        {locked && <p className="field full field-hint" id={fid + '-fixe'}>This scan uses a credential from the vault: its type, target, port and credential are set by the Admin. You rename it, schedule it, switch it on or start it.</p>}
        {!isAdmin && !locked && <p className="field full field-hint">Scans that use a credential from the vault (SNMP, SSH, WinRM, Proxmox VE, vCenter) are created by the Admin; you then start and schedule them.</p>}
        <div className="field full"><label htmlFor={fid + '-3'}>Target{f.scanType !== 'ActiveDirectory' && ' *'}</label>
          <input id={fid + '-3'} value={f.targetRange} onChange={e => set({ targetRange: e.target.value })} placeholder={type.target}
            disabled={locked} aria-describedby={locked ? fid + '-fixe' : undefined} /></div>
        {f.scanType === 'IpSweep' && <div className="field full"><label htmlFor={fid + '-4'}>TCP ports probed</label>
          <input id={fid + '-4'} value={f.portList} onChange={e => set({ portList: e.target.value })} placeholder="Default: 22,80,443,135,445,3389,5985,9100" />
          <small className="field-hint">Separated by commas, 50 at most.</small></div>}
        {['Ssh', 'WinRm'].includes(f.scanType) && <div className="field"><label htmlFor={fid + '-5'}>{f.scanType === 'Ssh' ? 'Port SSH' : 'Port WinRM (HTTPS)'}</label>
          <input id={fid + '-5'} value={f.portList} onChange={e => set({ portList: e.target.value })} placeholder={f.scanType === 'Ssh' ? '22' : '5986'} inputMode="numeric"
            disabled={locked} aria-describedby={locked ? fid + '-fixe' : undefined} /></div>}
        {type.credentials.length > 0 && (isAdmin || locked) && <div className="field"><label htmlFor={fid + '-6'}>Vault credential{f.scanType !== 'ActiveDirectory' && ' *'}</label>
          <select id={fid + '-6'} value={f.credentialId} onChange={e => set({ credentialId: e.target.value })} disabled={locked}
            aria-describedby={locked ? fid + '-fixe' : undefined}>
            <option value="">{f.scanType === 'ActiveDirectory' ? 'API service account' : '— Choose —'}</option>
            {usable.map(c => <option key={c.id} value={c.id}>{c.name}</option>)}
          </select>
          {usable.length === 0 && <small className="field-hint">No credential “{type.credentials.map(t => CREDENTIAL_TYPES[t].label).join('” or “')}”: the Admin adds it in the Credentials tab.</small>}
        </div>}
        <div className="field"><label htmlFor={fid + '-7'}>Frequency (hours)</label>
          <input id={fid + '-7'} type="number" min="0" value={f.frequencyHours} onChange={e => set({ frequencyHours: e.target.value })} />
          <small className="field-hint">0: manual start only.</small></div>
        <div className="field"><span className="field-label">Scan window</span>
          <span className="time-range">
            <input type="time" value={f.windowStart} onChange={e => set({ windowStart: e.target.value })} aria-label="Start of the window" />
            to <input type="time" value={f.windowEnd} onChange={e => set({ windowEnd: e.target.value })} aria-label="End of the window" />
          </span>
          <small className="field-hint">Local time; preferably outside working hours. Empty: at any time.</small></div>
        <div className="field"><span className="field-label">State</span>
          <label className="check"><input type="checkbox" checked={f.isActive} onChange={e => set({ isActive: e.target.checked })} /> Active (scheduled runs)</label></div>
        {/* CMA-08 : à la fin de la tâche, la Assisted CMDB propose un CI candidat ou un type pour les actifs laissés au sas. */}
        {assisted && <div className="field"><span className="field-label">Assisted CMDB</span>
          <label className="check"><input type="checkbox" checked={!!f.assistedCmdb} onChange={e => set({ assistedCmdb: e.target.checked })} /> Analyse with the Assisted CMDB</label>
          <small className="field-hint">For assets left in the staging area: a candidate CI or a type, to decide on the asset's record.</small></div>}
      </div>
      <div className="actions">
        <button className="btn" onClick={save} disabled={!f.name.trim()}>Save</button>
        <button className="btn ghost" onClick={onCancel}>Cancel</button>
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
  const remove = j => confirmAction({ title: `Delete the job “${j.name}”?`, body: 'Assets already discovered stay in the staging area.', confirmLabel: 'Delete', danger: true })
    .then(ok => ok && api.discovery.jobs.remove(j.id).then(load).catch(e => setError(e.message)))
  const saved = () => { setEditing(null); load() }

  return (
    <>
      {error && <div className="error" role="alert">{error}</div>}
      {editing ? <JobForm job={editing === 'new' ? null : editing} credentials={credentials} isAdmin={isAdmin} onSaved={saved} onCancel={() => setEditing(null)} />
        : <div className="toolbar">
            {/* Liste vide : l'état vide, dessous, porte déjà le bouton de création — un seul bouton plein pour une action. */}
            {jobs?.length !== 0 && <button className="btn" onClick={() => setEditing('new')}>+ New scan job</button>}
            <Link className="btn ghost push-right" to="/configuration/staging">Open the staging area</Link></div>}
      {jobs?.length === 0 && !editing && (
        <EmptyState title="No scan job" action={<button className="btn" onClick={() => setEditing('new')}>Create a first job</button>}>
          Start with an IP sweep of a /24 network: the devices found arrive in the staging area, without changing anything in the CMDB.</EmptyState>
      )}
      {jobs?.length > 0 && (
        <DataTable rows={jobs} columns={[
          { h: 'Task', v: j => <><b>{j.name}</b><div className="muted small">{SCAN_TYPES[j.scanType]?.label ?? j.scanType}
            {j.credential && ` · ${j.credential.name}`}{perimeters.length > 1 && ` · ${perimeterName(perimeters, j.perimeterId)}`}</div></> },
          { h: 'Target', className: 'mono small', v: j => j.targetRange || 'Configured directory' },
          { h: 'Scheduling', className: 'small', v: j => <>{!j.isActive ? 'Switched off' : j.frequencyHours === 0 ? 'Manual' : `Every ${j.frequencyHours} h`}
            {j.isActive && j.frequencyHours > 0 && j.windowStart && <div className="muted">between {j.windowStart} and {j.windowEnd}</div>}</> },
          { h: 'Last run', cell: 'wide', v: j => <><span className={'badge ' + (JOB_TONES[j.lastStatus] ?? 't-closed')}>{j.lastStatus}</span>
            {j.lastRunAt && <div className="muted small">{dateTimeFr(j.lastRunAt)}{j.lastFoundCount != null && ` · ${j.lastFoundCount} device(s)`}</div>}
            {j.lastError && <div className="small text-danger">{j.lastError}</div>}</> },
          { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: j => <>
            <button className="btn small" onClick={() => run(j)} disabled={BUSY.includes(j.lastStatus)}>
              {BUSY.includes(j.lastStatus) ? j.lastStatus + '…' : 'Lancer'}</button>
            <button className="btn ghost small" onClick={() => setEditing(j)}>Edit</button>
            {isAdmin && <button className="btn ghost small" onClick={() => remove(j)} aria-label={`Delete ${j.name}`}>Delete</button>}</> },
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
      <h3 className="card-title">{credential ? `Edit “${credential.name}”` : 'New credential'}</h3>
      {error && <div className="error" role="alert">{error}</div>}
      {!credential && <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />}
      <div className="form-grid">
        <div className="field"><label htmlFor={fid + '-8'}>Name *</label>
          <input id={fid + '-8'} value={f.name} onChange={e => set({ name: e.target.value })} placeholder="E.g.: Head office SNMP community" /></div>
        <div className="field"><label htmlFor={fid + '-9'}>Type *</label>
          <select id={fid + '-9'} value={f.credentialType} onChange={e => set({ credentialType: e.target.value })} disabled={credential?.usedBy > 0}>
            {Object.entries(CREDENTIAL_TYPES).map(([k, t]) => <option key={k} value={k}>{t.label}</option>)}
          </select></div>
        {f.credentialType === 'WindowsDomain' && <>
          <div className="field"><label htmlFor={fid + '-10'}>Account *</label>
            <input id={fid + '-10'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="svc-decouverte" autoComplete="off" /></div>
          <div className="field"><label htmlFor={fid + '-11'}>Domain</label>
            <input id={fid + '-11'} value={f.domain} onChange={e => set({ domain: e.target.value })} placeholder="MONDOMAINE" autoComplete="off" /></div>
        </>}
        {f.credentialType === 'ProxmoxToken' && <div className="field"><label htmlFor={fid + '-12'}>Token identifier *</label>
          <input id={fid + '-12'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="inventory@pve!saloha" autoComplete="off" />
          <small className="field-hint">user@realm!token name; PVEAuditor role is enough.</small></div>}
        {f.credentialType === 'VCenter' && <div className="field"><label htmlFor={fid + '-13'}>Account *</label>
          <input id={fid + '-13'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="inventory@vsphere.local" autoComplete="off" />
          <small className="field-hint">Read-only role is enough.</small></div>}
        {f.credentialType === 'Ssh' && <>
          <div className="field"><label htmlFor={fid + '-14'}>Account *</label>
            <input id={fid + '-14'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="svc-inventory" autoComplete="off" />
            <small className="field-hint">Account without administration rights: the inventory does not use sudo.</small></div>
          <div className="field"><label htmlFor={fid + '-15'}>Authentication</label>
            <select id={fid + '-15'} value={f.sshMethod} onChange={e => set({ sshMethod: e.target.value })} aria-label="SSH authentication">
              <option value="password">Password</option>
              <option value="key">Private key</option>
            </select></div>
        </>}
        {sshKey && <>
          <div className="field full"><label htmlFor={fid + '-16'}>Private key{!credential && ' *'}</label>
            <textarea id={fid + '-16'} rows={5} value={f.privateKey} onChange={e => set({ privateKey: e.target.value })} spellCheck={false}
              placeholder={credential ? 'Leave empty to keep the current key' : '-----BEGIN OPENSSH PRIVATE KEY-----'} aria-label="Private key" />
            <small className="field-hint">OpenSSH or PEM; encrypted as soon as it is saved, never shown again.</small></div>
          <div className="field"><label htmlFor={fid + '-17'}>Key passphrase</label>
            <input id={fid + '-17'} type="password" value={f.keyPassphrase} onChange={e => set({ keyPassphrase: e.target.value })} autoComplete="new-password"
              placeholder="If the key is protected" aria-label="Key passphrase" /></div>
        </>}
        {f.credentialType === 'SnmpV3' && <>
          <div className="field"><label htmlFor={fid + '-18'}>User (securityName) *</label>
            <input id={fid + '-18'} value={f.username} onChange={e => set({ username: e.target.value })} placeholder="svc-snmp" autoComplete="off" /></div>
          <div className="field"><label htmlFor={fid + '-19'}>Authentication</label>
            <select id={fid + '-19'} value={f.authProtocol} onChange={e => set({ authProtocol: e.target.value })}>
              {V3_AUTH.map(p => <option key={p.value} value={p.value}>{p.label}</option>)}
            </select></div>
          <div className="field"><label htmlFor={fid + '-20'}>Privacy</label>
            <select id={fid + '-20'} value={f.privProtocol} onChange={e => set({ privProtocol: e.target.value })}>
              {V3_PRIV.map(p => <option key={p.value} value={p.value}>{p.label}</option>)}
            </select></div>
        </>}
        {!sshKey && <div className="field"><label htmlFor={fid + '-21'}>{kind.secret}{!credential && ' *'}</label>
          <input id={fid + '-21'} type="password" value={f.secret} onChange={e => set({ secret: e.target.value })} autoComplete="new-password"
            placeholder={credential ? 'Leave empty to keep the current one' : ''} />
          <small className="field-hint">Encrypted as soon as it is saved; never shown again.{f.credentialType === 'SnmpV3' && ' 8 characters at least.'}</small></div>}
        {f.credentialType === 'SnmpV3' && f.privProtocol !== 'None' && (
          <div className="field"><label htmlFor={fid + '-22'}>Privacy passphrase{!credential && ' *'}</label>
            <input id={fid + '-22'} type="password" value={f.privacySecret} onChange={e => set({ privacySecret: e.target.value })} autoComplete="new-password"
              placeholder={credential ? 'Leave empty to keep the current one' : ''} />
            <small className="field-hint">8 characters at least.</small></div>
        )}
      </div>
      <div className="actions">
        <button className="btn" onClick={save} disabled={!f.name.trim() || (!credential && !(sshKey ? f.privateKey.trim() : f.secret))}>Save</button>
        <button className="btn ghost" onClick={onCancel}>Cancel</button>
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
  const remove = c => confirmAction({ title: `Delete “${c.name}” from the vault?`, confirmLabel: 'Delete', danger: true })
    .then(ok => ok && api.discovery.credentials.remove(c.id).then(load).catch(e => setError(e.message)))
  if (!data) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  return (
    <>
      {error && <div className="error" role="alert">{error}</div>}
      {!data.vaultConfigured && <div className="notice warn">
        The vault is not configured: set <code>Discovery:VaultKey</code> (32 characters at least) in the API configuration before saving a credential. Do not change it afterwards: secrets already encrypted would become unreadable.
      </div>}
      {editing ? <CredentialForm credential={editing === 'new' ? null : editing} onSaved={() => { setEditing(null); load() }} onCancel={() => setEditing(null)} />
        : <div className="toolbar"><button className="btn" onClick={() => setEditing('new')} disabled={!data.vaultConfigured}>+ New credential</button></div>}
      <DataTable rows={data.items} columns={[
        { h: 'Credential', v: c => <b>{c.name}</b> },
        { h: 'Type', v: c => <>{CREDENTIAL_TYPES[c.credentialType]?.label ?? c.credentialType}{c.credentialType === 'SnmpV3' && <div className="muted small">{c.authProtocol} · {c.privProtocol === 'None' ? 'without encryption' : c.privProtocol}</div>}</> },
        { h: 'Account', v: c => c.username ? `${c.domain ? c.domain + '\\' : ''}${c.username}` : null },
        { h: 'Secret', className: 'small', v: c => c.hasSecret ? <>Saved, encrypted{c.secretChangedAt && <div className="muted">changed on {dateFr(c.secretChangedAt)}</div>}</> : 'Absent' },
        { h: 'Used by', v: c => c.usedBy ? `${c.usedBy} job(s)` : null },
        { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: c => <>
          <button className="btn ghost small" onClick={() => setEditing(c)}>Change or replace the secret</button>
          <button className="btn ghost small" onClick={() => remove(c)} disabled={c.usedBy > 0}
            title={c.usedBy > 0 ? 'Used by scan jobs' : undefined}>Delete</button></> },
      ]} empty="No credential. An SNMP scan requires a v2c community or a v3 user; a directory scan can use a dedicated domain account." />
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
  const remove = r => confirmAction({ title: `Remove the end of support of “${r.product}”?`, confirmLabel: 'Remove' })
    .then(ok => ok && api.discovery.endOfLife.remove(r.id).then(load).catch(e => setError(e.message)))
  const today = todayIso()   // ORG-12 : le jour de l'organisation
  return (
    <>
      <p className="muted small tab-intro">
        A CI whose operating system, vendor or model contains the product is at end of support on this date; it appears in the inventory and the dashboard (obsolescence, NIS 2). Name the product as it appears in the CIs' operating system.
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      {canEdit && (
        <div className="toolbar">
          <input className="eol-product" placeholder="Product, e.g. Windows Server 2012" value={f.product}
            onChange={e => setF({ ...f, product: e.target.value })} aria-label="Product" />
          <input type="date" className="eol-date" value={f.endOfSupport} onChange={e => setF({ ...f, endOfSupport: e.target.value })} aria-label="End of support" />
          <input className="eol-note" placeholder="Note (optional)" value={f.notes} onChange={e => setF({ ...f, notes: e.target.value })} aria-label="Note" />
          <button className="btn" onClick={add} disabled={!f.product.trim() || !f.endOfSupport}>Add</button>
        </div>
      )}
      <DataTable compact rows={rules ?? []} empty={rules ? 'No end of support recorded.' : undefined} columns={[
        { h: 'Product', v: r => <b>{r.product}</b> },
        { h: 'End of support', v: r => <>{calendarFr(r.endOfSupport)} {r.endOfSupport.slice(0, 10) < today && <span className="badge t-bad">Passed</span>}</> },
        { h: 'Note', className: 'small', cell: 'wide', v: r => r.notes },
        canEdit && { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: r => <button className="btn ghost small" onClick={() => remove(r)}>Remove</button> },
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
    ? { title: `Accept the new certificate of ${k.host} ?`, body: 'First check its SHA-256 fingerprint on the hypervisor.', confirmLabel: 'Accept' }
    : { title: `Accept the new key of ${k.host} ?`, body: 'First check its fingerprint on the server (ssh-keygen -lf).', confirmLabel: 'Accept' })
    .then(ok => ok && api.discovery.sshHostKeys.accept(k.id).then(load).catch(e => setError(e.message)))
  const forget = k => confirmAction({ title: `Forget ${k.host} ?`, body: 'Its next key will be kept without checking.', confirmLabel: 'Forget', danger: true })
    .then(ok => ok && api.discovery.sshHostKeys.forget(k.id).then(load).catch(e => setError(e.message)))
  return (
    <>
      <p className="muted small tab-intro">
        The key of each SSH server, and the certificate of a hypervisor that the certification authority does not vouch for (self-signed), are kept at the first contact. If they change (reinstallation, or spoofed server), the credential is not sent and the host is no longer inventoried until the Admin has accepted the new key.
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      <DataTable compact rows={keys ?? []} empty={keys ? 'No key or certificate kept.' : undefined} columns={[
        { h: 'Host', v: k => <><b>{k.host}</b>{k.port !== 22 && <span className="muted">:{k.port}</span>}</> },
        { h: 'Type', className: 'small', v: k => k.protocol === 'tls' ? 'TLS certificate' : 'SSH key' },
        { h: 'Key kept', className: 'small', cell: 'wide', v: k => <code>{k.algorithm} SHA256:{k.fingerprint}</code> },
        { h: 'State', cell: 'status', v: k => k.changed
          ? <><span className="badge t-bad">{k.protocol === 'tls' ? 'Certificate changed' : 'Key changed'}</span><div className="small"><code>{k.pendingAlgorithm} SHA256:{k.pendingFingerprint}</code></div></>
          : <span className="badge t-done">Trusted</span> },
        { h: 'Seen on', className: 'small', v: k => dateTimeFr(k.changed ? k.pendingSeenAt : k.lastSeenAt) },
        isAdmin && { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: k => <>
          {k.changed && <button className="btn small" onClick={() => accept(k)}>{k.protocol === 'tls' ? 'Accept the new certificate' : 'Accept the new key'}</button>}
          <button className="btn ghost small" onClick={() => forget(k)}>Forget</button></> },
      ]} />
    </>
  )
}

const VALIDITY = [1, 7, 30, 90]

/**
 * Agents d'inventaire (CFG-58 à CFG-62, ADR-0026) : jetons d'enrôlement, affichés une seule fois ;
 * agents des périmètres gérés, avec leur actif du sas et leur motif de relance ; fréquence
 * d'envoi de chaque périmètre. L'agent joint S-Aloha depuis le réseau de l'organisation.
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
  const revokeToken = t => confirmAction({ title: `Revoke the token “${t.name}”?`, body: 'No workstation will be able to enrol with it any more; agents already enrolled carry on.', confirmLabel: 'Revoke', danger: true })
    .then(ok => ok && run(api.discovery.agents.revokeToken(t.id)))
  const revoke = a => confirmAction({ title: `Revoke the agent of ${a.hostname} ?`, body: 'Its next report will be refused; its asset stays in the staging area. The workstation will have to be re-enrolled.', confirmLabel: 'Revoke', danger: true })
    .then(ok => ok && run(api.discovery.agents.revoke(a.id)))
  const saveInterval = (p, hours) => run(api.discovery.agents.setInterval(p.id, Number(hours)))
  if (!data || !tokens) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const many = data.perimeters.length > 1
  return (
    <>
      <p className="muted small tab-intro">
        For workstations that discovery does not query (inbound firewall, no WinRM or SSH account): the agent, installed as a service on the workstation, sends its inventory to the staging area. It reaches S-Aloha from the organisation's network, on site or through its VPN; nothing is exposed on the Internet. It enrols once with a perimeter token, then reports with its own identity.
      </p>
      {error && <Notice tone="error">{error}</Notice>}

      <h3 className="agents-heading first">Enrolment tokens</h3>
      <div className="setup-form">
        <div className="field"><label htmlFor={fid + '-n'}>Token name</label>
          <input id={fid + '-n'} value={form.name} maxLength={100} placeholder="E.g.: head office workstations" onChange={e => setForm({ ...form, name: e.target.value })} /></div>
        <div className="field"><label htmlFor={fid + '-v'}>Validity</label>
          <select id={fid + '-v'} value={form.validityDays} onChange={e => setForm({ ...form, validityDays: Number(e.target.value) })}>
            {VALIDITY.map(d => <option key={d} value={d}>{d} day{d > 1 ? 's' : ''}</option>)}</select></div>
        <div className="field"><label htmlFor={fid + '-u'}>Enrolments allowed</label>
          <input id={fid + '-u'} type="number" min={1} max={10000} value={form.maxUses} onChange={e => setForm({ ...form, maxUses: Number(e.target.value) })} /></div>
        <PerimeterSelect perimeters={perimeters} value={perimeterId} onChange={setPerimeterId} required />
        <button className="btn" onClick={create} disabled={!form.name.trim() || (perimeters.length > 1 && !perimeterId)}>Create a token</button>
      </div>
      {secret && <div className="notice warn agent-secret" role="alert">
        <b>Copy this token now: it will not be shown again.</b> It is used to install the agent, then erased from the workstation.<br />
        <code data-testid="agent-token">{secret}</code> <CopyButton text={secret} label="Copy the token" />{' '}
        <button className="btn ghost small" onClick={() => setSecret(null)}>I have copied the token</button>
      </div>}
      <DataTable compact wrap="table-wrap agent-tokens" rows={tokens} empty="No token." columns={[
        { h: 'Token', v: t => <><b>{t.name}</b><div className="small muted">{t.createdBy}</div></> },
        many && { h: 'Perimeter', className: 'small', v: t => perimeterName(perimeters, t.perimeterId) },
        { h: 'Expires on', className: 'small', v: t => dateTimeFr(t.expiresAt) },
        { h: 'Enrolments', className: 'small', v: t => `${t.uses} / ${t.maxUses}` },
        { h: 'State', cell: 'status', v: t => <span className={'badge ' + (t.state === 'Active' ? 't-done' : 't-closed')}>{t.state}</span> },
        { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: t => t.state !== 'Revoked' && <button className="btn ghost small" onClick={() => revokeToken(t)}>Revoke</button> },
      ]} />

      <h3 className="agents-heading">Agents</h3>
      <DataTable compact rows={data.agents} empty="No enrolled agent." columns={[
        { h: 'Workstation', v: a => <><b>{a.hostname}</b><div className="small muted">{a.operatingSystem}</div></> },
        many && { h: 'Perimeter', className: 'small', v: a => perimeterName(perimeters, a.perimeterId) },
        { h: 'Version', className: 'small', v: a => a.agentVersion },
        { h: 'Last report', className: 'small', v: a => a.lastReportAt ? dateTimeFr(a.lastReportAt) : <span className="muted">none</span> },
        { h: 'Staging area asset', className: 'small', v: a => a.asset && <><Link to={`/configuration/staging/${a.asset.id}`}>{a.asset.hostname ?? a.asset.ipAddress}</Link>
          <div className="muted">{a.asset.status}</div></> },
        { h: 'Follow-up', cell: 'status', v: a => <>{a.revokedAt ? <span className="badge t-closed">Revoked</span>
          : a.followUp ? <span className="badge t-wait" title={a.followUp}>To follow up</span> : <span className="badge t-done">Active</span>}
          {!a.revokedAt && a.followUp && <div className="small">{a.followUp}</div>}</> },
        { h: 'Actions', hidden: true, cell: 'actions', className: 'row-actions', v: a => !a.revokedAt && <button className="btn ghost small" onClick={() => revoke(a)}>Revoke</button> },
      ]} />

      <h3 className="agents-heading">Reporting frequency</h3>
      <p className="muted small">The agent reports when the workstation starts, then at this interval (1 to 168 hours); S-Aloha {data.apiVersion && `${data.apiVersion} `}flags agents of an older version.</p>
      {data.perimeters.map(p => (
        <div key={p.id} className="field agent-interval">
          <label htmlFor={`${fid}-i${p.id}`}>{many ? p.name : 'Interval'} (hours)</label>
          <input id={`${fid}-i${p.id}`} type="number" min={1} max={168} defaultValue={p.intervalHours}
            onBlur={e => Number(e.target.value) !== p.intervalHours && saveInterval(p, e.target.value)} />
        </div>))}
    </>
  )
}

const IEEE_OUI_URL = 'https://standards-oui.ieee.org/oui/oui.csv'

/**
 * Constructeurs par préfixe MAC (CFG-50) : la base n'est pas fournie avec S-Aloha ; l'Admin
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
        The vendor of a device discovered without SNMP is derived from the prefix of its MAC address (OUI). Random addresses (phones, virtual machines) have none. The database comes from the public registry of the<a href={IEEE_OUI_URL} target="_blank" rel="noreferrer">IEEE</a> (file <code>oui.csv</code>); a new import replaces it.
      </p>
      {error && <div className="error" role="alert">{error}</div>}
      {status && (
        <p className="oui-status">
          {status.count === 0
            ? 'No prefix imported: the vendor only comes from SNMP and banners.'
            : <><b>{status.count.toLocaleString('en-GB')}</b> prefix(es) · last import on {dateTimeFr(status.lastImport)}</>}
        </p>
      )}
      {isAdmin
        // Constat 44 : un bouton, atteignable au clavier, ouvre le sélecteur ; le champ fichier reste caché.
        ? <>
            <button type="button" className="btn ghost" onClick={() => file.current?.click()} disabled={busy} aria-busy={busy || undefined}>
              {busy ? 'Import in progress…' : 'Importer oui.csv'}
            </button>
            <input ref={file} type="file" accept=".csv,text/csv" hidden tabIndex={-1} disabled={busy} aria-label="oui.csv file"
              onChange={e => { importFile(e.target.files[0]); e.target.value = '' }} />
          </>
        : <p className="muted small">Import is reserved for administrators.</p>}
      {report && (
        <div className="notice ok oui-report" role="status">
          Import completed: {report.imported.toLocaleString('en-GB')} prefix(es), {report.skipped} line(s) discarded (another registry or malformed).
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
    { id: 'jobs', label: 'Scan jobs' },
    isAdmin && { id: 'credentials', label: 'Credentials (vault)' },
    { id: 'eol', label: 'Ends of support' },
    { id: 'ssh', label: 'Keys and certificates' },
    (isAdmin || canEditEol) && { id: 'agents', label: 'Inventory agents' },
    { id: 'oui', label: 'Vendors (OUI)' },
  ].filter(Boolean)
  const tab = tabs.find(t => t.id === params.get('tab')) ?? tabs[0]
  return (
    <>
      <h1 className="page-title">Network discovery</h1>
      <p className="page-sub">
        What discovery scans ({Object.values(SOURCE_LABELS).join(', ')}), with which credentials and at what time; the devices found wait in the staging area.
      </p>
      <Tabs ids={tabIds} tabs={tabs} current={tab.id} label="Network discovery"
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
