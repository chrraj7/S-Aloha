import { api } from '../api'
import { setOrganisationTimeZone } from './fields'

/**
 * ORG-07, ORG-13 (ADR-0029) : ce que l'application lit de l'organisation sans connexion, avant son
 * premier affichage ; à l'étape 1a, le fuseau. Sans réponse dans le délai, l'heure du poste.
 */
export function loadOrganisation({ timeout = 3000 } = {}) {
  const late = new Promise(resolve => setTimeout(resolve, timeout))
  const read = api.organisation.get().then(o => setOrganisationTimeZone(o?.timeZone)).catch(() => {})
  return Promise.race([read, late])
}
