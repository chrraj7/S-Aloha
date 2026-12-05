import React from 'react'
import RecordList from '../../../core/components/RecordList'
import useChangeConfig from '../useChangeConfig'
import Loading from '../../../core/components/Loading'

export default function Changes() {
  const config = useChangeConfig()
  return config ? <RecordList config={config} /> : <Loading page />
}
