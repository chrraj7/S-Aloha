import { useEffect, useMemo, useState } from 'react'
import { api } from '../../../api'
import { agreementConfig } from '../config'

/** SLA configuration, once the service catalogue is loaded (null before). */
export default function useAgreementConfig() {
  const [services, setServices] = useState(null)
  useEffect(() => { api.services.list().then(setServices).catch(() => setServices([])) }, [])
  return useMemo(() => (services ? agreementConfig(services) : null), [services])
}
