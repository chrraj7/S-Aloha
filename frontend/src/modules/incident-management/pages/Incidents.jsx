import React from 'react'
import RecordList from '../../../core/components/RecordList'
import { incidentConfig } from '../config'
import { useServiceConfig } from '../../../core/useServices'
import { useCategoryConfig } from '../../../core/useCategories'
import Loading from '../../../core/components/Loading'

export default function Incidents() {
  const config = useCategoryConfig(useServiceConfig(incidentConfig), 'incident')
  return config ? <RecordList config={config} /> : <Loading page />
}
