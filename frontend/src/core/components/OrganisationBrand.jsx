import React from 'react'
import { BrandMark } from './icons'
import { logoUrl, supportOf } from '../organisation'

/*
 * Co-marquage (ORG-02 à ORG-06, ADR-0029) : le logo et le nom de l'organisation passent en premier, Tafarina
 * reste nommé. Sans réglage, l'emblème et le nom de Tafarina, comme avant (ORG-02).
 */

/**
 * Logo de l'organisation sur un fond `clair`, `sombre`, ou celui du thème (`theme` : la version claire sous le
 * thème clair, la sombre sous le thème sombre) ; à défaut de logo, l'emblème de Tafarina (`fallback`).
 */
export function OrganisationLogo({ org, background = 'clair', size = 32, fallback = true }) {
  const light = logoUrl(org, 'clair')
  const dark = logoUrl(org, 'sombre')
  if (!light) return fallback ? <BrandMark size={size} /> : null
  const img = (src, className = '') => (
    <img className={'org-logo ' + className} src={src} alt="" style={{ height: size, maxWidth: size * 4 }} />)
  if (background !== 'theme' || light === dark) return img(background === 'sombre' ? dark : light)
  return <>{img(light, 'for-light')}{img(dark, 'for-dark')}</>
}

/** En-tête du panneau de navigation (fond sombre) : logo et nom de l'organisation, « Tafarina » dessous. */
export function PanelBrand({ org, subtitle }) {
  return (
    <div className="panel-brand">
      {logoUrl(org) && <div className="panel-brand-logo"><OrganisationLogo org={org} background="sombre" size={28} /></div>}
      <p className="brand-name">{org.name || 'Tafarina'}</p>
      <p className="brand-sub">{org.name ? 'Tafarina' : subtitle}</p>
    </div>
  )
}

/** ORG-06 : « Support : courriel · téléphone · lien » ; rien sans contact réglé. */
export function SupportContact({ org, className = 'muted small' }) {
  const s = supportOf(org)
  if (!s) return null
  const items = [
    s.email && <a key="e" href={'mailto:' + s.email}>{s.email}</a>,
    s.phone && <a key="t" href={'tel:' + s.phone.replace(/[^\d+]/g, '')}>{s.phone}</a>,
    // Un lien http(s) seulement, comme l'API l'exige.
    /^https?:\/\//i.test(s.url) && <a key="u" href={s.url} target="_blank" rel="noreferrer">{s.url.replace(/^https?:\/\//i, '')}</a>,
  ].filter(Boolean)
  return (
    <p className={'support-contact ' + className}>
      Support : {items.flatMap((x, i) => (i ? [' · ', x] : [x]))}
    </p>
  )
}

/**
 * ORG-03, ORG-04, ORG-06 : en tête de la carte de connexion, le logo et le nom de l'organisation, « avec
 * Tafarina », puis son message (texte brut) ; rien sans réglage. `background` force un fond pour l'aperçu.
 */
export function LoginIdentity({ org, background = 'theme' }) {
  if (!org.name && !logoUrl(org) && !org.loginMessage) return null
  return (
    <div className="login-org">
      {(org.name || logoUrl(org)) && (
        <div className="login-org-head">
          {logoUrl(org) && <OrganisationLogo org={org} background={background} size={40} />}
          <div>
            <p className="login-org-name">{org.name || 'Tafarina'}</p>
            {org.name && <p className="muted small">avec Tafarina</p>}
          </div>
        </div>)}
      {org.loginMessage && <p className="login-org-message">{org.loginMessage}</p>}
    </div>
  )
}
