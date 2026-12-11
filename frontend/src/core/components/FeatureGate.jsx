import React from 'react'
import { Link } from 'react-router-dom'
import { getUser } from '../../api'
import { featuresKnown, useFeatures } from '../features'
import Loading from './Loading'

/**
 * Page d'une fonctionnalité optionnelle (OPT-04) : sans elle, le menu ne la montre pas, mais une adresse
 * gardée ou un lien y mène encore. Coupée, la page dit pourquoi et où l'activer, au lieu d'appeler une API
 * qui répond 404. `title` : titre de la page ; `name` : la fonctionnalité, sujet de la phrase.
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
        {name} n’est pas activée.{' '}
        {admin
          ? <>Vous pouvez l’activer dans <Link to={'/admin/features#' + feature}>Administration › Fonctionnalités optionnelles</Link>.</>
          : <>L’Admin l’active dans Administration › Fonctionnalités optionnelles.</>}
      </p>
    </>
  )
}
