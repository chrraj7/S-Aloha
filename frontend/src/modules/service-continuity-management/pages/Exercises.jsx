import React, { useState } from 'react'
import { useSearchParams } from 'react-router-dom'
import { api } from '../../../api'
import RecordList from '../../../core/components/RecordList'
import Loading from '../../../core/components/Loading'
import Notice from '../../../core/components/Notice'
import useExerciseConfig from './useExerciseConfig'

/** Pratiques › Continuité : registre des exercices de reprise et de crise (SCM-01). */
export default function Exercises() {
  const config = useExerciseConfig()
  const [params] = useSearchParams()
  const [exportError, setExportError] = useState('')
  if (!config) return <Loading />
  // SCM-11 : l'export reprend les filtres du registre qui s'y appliquent (statut, type, périmètre).
  const filters = Object.fromEntries(['status', 'type', 'perimeter'].map(k => [k, params.get(k) ?? '']))
  const exportCsv = () => {
    setExportError('')
    return api.exercises.exportCsv(filters).catch(e => setExportError(e?.message || 'Export impossible.'))
  }
  return (
    <>
      <RecordList config={config} />
      {exportError && <Notice tone="error">{exportError}</Notice>}
      <p className="gap-above no-print">
        <button type="button" className="btn ghost small" onClick={exportCsv}>Exporter le registre (CSV)</button>
      </p>
    </>)
}
