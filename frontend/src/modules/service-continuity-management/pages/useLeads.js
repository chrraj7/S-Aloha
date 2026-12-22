import useManagerOn from '../../../core/useManagerOn'
import { getUser } from '../../../api'

/** Qui mène l'exercice : son organisateur, ou un gestionnaire de son périmètre (SCM-02). */
export default function useLeads(exercise) {
  const manager = useManagerOn(exercise.perimeterId)
  const me = (getUser()?.username ?? '').toLowerCase()
  return manager || (exercise.ownerType === 'User' && (exercise.ownerId ?? '').toLowerCase() === me && me !== '')
}
