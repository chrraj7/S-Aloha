import React from 'react'
import RecordList from '../../../core/components/RecordList'
import useAgreementConfig from './useAgreementConfig'
import Loading from '../../../core/components/Loading'

export default function Agreements() {
  const config = useAgreementConfig()
  return config ? <RecordList config={config} /> : <Loading page />
}
