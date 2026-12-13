import React from 'react'
import { BrandMark } from './icons'
import { logoUrl, supportOf } from '../organisation'

/*
 * Co-branding (ORG-02 to ORG-06, ADR-0029): the organisation's logo and name come first, S-Aloha
 * stays named. Without settings, the S-Aloha emblem and name, as before (ORG-02).
 */

/**
 * Organisation logo on a `light` or `dark` background, or the theme's (`theme`: the light version under the
 * light theme, the dark one under the dark theme); without a logo, the S-Aloha emblem (`fallback`).
 */
export function OrganisationLogo({ org, background = 'light', size = 32, fallback = true }) {
  const light = logoUrl(org, 'light')
  const dark = logoUrl(org, 'dark')
  if (!light) return fallback ? <BrandMark size={size} /> : null
  const img = (src, className = '') => (
    <img className={'org-logo ' + className} src={src} alt="" style={{ height: size, maxWidth: size * 4 }} />)
  if (background !== 'theme' || light === dark) return img(background === 'dark' ? dark : light)
  return <>{img(light, 'for-light')}{img(dark, 'for-dark')}</>
}

/** Header of the navigation panel (dark background): organisation logo and name, "S-Aloha" below. */
export function PanelBrand({ org, subtitle }) {
  return (
    <div className="panel-brand">
      {logoUrl(org) && <div className="panel-brand-logo"><OrganisationLogo org={org} background="dark" size={28} /></div>}
      <p className="brand-name">{org.name || 'S-Aloha'}</p>
      <p className="brand-sub">{org.name ? 'S-Aloha' : subtitle}</p>
    </div>
  )
}

/** ORG-06: "Support: email · phone · link"; nothing without a contact set. */
export function SupportContact({ org, className = 'muted small' }) {
  const s = supportOf(org)
  if (!s) return null
  const items = [
    s.email && <a key="e" href={'mailto:' + s.email}>{s.email}</a>,
    s.phone && <a key="t" href={'tel:' + s.phone.replace(/[^\d+]/g, '')}>{s.phone}</a>,
    // An http(s) link only, as the API requires.
    /^https?:\/\//i.test(s.url) && <a key="u" href={s.url} target="_blank" rel="noreferrer">{s.url.replace(/^https?:\/\//i, '')}</a>,
  ].filter(Boolean)
  return (
    <p className={'support-contact ' + className}>
      Support: {items.flatMap((x, i) => (i ? [' · ', x] : [x]))}
    </p>
  )
}

/**
 * ORG-03, ORG-04, ORG-06: at the top of the sign-in card, the organisation's logo and name, "with
 * S-Aloha", then its message (plain text); nothing without settings. `background` forces a background for the preview.
 */
export function LoginIdentity({ org, background = 'theme' }) {
  if (!org.name && !logoUrl(org) && !org.loginMessage) return null
  return (
    <div className="login-org">
      {(org.name || logoUrl(org)) && (
        <div className="login-org-head">
          {logoUrl(org) && <OrganisationLogo org={org} background={background} size={40} />}
          <div>
            <p className="login-org-name">{org.name || 'S-Aloha'}</p>
            {org.name && <p className="muted small">with S-Aloha</p>}
          </div>
        </div>)}
      {org.loginMessage && <p className="login-org-message">{org.loginMessage}</p>}
    </div>
  )
}
