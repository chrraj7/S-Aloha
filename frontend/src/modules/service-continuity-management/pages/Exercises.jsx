import React from 'react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import RecordList from '../../../core/components/RecordList'
import Loading from '../../../core/components/Loading'
import useExerciseConfig from './useExerciseConfig'

/** Pratiques › Continuité : registre des exercices de reprise et de crise (SCM-01). */
export default function Exercises() {
  const config = useExerciseConfig()
  const [params] = useSearchParams()
  if (!config) return <Loading />
  // SCM-11 : l'export reprend les filtres du registre qui s'y appliquent (statut, type, périmètre).
  const filters = Object.fromEntries(['status', 'type', 'perimeter'].map(k => [k, params.get(k) ?? '']))
  return (
    <>
      <RecordList config={config} />
      <p className="gap-above no-print">
        <button type="button" className="btn ghost small" onClick={() => api.exercises.exportCsv(filters).catch(() => {})}>Exporter le registre (CSV)</button>
      </p>
    </>)
}
