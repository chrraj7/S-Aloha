import React, { useEffect, useState } from 'react'
import { api } from '../../../api'
import { dateTimeFr, setOrganisationTimeZone } from '../../fields'
import Notice from '../../components/Notice'
import Loading from '../../components/Loading'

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
function TimeCard() {
  const [f, setF] = useState(null)
  const [error, setError] = useState('')
  const [saved, setSaved] = useState(false)
  useEffect(() => { api.admin.organisation().then(setF).catch(e => setError(e.message)) }, [])
  if (!f) return error ? <Notice tone="error">{error}</Notice> : <Loading />
  const set = k => e => { setSaved(false); setF({ ...f, [k]: e.target.value }) }
  const days = daysOf(f.defaultWorkingDays)
  const toggle = n => () => {
    const next = new Set(days)
    if (next.has(n)) next.delete(n); else next.add(n)
    setSaved(false)
    setF({ ...f, defaultWorkingDays: [...next].sort().join(',') })
  }
  const save = () => api.admin.saveOrganisation({
    timeZone: f.timeZone, defaultWorkingDays: f.defaultWorkingDays, defaultOpeningTime: f.defaultOpeningTime || null,
    defaultClosingTime: f.defaultClosingTime || null, defaultHolidays: f.defaultHolidays, digestTime: f.digestTime,
  }).then(s => { setF(s); setError(''); setSaved(true); setOrganisationTimeZone(s.timeZone) }).catch(e => { setSaved(false); setError(e.message) })
  return (
    <div className="card" style={{ marginBottom: 16 }}>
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
      <button className="btn" onClick={save}>Enregistrer</button>
      {saved && <Notice msg={{ ok: true, text: 'Réglages enregistrés.' }} />}
      {f.updatedAt && <p className="muted small">Modifié le {dateTimeFr(f.updatedAt)} par {f.updatedBy}.</p>}
    </div>
  )
}

/** Administration › Organisation (ORG-10 à ORG-18, ADR-0029). */
export default function Organisation() {
  return (
    <>
      <h1 className="page-title">Organisation</h1>
      <p className="page-sub">L’heure de l’organisation qui emploie S-Aloha ; chaque modification est tracée au journal d’audit.</p>
      <TimeCard />
    </>
  )
}
