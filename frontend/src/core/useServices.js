import { useEffect, useMemo, useState } from 'react'
import { api } from '../api'

/** Service catalogue (SLM-10), loaded once; null while loading. */
export default function useServices() {
  const [services, setServices] = useState(null)
  useEffect(() => { Promise.resolve().then(() => api.services.list()).then(setServices).catch(() => setServices([])) }, [])
  return services
}

/** Label of a service in a list: a retired service can no longer be chosen (SLM-15) but stays readable. */
export const serviceLabel = s => (s.status === 'Retired' ? `${s.title} (retired)` : s.title)

/** SLM-10, INC-20: "service" field chosen from the catalogue, instead of free text. */
export const serviceField = (services, label = 'Affected service') => ({
  key: 'serviceId', label, type: 'select', numeric: true,
  options: services.map(s => ({ value: s.id, label: serviceLabel(s) })),
})

/**
 * Configuration of a practice whose service comes from the catalogue: the text field
 * `affectedService` is replaced by the choice of service, or added after `after`.
 */
export function withServices(config, services, after) {
  const field = serviceField(services)
  const fields = config.fields.some(f => f.key === 'affectedService')
    ? config.fields.map(f => (f.key === 'affectedService' ? field : f))
    : config.fields.flatMap(f => (f.key === after ? [f, field] : [f]))
  return { ...config, fields }
}

/** Hook: the configuration completed with the catalogue (null while it loads). */
export function useServiceConfig(config, after) {
  const services = useServices()
  return useMemo(() => (services ? withServices(config, services, after) : null), [services, config, after])
}
