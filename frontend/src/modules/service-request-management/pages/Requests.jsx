import React from 'react'
import RecordList from '../../../core/components/RecordList'
import useRequestConfig from '../useRequestConfig'
import Loading from '../../../core/components/Loading'

export default function Requests() {
  const config = useRequestConfig()
  return config ? <RecordList config={config} /> : <Loading page />
}
