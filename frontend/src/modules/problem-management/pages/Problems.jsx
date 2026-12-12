import React from 'react'
import { useSearchParams } from 'react-router-dom'
import RecordList from '../../../core/components/RecordList'
import { problemConfig } from '../config'
import { useServiceConfig } from '../../../core/useServices'
import { useCategoryConfig } from '../../../core/useCategories'
import Loading from '../../../core/components/Loading'

/**
 * Registre des problèmes (F15, constat 18) : le registre commun, comme les autres pratiques. Le
 * statut vit dans l'adresse : l'entrée « Erreurs connues » de la navigation est ce registre filtré.
 */
export default function Problems() {
  const config = useCategoryConfig(useServiceConfig(problemConfig), 'problem')
  const [params] = useSearchParams()
  if (!config) return <Loading page />
  const known = params.get('status') === 'Known error'
  return <RecordList config={known ? {
    ...config, title: 'Known errors',
    sub: 'Problems whose cause is identified and workaround documented, awaiting a permanent fix.',
  } : config} />
}
