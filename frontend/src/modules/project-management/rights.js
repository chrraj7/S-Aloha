import { getUser } from '../../api'
import useManagerOn from '../../core/useManagerOn'

/**
 * PRJ-04: project manager (owner, user account) or manager of the project's
 * perimeter, like the API's `ProjectRights.IsLead` (PER-06: the per-perimeter role takes precedence over the
 * AD role).
 */
export default function useIsLead(project) {
  const manager = useManagerOn(project.perimeterId)
  const u = getUser()
  if (manager) return true
  return project.ownerType !== 'Group' && !!project.ownerId
    && project.ownerId.toLowerCase() === (u?.username ?? '').toLowerCase()
}
