import React from 'react'
import RecordList from '../../../core/components/RecordList'
import Loading from '../../../core/components/Loading'
import useExerciseConfig from './useExerciseConfig'

/** Pratiques › Continuité : registre des exercices de reprise et de crise (SCM-01). */
export default function Exercises() {
  const config = useExerciseConfig()
  return config ? <RecordList config={config} /> : <Loading />
}
