import React, { useEffect, useImperativeHandle, useRef, useState } from 'react'
import { api } from '../../../api'
import { dateTimeFr, setOrganisationTimeZone } from '../../fields'
import Notice from '../../components/Notice'
import Loading from '../../components/Loading'
import { loadOrganisation } from '../../organisation'
import { LoginIdentity, OrganisationLogo, PanelBrand, SupportContact } from '../../components/OrganisationBrand'
import FileButton from '../../components/FileButton'

/** Noms IANA que connaît le navigateur, pour chercher le fuseau ; le serveur fait foi (ORG-10 : un nom qu'il ne connaît pas est refusé). */
const ZONES = typeof Intl.supportedValuesOf === 'function' ? Intl.supportedValuesOf('timeZone') : []
const DAYS = [[1, 'Monday'], [2, 'Tuesday'], [3, 'Wednesday'], [4, 'Thursday'], [5, 'Friday'], [6, 'Saturday'], [7, 'Sunday']]

/** « 2026-12-07T15:04:12 », heure de l'organisation rendue par l'API sans fuseau → « 07/12/2026 15:04 ». */
export const wallClock = s => (/^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}/.test(s ?? '') ? `${s.slice(8, 10)}/${s.slice(5, 7)}/${s.slice(0, 4)} ${s.slice(11, 16)}` : '—')

const daysOf = s => new Set((s ?? '').split(',').map(x => Number(x.trim())).filter(n => n >= 1 && n <= 7))

/**
 * Administration › Organisation (ADR-0029), carte « Heure » : fuseau de l'organisation (ORG-10),
 * calendrier ouvré proposé aux nouveaux services (ORG-16), heure du résumé quotidien (ORG-18).
 */
function TimeCard({ ref, onDirty }) {
  const [f, setF] = useState(null)
  const [error, setError] = useState('')
  useEffect(() => { api.admin.organisation().then(setF).catch(e => setError(e.message)) }, [])
  // L'enregistrement est celui de la page (un seul bouton) : la carte l'expose et dit quand elle a changé.
  useImperativeHandle(ref, () => ({ save: () => save() }))
  if (!f) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const set = k => e => { onDirty(true); setF({ ...f, [k]: e.target.value }) }
  const days = daysOf(f.defaultWorkingDays)
  const toggle = n => () => {
    const next = new Set(days)
    if (next.has(n)) next.delete(n); else next.add(n)
    onDirty(true)
    setF({ ...f, defaultWorkingDays: [...next].sort().join(',') })
  }
  // La carte n'envoie que l'heure : l'identité reste inchangée ; une valeur vide efface une plage horaire.
  const save = () => api.admin.saveOrganisation({
    timeZone: f.timeZone, defaultWorkingDays: f.defaultWorkingDays, defaultOpeningTime: f.defaultOpeningTime ?? '',
    defaultClosingTime: f.defaultClosingTime ?? '', defaultHolidays: f.defaultHolidays, digestTime: f.digestTime,
  }).then(s => { setF(s); setError(''); onDirty(false); setOrganisationTimeZone(s.timeZone); loadOrganisation() })
    .catch(e => { setError(e.message); throw e })
  return (
    <div className="card gap-below">
      <h2 className="card-title">Time</h2>
      <p className="muted small">The organisation's time zone sets the time for all users, wherever their workstation is: “today”, delays, reporting, the display and entry of times, the SLAs of services without a time zone, discovery and the daily digest.</p>
      {f.problem && <Notice tone="warn">{f.problem}</Notice>}
      {error && <Notice tone="error">{error}</Notice>}
      <div className="row2">
        <div className="field"><label htmlFor="org-zone">Time zone</label>
          <input id="org-zone" list="org-zones" value={f.timeZone} onChange={set('timeZone')} placeholder="Europe/Paris" autoComplete="off"
            aria-describedby="org-zone-aide" />
          <datalist id="org-zones">{ZONES.map(z => <option key={z} value={z} />)}</datalist>
          <small className="field-hint" id="org-zone-aide">An IANA name: Europe/Paris, Indian/Antananarivo, Pacific/Tahiti… Organisation time when the page was opened: <b>{wallClock(f.localNow)}</b>.</small></div>
        <div className="field"><label htmlFor="org-digest">Email daily digest</label>
          <input id="org-digest" type="time" value={f.digestTime} onChange={set('digestTime')} aria-describedby="org-digest-aide" />
          <small className="field-hint" id="org-digest-aide">Sent every day at this time, organisation time, to those who chose it.</small></div>
      </div>
      <fieldset className="field">
        <legend>Working calendar proposed to new services</legend>
        <p className="muted small">It prefills the form of a new service, with no effect on existing services. With no day ticked and no hours: 24 h/24, 7 d/7.</p>
        <div role="group" aria-label="Working days">
          {DAYS.map(([n, label]) => (
            <label key={n} className="check">
              <input type="checkbox" checked={days.has(n)} onChange={toggle(n)} /> {label}</label>))}
        </div>
        <div className="row3">
          <div className="field"><label htmlFor="org-open">Opening</label>
            <input id="org-open" type="time" value={f.defaultOpeningTime ?? ''} onChange={set('defaultOpeningTime')} /></div>
          <div className="field"><label htmlFor="org-close">Closing</label>
            <input id="org-close" type="time" value={f.defaultClosingTime ?? ''} onChange={set('defaultClosingTime')} /></div>
        </div>
        <div className="field"><label htmlFor="org-holidays">Public holidays</label>
          <textarea id="org-holidays" rows={2} value={f.defaultHolidays} onChange={set('defaultHolidays')}
            placeholder="YYYY-MM-DD, one per line or separated by spaces" /></div>
      </fieldset>
      {f.updatedAt && <p className="muted small">Changed on {dateTimeFr(f.updatedAt)} by {f.updatedBy}.</p>}
    </div>
  )
}

const LOGOS = [['light', 'Logo for a light background'], ['dark', 'Logo for a dark background (optional: otherwise, the light one)']]

/** L'organisation telle que l'interface la lit (ORG-07), d'après les réglages saisis : pour l'aperçu. */
const previewOf = f => ({
  timeZone: f.timeZone, name: f.name.trim(), shortName: f.shortName.trim() || f.name.trim(), loginMessage: f.loginMessage.trim(),
  support: { email: f.supportEmail.trim(), phone: f.supportPhone.trim(), url: f.supportUrl.trim() }, logos: f.logos,
})

/**
 * Administration › Organisation (ADR-0029), carte « Identité » : nom et nom court (ORG-03), message de la page de
 * connexion et contact du support (ORG-06), logos clair et sombre (ORG-05), avec l'aperçu de l'en-tête du panneau
 * et de la page de connexion dans les deux thèmes. Sans réglage, rien ne change (ORG-02) ; le lien « Code source »
 * reste, sans réglage pour l'ôter (ORG-04).
 */
function IdentityCard({ ref, onDirty }) {
  const [f, setF] = useState(null)
  const [error, setError] = useState('')
  useImperativeHandle(ref, () => ({ save: () => save() }))
  useEffect(() => {
    api.admin.organisation().then(s => setF({
      name: s.name ?? '', shortName: s.shortName ?? '', loginMessage: s.loginMessage ?? '', supportEmail: s.support?.email ?? '',
      supportPhone: s.support?.phone ?? '', supportUrl: s.support?.url ?? '', logos: s.logos ?? { light: null, dark: null }, timeZone: s.timeZone,
    })).catch(e => setError(e.message))
  }, [])
  if (!f) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const set = k => e => { onDirty(true); setF({ ...f, [k]: e.target.value }) }
  // La carte n'envoie que l'identité : l'heure reste inchangée.
  const save = () => api.admin.saveOrganisation({
    name: f.name, shortName: f.shortName, loginMessage: f.loginMessage, supportEmail: f.supportEmail, supportPhone: f.supportPhone, supportUrl: f.supportUrl,
  }).then(() => { setError(''); onDirty(false); loadOrganisation() }).catch(e => { setError(e.message); throw e })
  const logo = (theme, file) => (file ? api.admin.saveOrganisationLogo(theme, file) : api.admin.removeOrganisationLogo(theme))
    .then(logos => { setF(prev => ({ ...prev, logos })); setError(''); loadOrganisation() }).catch(e => setError(e.message))
  const org = previewOf(f)
  return (
    <div className="card gap-below">
      <h2 className="card-title">Identity</h2>
      <p className="muted small">The organisation's name and logo come first, S-Aloha stays named: navigation panel, sign-in page, tab title, email subject and footer, error pages. With no name or logo, the interface stays that of S-Aloha.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <div className="row2">
        <div className="field"><label htmlFor="org-name">Organisation name</label>
          <input id="org-name" value={f.name} onChange={set('name')} maxLength={100} placeholder="E.g.: Town hall of Papeete" /></div>
        <div className="field"><label htmlFor="org-short">Short name</label>
          <input id="org-short" value={f.shortName} onChange={set('shortName')} maxLength={20} placeholder="The name, otherwise" aria-describedby="org-short-aide" />
          <small className="field-hint" id="org-short-aide">Tab title (“Papeete · S-Aloha”) and email subject; 20 characters at most.</small></div>
      </div>
      <div className="field"><label htmlFor="org-message">Sign-in page message</label>
        <textarea id="org-message" rows={2} value={f.loginMessage} onChange={set('loginMessage')} maxLength={300}
          placeholder="E.g.: Sign in with your town hall account." aria-describedby="org-message-aide" />
        <small className="field-hint" id="org-message-aide">Plain text, 300 characters at most ({300 - f.loginMessage.length} remaining).</small></div>
      <fieldset className="field">
        <legend>Support contact</legend>
        <p className="muted small">On the sign-in page, the error pages and at the foot of emails; each optional.</p>
        <div className="row3">
          <div className="field"><label htmlFor="org-mail">Email</label>
            <input id="org-mail" type="email" value={f.supportEmail} onChange={set('supportEmail')} placeholder="support@example.org" /></div>
          <div className="field"><label htmlFor="org-phone">Phone</label>
            <input id="org-phone" type="tel" value={f.supportPhone} onChange={set('supportPhone')} placeholder="+33 1 23 45 67 89" /></div>
          <div className="field"><label htmlFor="org-url">Lien</label>
            <input id="org-url" type="url" value={f.supportUrl} onChange={set('supportUrl')} placeholder="https://support.example.org" /></div>
        </div>
      </fieldset>

      <h3 className="subsection-title spaced">Logos</h3>
      <p className="muted small">PNG or WebP, 512 KB at most, from 32 to 2,048 pixels per side; SVG is refused. Each upload or removal applies at once, without “Save”, and is traced in the audit log.</p>
      <div className="row2">
        {LOGOS.map(([theme, label]) => (
          <div className="field" key={theme}>
            <label htmlFor={'org-logo-' + theme}>{label}</label>
            <div className={'org-preview logo-preview ' + (theme === 'dark' ? 'nav' : 'light')}>
              {f.logos[theme] ? <OrganisationLogo org={{ logos: { [theme]: f.logos[theme] } }} background={theme} size={40} />
                : <span className="small">No logo.</span>}
            </div>
            <div className="file-choice">
              <FileButton id={'org-logo-' + theme} className="btn ghost small" label={f.logos[theme] ? 'Replace the logo' : 'Upload a logo'}
                inputLabel={label} accept="image/png,image/webp" onFile={file => logo(theme, file)} />
              {f.logos[theme] && <button type="button" className="btn ghost small" onClick={() => logo(theme, null)}>Remove the logo {theme}</button>}
            </div>
          </div>))}
      </div>

      <h3 className="subsection-title spaced">Preview</h3>
      <div className="org-previews">
        <figure><div className="org-preview nav"><PanelBrand org={org} subtitle="IT service management" /></div>
          <figcaption>Navigation panel header</figcaption></figure>
        <figure><div className="org-preview light"><LoginIdentity org={org} background="light" /><SupportContact org={org} />
          {!org.name && !org.logos.light && !org.loginMessage && <span className="small">Sign-in card unchanged.</span>}</div>
          <figcaption>Sign-in page, light theme</figcaption></figure>
        <figure><div className="org-preview dark-bg"><LoginIdentity org={org} background="dark" /><SupportContact org={org} />
          {!org.name && !org.logos.light && !org.loginMessage && <span className="small">Sign-in card unchanged.</span>}</div>
          <figcaption>Sign-in page, dark theme</figcaption></figure>
      </div>
    </div>
  )
}

/** Administration › Organisation (ORG-01 à ORG-18, ADR-0029). */
export default function Organisation() {
  // Audit de design, A53 : un seul « Enregistrer » pour l'identité et l'heure ; il n'envoie que la carte modifiée.
  const identity = useRef(null)
  const time = useRef(null)
  const [dirty, setDirty] = useState({ identity: false, time: false })
  const [message, setMessage] = useState(null)
  const mark = k => v => { if (v) setMessage(null); setDirty(d => (d[k] === v ? d : { ...d, [k]: v })) }
  const changed = [dirty.identity && 'identity', dirty.time && 'time'].filter(Boolean)
  const save = async () => {
    const done = []
    try {
      if (dirty.identity) { await identity.current.save(); done.push('identity') }
      if (dirty.time) { await time.current.save(); done.push('time') }
      setMessage({ ok: true, text: `Settings saved: ${done.join(', ')}.` })
    } catch {
      // La carte en cause affiche l'erreur de l'API ; ce qui a pu être enregistré avant elle est dit.
      setMessage({ ok: false, text: done.length ? `Saved: ${done.join(', ')}. The rest was refused: see the card's message.` : 'Save refused: see the card\'s message.' })
    }
  }
  return (
    <>
      <h1 className="page-title">Organisation</h1>
      <p className="page-sub">The identity and the time of the organisation that uses S-Aloha; every change is traced in the audit log.</p>
      <IdentityCard ref={identity} onDirty={mark('identity')} />
      <TimeCard ref={time} onDirty={mark('time')} />
      <div className="toolbar sticky-save">
        <button className="btn" onClick={save} disabled={changed.length === 0}>Save</button>
        <span className="muted small" role="status">{changed.length ? `Changed: ${changed.join(', ')}.` : 'No change.'}</span>
      </div>
      <Notice msg={message} />
    </>
  )
}
