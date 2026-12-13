import React from 'react'
import { getOrganisation } from '../organisation'
import { SupportContact } from './OrganisationBrand'

/**
 * Error guard: an exception during rendering shows a message instead of unmounting the whole application (blank
 * page). Two levels:
 * - `page` (Layout, around the open page): the navigation stays usable; the guard is rearmed when the page changes
 *   (`key` set by the caller);
 * - `app` (main.jsx): last resort, if the shell itself fails.
 * The technical detail stays in a collapsed panel, for the support.
 */
export default class ErrorBoundary extends React.Component {
  state = { error: null }

  static getDerivedStateFromError(error) { return { error } }

  componentDidCatch(error, info) { console.error('Display error', error, info?.componentStack) }

  render() {
    const { error } = this.state
    if (!error) return this.props.children
    const app = this.props.level === 'app'
    return (
      <div className={'crash' + (app ? ' app' : '')} role="alert">
        <h1 className="crash-title">{app ? 'S-Aloha could not be displayed' : 'This page could not be displayed'}</h1>
        <p className="crash-text">
          An unexpected error interrupted it. No data is lost:
          {app ? ' reload the page.' : ' reload the page, or carry on elsewhere with the menu.'}
        </p>
        <div className="crash-actions">
          <button type="button" className="btn" onClick={() => window.location.reload()}>Reload the page</button>
          {/* Plain link, not <Link>: the root guard is outside the router. */}
          <a className="btn ghost" href="/">Back to the console</a>
        </div>
        {/* ORG-06: the organisation's support contact, if it is set. */}
        <SupportContact org={getOrganisation()} className="crash-text" />
        <details className="crash-details">
          <summary>Technical details</summary>
          <pre>{String(error?.message ?? error)}</pre>
        </details>
      </div>
    )
  }
}
