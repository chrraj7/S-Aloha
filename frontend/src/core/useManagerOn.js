import { getUser } from '../api'
import usePerimeters from './usePerimeters'

/**
 * PER-06: manager of a record's perimeter, like the API's `IsManager`
 * (ADR-0014 D4: the per-perimeter role takes precedence over the AD role); as long as the list is not
 * loaded, or without a known perimeter, the AD role.
 */
export default function useManagerOn(perimeterId) {
  const here = usePerimeters().find(p => p.id === perimeterId)?.role
  return ['Admin', 'Manager'].includes(here ?? getUser()?.role)
}
