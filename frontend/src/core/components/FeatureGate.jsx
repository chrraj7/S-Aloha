import React from 'react'
import { Link } from 'react-router-dom'
import { getUser } from '../../api'
import { featuresKnown, useFeatures } from '../features'
import Loading from './Loading'

/**
 * Page of an optional feature (OPT-04): without it, the menu does not show it, but a kept address or a link still leads
 * there. Switched off, the page says why and where to enable it, instead of calling an API that answers 404.
 * `title`: title of the page; `name`: the feature, subject of the sentence.
 */
export default function FeatureGate({ feature, title, name, children }) {
  const features = useFeatures()
  if (features.has(feature)) return children
  if (!featuresKnown()) return <Loading />
  const admin = getUser()?.role === 'Admin'
  return (
    <>
      <h1 className="page-title">{title}</h1>
      <p className="page-sub" role="status">
        {name} is not switched on.{' '}
        {admin
          ? <>You can switch it on in <Link to={'/admin/features#' + feature}>Administration › Optional features</Link>.</>
          : <>The Admin switches it on in Administration › Optional features.</>}
      </p>
    </>
  )
}
