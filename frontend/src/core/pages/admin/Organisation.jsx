import React, { useEffect, useImperativeHandle, useRef, useState } from 'react'
import { api } from '../../../api'
import { dateTimeFr, setOrganisationTimeZone } from '../../fields'
import Notice from '../../components/Notice'
import Loading from '../../components/Loading'
import { loadOrganisation } from '../../organisation'
import { LoginIdentity, OrganisationLogo, PanelBrand, SupportContact } from '../../components/OrganisationBrand'
import FileButton from '../../components/FileButton'
import { confirmAction } from '../../components/ConfirmDialog'

/** Noms IANA que connaît le navigateur, pour chercher le fuseau ; le serveur fait foi (ORG-10 : un nom qu'il ne connaît pas est refusé). */
const ZONES = typeof Intl.supportedValuesOf === 'function' ? Intl.supportedValuesOf('timeZone') : []
const DAYS = [[1, 'Lundi'], [2, 'Mardi'], [3, 'Mercredi'], [4, 'Jeudi'], [5, 'Vendredi'], [6, 'Samedi'], [7, 'Dimanche']]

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
      <h2 className="card-title">Heure</h2>
      <p className="muted small">Le fuseau de l’organisation fait l’heure de tous les utilisateurs, où que soit leur poste : « aujourd’hui »,
        les retards, le reporting, l’affichage et la saisie des heures, les SLA des services sans fuseau, la découverte et le résumé quotidien.</p>
      {f.problem && <Notice tone="warn">{f.problem}</Notice>}
      {error && <Notice tone="error">{error}</Notice>}
      <div className="row2">
        <div className="field"><label htmlFor="org-zone">Fuseau horaire</label>
          <input id="org-zone" list="org-zones" value={f.timeZone} onChange={set('timeZone')} placeholder="Europe/Paris" autoComplete="off"
            aria-describedby="org-zone-aide" />
          <datalist id="org-zones">{ZONES.map(z => <option key={z} value={z} />)}</datalist>
          <small className="field-hint" id="org-zone-aide">Un nom IANA : Europe/Paris, Indian/Antananarivo, Pacific/Tahiti…
            Heure de l’organisation à l’ouverture de la page : <b>{wallClock(f.localNow)}</b>.</small></div>
        <div className="field"><label htmlFor="org-digest">Résumé quotidien des courriels</label>
          <input id="org-digest" type="time" value={f.digestTime} onChange={set('digestTime')} aria-describedby="org-digest-aide" />
          <small className="field-hint" id="org-digest-aide">Envoyé chaque jour à cette heure, heure de l’organisation, à qui l’a choisi.</small></div>
      </div>
      <fieldset className="field">
        <legend>Calendrier ouvré proposé aux nouveaux services</legend>
        <p className="muted small">Il préremplit le formulaire d’un nouveau service, sans effet sur les services existants.
          Sans jour coché ni horaire : 24 h/24, 7 j/7.</p>
        <div role="group" aria-label="Jours ouvrés">
          {DAYS.map(([n, label]) => (
            <label key={n} className="check">
              <input type="checkbox" checked={days.has(n)} onChange={toggle(n)} /> {label}</label>))}
        </div>
        <div className="row3">
          <div className="field"><label htmlFor="org-open">Ouverture</label>
            <input id="org-open" type="time" value={f.defaultOpeningTime ?? ''} onChange={set('defaultOpeningTime')} /></div>
          <div className="field"><label htmlFor="org-close">Fermeture</label>
            <input id="org-close" type="time" value={f.defaultClosingTime ?? ''} onChange={set('defaultClosingTime')} /></div>
        </div>
        <div className="field"><label htmlFor="org-holidays">Jours fériés</label>
          <textarea id="org-holidays" rows={2} value={f.defaultHolidays} onChange={set('defaultHolidays')}
            placeholder="AAAA-MM-JJ, un par ligne ou séparés par des espaces" /></div>
      </fieldset>
      {f.updatedAt && <p className="muted small">Modifié le {dateTimeFr(f.updatedAt)} par {f.updatedBy}.</p>}
    </div>
  )
}

const LOGOS = [['clair', 'Logo pour fond clair'], ['sombre', 'Logo pour fond sombre (facultatif : à défaut, le clair)']]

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
      supportPhone: s.support?.phone ?? '', supportUrl: s.support?.url ?? '', logos: s.logos ?? { clair: null, sombre: null }, timeZone: s.timeZone,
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
  // #1078 : le retrait d'un logo se confirme : le fichier est supprimé, il faudra le déposer de nouveau.
  const removeLogo = theme => confirmAction({ title: `Retirer le logo ${theme} ?`,
    body: 'Le fichier est supprimé ; pour le retrouver, il faudra le déposer de nouveau.', confirmLabel: 'Retirer', danger: true })
    .then(ok => ok && logo(theme, null))
  const org = previewOf(f)
  return (
    <div className="card gap-below">
      <h2 className="card-title">Identité</h2>
      <p className="muted small">Le nom et le logo de l’organisation passent en premier, Tafarina reste nommé : panneau de navigation, page de
        connexion, titre de l’onglet, objet et pied des courriels, pages d’erreur. Sans nom ni logo, l’interface reste celle de Tafarina.</p>
      {error && <Notice tone="error">{error}</Notice>}
      <div className="row2">
        <div className="field"><label htmlFor="org-name">Nom de l’organisation</label>
          <input id="org-name" value={f.name} onChange={set('name')} maxLength={100} placeholder="Ex. : Mairie de Papeete" /></div>
        <div className="field"><label htmlFor="org-short">Nom court</label>
          <input id="org-short" value={f.shortName} onChange={set('shortName')} maxLength={20} placeholder="Le nom, à défaut" aria-describedby="org-short-aide" />
          <small className="field-hint" id="org-short-aide">Titre de l’onglet (« Papeete · Tafarina ») et objet des courriels ; 20 caractères au plus.</small></div>
      </div>
      <div className="field"><label htmlFor="org-message">Message de la page de connexion</label>
        <textarea id="org-message" rows={2} value={f.loginMessage} onChange={set('loginMessage')} maxLength={300}
          placeholder="Ex. : Connectez-vous avec votre compte de la mairie." aria-describedby="org-message-aide" />
        <small className="field-hint" id="org-message-aide">Texte brut, 300 caractères au plus ({300 - f.loginMessage.length} restants).</small></div>
      <fieldset className="field">
        <legend>Contact du support</legend>
        <p className="muted small">Sur la page de connexion, les pages d’erreur et au pied des courriels ; chacun facultatif.</p>
        <div className="row3">
          <div className="field"><label htmlFor="org-mail">Courriel</label>
            <input id="org-mail" type="email" value={f.supportEmail} onChange={set('supportEmail')} placeholder="support@example.org" /></div>
          <div className="field"><label htmlFor="org-phone">Téléphone</label>
            <input id="org-phone" type="tel" value={f.supportPhone} onChange={set('supportPhone')} placeholder="+33 1 23 45 67 89" /></div>
          <div className="field"><label htmlFor="org-url">Lien</label>
            <input id="org-url" type="url" value={f.supportUrl} onChange={set('supportUrl')} placeholder="https://support.example.org" /></div>
        </div>
      </fieldset>

      <h3 className="subsection-title spaced">Logos</h3>
      <p className="muted small">PNG ou WebP, 512 Ko au plus, de 32 à 2 048 pixels de côté ; le SVG est refusé. Chaque dépôt ou retrait
        s’applique aussitôt, sans passer par « Enregistrer », et se trace au journal d’audit.</p>
      <div className="row2">
        {LOGOS.map(([theme, label]) => (
          <div className="field" key={theme}>
            <label htmlFor={'org-logo-' + theme}>{label}</label>
            <div className={'org-preview logo-preview ' + (theme === 'sombre' ? 'nav' : 'light')}>
              {f.logos[theme] ? <OrganisationLogo org={{ logos: { [theme]: f.logos[theme] } }} background={theme} size={40} />
                : <span className="small">Aucun logo.</span>}
            </div>
            <div className="file-choice">
              <FileButton id={'org-logo-' + theme} className="btn ghost small" label={f.logos[theme] ? 'Remplacer le logo' : 'Déposer un logo'}
                inputLabel={label} accept="image/png,image/webp" onFile={file => logo(theme, file)} />
              {f.logos[theme] && <button type="button" className="btn ghost small danger" onClick={() => removeLogo(theme)}>Retirer le logo {theme}</button>}
            </div>
          </div>))}
      </div>

      <h3 className="subsection-title spaced">Aperçu</h3>
      <div className="org-previews">
        <figure><div className="org-preview nav"><PanelBrand org={org} subtitle="Gestion des services IT" /></div>
          <figcaption>En-tête du panneau de navigation</figcaption></figure>
        <figure><div className="org-preview light"><LoginIdentity org={org} background="clair" /><SupportContact org={org} />
          {!org.name && !org.logos.clair && !org.loginMessage && <span className="small">Carte de connexion inchangée.</span>}</div>
          <figcaption>Page de connexion, thème clair</figcaption></figure>
        <figure><div className="org-preview dark-bg"><LoginIdentity org={org} background="sombre" /><SupportContact org={org} />
          {!org.name && !org.logos.clair && !org.loginMessage && <span className="small">Carte de connexion inchangée.</span>}</div>
          <figcaption>Page de connexion, thème sombre</figcaption></figure>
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
  const changed = [dirty.identity && 'identité', dirty.time && 'heure'].filter(Boolean)
  const save = async () => {
    const done = []
    try {
      if (dirty.identity) { await identity.current.save(); done.push('identité') }
      if (dirty.time) { await time.current.save(); done.push('heure') }
      setMessage({ ok: true, text: `Réglages enregistrés : ${done.join(', ')}.` })
    } catch {
      // La carte en cause affiche l'erreur de l'API ; ce qui a pu être enregistré avant elle est dit.
      setMessage({ ok: false, text: done.length ? `Enregistré : ${done.join(', ')}. Le reste a été refusé : voir le message de la carte.` : 'Enregistrement refusé : voir le message de la carte.' })
    }
  }
  return (
    <>
      <h1 className="page-title">Organisation</h1>
      <p className="page-sub">L’identité et l’heure de l’organisation qui emploie Tafarina ; chaque modification est tracée au journal d’audit.</p>
      <IdentityCard ref={identity} onDirty={mark('identity')} />
      <TimeCard ref={time} onDirty={mark('time')} />
      <div className="toolbar sticky-save">
        <button className="btn" onClick={save} disabled={changed.length === 0}>Enregistrer</button>
        <span className="muted small" role="status">{changed.length ? `Modifié : ${changed.join(', ')}.` : 'Aucune modification.'}</span>
      </div>
      <Notice msg={message} />
    </>
  )
}
