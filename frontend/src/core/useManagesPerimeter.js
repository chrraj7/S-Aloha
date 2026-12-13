import { getUser } from '../api'
import usePerimeters from './usePerimeters'

/**
 * PER-13: the reference data without a perimeter (freezes, standard templates, catalogue, ends of support,
 * categories) are maintained by the Admin or by a manager of at least one perimeter, like the
 * API's "Manager" policy. ADR-0014 D4: the per-perimeter role takes precedence over the AD role;
 * as long as the list is not loaded, the AD role.
 */
export default function useManagesPerimeter() {
  const role = getUser()?.role
  const perimeters = usePerimeters()
  if (role === 'Admin') return true
  if (perimeters.length === 0) return role === 'Manager'
  return perimeters.some(p => ['Admin', 'Manager'].includes(p.role))
}
