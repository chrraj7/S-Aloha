import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import { dateTimeFr } from '../../fields'
import Notice from '../../components/Notice'
import Loading from '../../components/Loading'

/** Secret saisi : absent (inchangé), vide (effacé) ou nouvelle valeur. */
export function SecretField({ id, label, stored, value, onChange }) {
  return (
    <div className="field"><label htmlFor={id}>{label}</label>
      <input id={id} type="password" autoComplete="new-password" value={value ?? ''} onChange={e => onChange(e.target.value)}
        placeholder={stored ? 'Saved: leave empty to keep it' : 'Not saved'} />
      {stored && value == null && <button type="button" className="btn ghost small" onClick={() => onChange('')}>Erase</button>}
      {stored && value === '' && <small className="field-hint">Will be erased on save.</small>}
    </div>
  )
}

export const Result = ({ r }) => <Notice msg={r && { ok: r.ok, text: r.message }} />

const Updated = ({ s }) => s.updatedAt ? <p className="muted small updated-note">Changed on {dateTimeFr(s.updatedAt)} by {s.updatedBy}.</p> : null

/** ADM-60, ADM-62 : serveur SMTP des courriels. */
function MailCard() {
  const [f, setF] = useState(null)
  const [password, setPassword] = useState(null)
  const [to, setTo] = useState('')
  const [result, setResult] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.admin.mail().then(setF).catch(e => setError(e.message)) }, [])
  if (!f) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const set = k => e => setF({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value })
  const save = () => api.admin.saveMail({ ...f, port: Number(f.port), password: password === null ? undefined : password })
    .then(s => { setF(s); setPassword(null); setError(''); setResult({ ok: true, message: 'Settings saved.' }) })
    .catch(e => setError(e.message))
  const test = () => { setResult(null); api.admin.testMail(to).then(setResult).catch(e => setError(e.message)) }
  return (
    <div className="card gap-below">
      <h2 className="card-title">Emails (SMTP)</h2>
      <p className="muted small">The platform's email server: email notifications.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <label className="inline-check">
        <input type="checkbox" checked={f.enabled} onChange={set('enabled')} /> Sending switched on</label>
      <div className="row3">
        <div className="field"><label htmlFor="smtp-host">Server</label><input id="smtp-host" value={f.host} onChange={set('host')} placeholder="smtp.example.org" /></div>
        <div className="field"><label htmlFor="smtp-port">Port</label><input id="smtp-port" type="number" min="1" max="65535" value={f.port} onChange={set('port')} /></div>
        <div className="field"><label htmlFor="smtp-security">Encryption</label>
          <select id="smtp-security" value={f.security} onChange={set('security')}>
            <option value="STARTTLS">STARTTLS (port 587)</option><option value="TLS">Implicit TLS (port 465)</option><option value="None">None (internal relay)</option>
          </select></div>
      </div>
      <div className="row2">
        <div className="field"><label htmlFor="smtp-user">Account (optional)</label><input id="smtp-user" value={f.username ?? ''} onChange={set('username')} autoComplete="off" /></div>
        <SecretField id="smtp-password" label="Password" stored={f.hasPassword} value={password} onChange={setPassword} />
      </div>
      <div className="row2">
        <div className="field"><label htmlFor="smtp-from">Sender address</label><input id="smtp-from" value={f.fromAddress} onChange={set('fromAddress')} placeholder="itsm@example.org" /></div>
        <div className="field"><label htmlFor="smtp-name">Sender name</label><input id="smtp-name" value={f.fromName} onChange={set('fromName')} /></div>
      </div>
      <div className="field"><label htmlFor="smtp-url">Interface address (links in emails)</label>
        <input id="smtp-url" value={f.publicUrl ?? ''} onChange={set('publicUrl')} placeholder="https://itsm.example.org" /></div>
      <button className="btn" onClick={save}>Save</button>
      <Updated s={f} />
      <label htmlFor="smtp-test-to" className="updated-note">Recipient of the test email</label>
      <div className="toolbar">
        <input id="smtp-test-to" value={to} onChange={e => setTo(e.target.value)} placeholder="name@example.org" />
        <button className="btn ghost" onClick={test} disabled={!to.trim()}>Send a test email</button>
      </div>
      <Result r={result} />
    </div>
  )
}

/** ADM-61, ADM-63 : stockage objet compatible S3 (Garage) des pièces jointes. */
function StorageCard() {
  const [f, setF] = useState(null)
  const [secret, setSecret] = useState(null)
  const [result, setResult] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.admin.storage().then(setF).catch(e => setError(e.message)) }, [])
  if (!f) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const set = k => e => setF({ ...f, [k]: e.target.type === 'checkbox' ? e.target.checked : e.target.value })
  const save = () => api.admin.saveStorage({ ...f, maxFileMb: Number(f.maxFileMb), secretKey: secret === null ? undefined : secret })
    .then(s => { setF(s); setSecret(null); setError(''); setResult({ ok: true, message: 'Settings saved.' }) })
    .catch(e => setError(e.message))
  const test = () => { setResult(null); api.admin.testStorage().then(setResult).catch(e => setError(e.message)) }
  return (
    <div className="card">
      <h2 className="card-title">Attachments (S3 storage)</h2>
      <p className="muted small">S3-compatible object storage, Garage for example: files attached to records are stored there, outside the database.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <label className="inline-check">
        <input type="checkbox" checked={f.enabled} onChange={set('enabled')} /> Attachments switched on</label>
      <div className="row3">
        <div className="field"><label htmlFor="s3-endpoint">Address</label><input id="s3-endpoint" value={f.endpoint} onChange={set('endpoint')} placeholder="http://garage:3900" /></div>
        <div className="field"><label htmlFor="s3-region">Region</label><input id="s3-region" value={f.region} onChange={set('region')} /></div>
        <div className="field"><label htmlFor="s3-bucket">Bucket</label><input id="s3-bucket" value={f.bucket} onChange={set('bucket')} placeholder="s-aloha" /></div>
      </div>
      <div className="row2">
        <div className="field"><label htmlFor="s3-key">Access key</label><input id="s3-key" value={f.accessKey} onChange={set('accessKey')} autoComplete="off" /></div>
        <SecretField id="s3-secret" label="Secret key" stored={f.hasSecretKey} value={secret} onChange={setSecret} />
      </div>
      <div className="row2">
        <div className="field"><label htmlFor="s3-max">Maximum file size (MB)</label>
          <input id="s3-max" type="number" min="1" max="100" value={f.maxFileMb} onChange={set('maxFileMb')} /></div>
        <div className="field"><label className="inline-check">
          <input type="checkbox" checked={f.pathStyle} onChange={set('pathStyle')} /> Path-style addressing (Garage, MinIO)</label></div>
      </div>
      <button className="btn" onClick={save}>Save</button>{' '}
      <button className="btn ghost" onClick={test}>Test the upload</button>
      <Updated s={f} />
      <Result r={result} />
    </div>
  )
}

/** Administration → Messagerie et stockage (ADM-60 à ADM-63, ADR-0020). */
export default function PlatformSettings() {
  return (
    <>
      <h1 className="page-title">Mail and storage</h1>
      <p className="page-sub">Passwords and keys are encrypted as soon as they are saved and never shown again; every change is traced in the audit log. Trials use the saved settings.</p>
      <MailCard />
      <StorageCard />
    </>
  )
}
