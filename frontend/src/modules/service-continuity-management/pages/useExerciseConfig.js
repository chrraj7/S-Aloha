import { useMemo } from 'react'
import useServices from '../../../core/useServices'
import { exerciseConfig } from '../config'

/** La configuration des exercices, complétée du catalogue des services ; null tant qu'il charge. */
export default function useExerciseConfig() {
  const services = useServices()
  return useMemo(() => (services ? exerciseConfig(services) : null), [services])
}
