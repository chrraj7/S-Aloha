import React, { Suspense, lazy, useEffect, useState } from 'react'
import { Routes, Route, Navigate, useLocation } from 'react-router-dom'
import { api, getUser, loginUrl, setUser } from './api'
import Layout from './core/components/Layout'
import Login from './core/pages/Login'
import Console from './core/pages/Console'
import FeatureGate from './core/components/FeatureGate'
import Loading from './core/components/Loading'

const Reporting = lazy(() => import('./core/pages/Reporting'))
const SearchIndexAdmin = lazy(() => import('./core/pages/SearchIndexAdmin'))
const Perimeters = lazy(() => import('./core/pages/admin/Perimeters'))
const PerimeterDetail = lazy(() => import('./core/pages/admin/PerimeterDetail'))
const Health = lazy(() => import('./core/pages/admin/Health'))
const PlatformSettings = lazy(() => import('./core/pages/admin/PlatformSettings'))
const Organisation = lazy(() => import('./core/pages/admin/Organisation'))
const OptionalFeatures = lazy(() => import('./core/pages/admin/OptionalFeatures'))
const Preferences = lazy(() => import('./core/pages/Preferences'))
const AccessTokensPage = lazy(() => import('./core/pages/Preferences').then(m => ({ default: m.AccessTokensPage })))
const Users = lazy(() => import('./core/pages/admin/Users'))
const AuditLog = lazy(() => import('./core/pages/admin/AuditLog'))
const Duplicates = lazy(() => import('./core/pages/admin/Duplicates'))
const Categories = lazy(() => import('./core/pages/settings/Categories'))
const Problems = lazy(() => import('./modules/problem-management/pages/Problems'))
const ProblemDetail = lazy(() => import('./modules/problem-management/pages/ProblemDetail'))
const Actions = lazy(() => import('./modules/problem-management/pages/Actions'))
const Incidents = lazy(() => import('./modules/incident-management/pages/Incidents'))
const IncidentDetail = lazy(() => import('./modules/incident-management/pages/IncidentDetail'))
const Requests = lazy(() => import('./modules/service-request-management/pages/Requests'))
const RequestCatalog = lazy(() => import('./modules/service-request-management/pages/RequestCatalog'))
const RequestDetail = lazy(() => import('./modules/service-request-management/pages/RequestDetail'))
const Changes = lazy(() => import('./modules/change-enablement/pages/Changes'))
const ChangeDetail = lazy(() => import('./modules/change-enablement/pages/ChangeDetail'))
const ChangeSchedule = lazy(() => import('./modules/change-enablement/pages/ChangeSchedule'))
const StandardChanges = lazy(() => import('./modules/change-enablement/pages/StandardChanges'))
const ConfigurationItems = lazy(() => import('./modules/service-configuration-management/pages/ConfigurationItems'))
const ConfigurationItemDetail = lazy(() => import('./modules/service-configuration-management/pages/ConfigurationItemDetail'))
const Inventory = lazy(() => import('./modules/service-configuration-management/pages/Inventory'))
const Cartography = lazy(() => import('./modules/service-configuration-management/pages/Cartography'))
const Resilience = lazy(() => import('./modules/service-configuration-management/pages/Resilience'))
const ReconstructionCapacity = lazy(() => import('./modules/service-continuity-management/pages/ReconstructionCapacity'))
const Exercises = lazy(() => import('./modules/service-continuity-management/pages/Exercises'))
const ExerciseDetail = lazy(() => import('./modules/service-continuity-management/pages/ExerciseDetail'))
const Programme = lazy(() => import('./modules/service-continuity-management/pages/Programme'))
const Preparation = lazy(() => import('./modules/service-continuity-management/pages/Preparation'))
const OfflineKit = lazy(() => import('./modules/service-continuity-management/pages/OfflineKit'))
const ExerciseReport = lazy(() => import('./modules/service-continuity-management/pages/ExerciseReport'))
const ContinuitySettings = lazy(() => import('./modules/service-continuity-management/pages/ContinuitySettings'))
const Staging = lazy(() => import('./modules/service-configuration-management/pages/Staging'))
const StagingAsset = lazy(() => import('./modules/service-configuration-management/pages/StagingAsset'))
const DiscoverySettings = lazy(() => import('./modules/service-configuration-management/pages/DiscoverySettings'))
const AssistedCmdb = lazy(() => import('./modules/service-configuration-management/pages/AssistedCmdb'))
const NamingConventions = lazy(() => import('./modules/service-configuration-management/pages/AssistedCmdb').then(m => ({ default: m.NamingConventions })))
const Services = lazy(() => import('./modules/service-level-management/pages/Services'))
const ServiceDetail = lazy(() => import('./modules/service-level-management/pages/ServiceDetail'))
const Agreements = lazy(() => import('./modules/service-level-management/pages/Agreements'))
const AgreementDetail = lazy(() => import('./modules/service-level-management/pages/AgreementDetail'))
const Articles = lazy(() => import('./modules/knowledge-management/pages/Articles'))
const ArticleDetail = lazy(() => import('./modules/knowledge-management/pages/ArticleDetail'))
const Improvements = lazy(() => import('./modules/continual-improvement/pages/Improvements'))
const ImprovementDetail = lazy(() => import('./modules/continual-improvement/pages/ImprovementDetail'))
const Projects = lazy(() => import('./modules/project-management/pages/Projects'))
const ProjectDetail = lazy(() => import('./modules/project-management/pages/ProjectDetail'))
const Portfolio = lazy(() => import('./modules/project-management/pages/Portfolio'))
const Assessments = lazy(() => import('./modules/compliance-assessment/pages/Assessments'))
const AssessmentDetail = lazy(() => import('./modules/compliance-assessment/pages/AssessmentDetail'))
const Declarations = lazy(() => import('./modules/regulatory-notifications/pages/Declarations'))
const DeclarationDetail = lazy(() => import('./modules/regulatory-notifications/pages/DeclarationDetail'))
const ReferentialSettings = lazy(() => import('./modules/compliance-assessment/pages/ReferentialSettings'))

/**
 * Pages réservées : l'utilisateur affiché, ou la session reprise par le cookie HttpOnly
 * (nouvel onglet, rechargement : S5) ; sans session valide, la connexion, qui ramène ensuite
 * à la page demandée (constat 83).
 */
function Private({ children }) {
  const [state, setState] = useState(getUser() ? 'ok' : 'checking')
  const here = useLocation()
  useEffect(() => {
    if (state !== 'checking') return
    api.me().then(user => { setUser(user); setState('ok') }).catch(() => setState('none'))
  }, [])
  if (state === 'checking') return <div className="app-checking"><Loading page /></div>
  return state === 'ok' ? children : <Navigate to={loginUrl(here.pathname + here.search + here.hash)} replace />
}

export default function App() {
  return (
    <Suspense fallback={<div className="app-checking"><Loading page /></div>}>
      <Routes>
      <Route path="/login" element={<Login />} />
      <Route path="/" element={<Private><Layout /></Private>}>
        {/* Pilotage — transverse à tous les processus */}
        <Route index element={<Console />} />
        <Route path="reports" element={<Reporting />} />
        <Route path="continuity/capacity" element={<ReconstructionCapacity />} />
        <Route path="continuity/exercises" element={<Exercises />} />
        <Route path="continuity/exercises/:id" element={<ExerciseDetail />} />
        <Route path="continuity/exercises/:id/report" element={<ExerciseReport />} />
        <Route path="continuity/programme" element={<Programme />} />
        <Route path="continuity/preparation" element={<Preparation />} />
        <Route path="continuity/offline-kit" element={<OfflineKit />} />
        {/* Administration */}
        <Route path="admin/search" element={<SearchIndexAdmin />} />
        <Route path="admin/perimeters" element={<Perimeters />} />
        <Route path="admin/perimeters/:id" element={<PerimeterDetail />} />
        <Route path="admin/users" element={<Users />} />
        <Route path="admin/health" element={<Health />} />
        <Route path="admin/organisation" element={<Organisation />} />
        <Route path="admin/platform" element={<PlatformSettings />} />
        <Route path="admin/features" element={<OptionalFeatures />} />
        <Route path="preferences" element={<Preferences />} />
        <Route path="preferences/tokens" element={<AccessTokensPage />} />
        <Route path="admin/audit" element={<AuditLog />} />
        <Route path="admin/duplicates" element={<Duplicates />} />
        {/* Pratique — Gestion des incidents */}
        <Route path="incidents" element={<Incidents />} />
        <Route path="incidents/:id" element={<IncidentDetail />} />
        {/* Pratique — Gestion des demandes de service */}
        <Route path="requests" element={<Requests />} />
        <Route path="requests/catalog" element={<RequestCatalog />} />
        <Route path="requests/:id" element={<RequestDetail />} />
        {/* Pratique — Gestion des problèmes */}
        <Route path="problems" element={<Problems />} />
        <Route path="problems/:id" element={<ProblemDetail />} />
        <Route path="actions" element={<Actions />} />
        {/* Pratique — Habilitation des changements */}
        <Route path="changes" element={<Changes />} />
        <Route path="changes/schedule" element={<ChangeSchedule />} />
        <Route path="changes/models" element={<StandardChanges />} />
        <Route path="changes/:id" element={<ChangeDetail />} />
        {/* Pratique — Gestion de la configuration des services */}
        <Route path="configuration" element={<ConfigurationItems />} />
        <Route path="configuration/inventory" element={<Inventory />} />
        <Route path="configuration/map" element={<Cartography />} />
        <Route path="configuration/resilience" element={<Resilience />} />
        <Route path="configuration/staging" element={<Staging />} />
        <Route path="configuration/staging/:id" element={<StagingAsset />} />
        <Route path="configuration/assisted" element={<FeatureGate feature="assisted-cmdb" title="CMDB assistée" name="La CMDB assistée"><AssistedCmdb /></FeatureGate>} />
        <Route path="configuration/:id" element={<ConfigurationItemDetail />} />
        {/* Pratique — Gestion des niveaux de service */}
        <Route path="services" element={<Services />} />
        <Route path="services/:id" element={<ServiceDetail />} />
        <Route path="agreements" element={<Agreements />} />
        <Route path="agreements/:id" element={<AgreementDetail />} />
        {/* Pratique — Gestion des connaissances */}
        <Route path="knowledge" element={<Articles />} />
        <Route path="knowledge/:id" element={<ArticleDetail />} />
        {/* Pratique — Amélioration continue */}
        <Route path="improvements" element={<Improvements />} />
        <Route path="improvements/:id" element={<ImprovementDetail />} />
        {/* Projets — la méthode active les composants (Scrum, Kanban, cycle en V, PRINCE2, hybride) */}
        <Route path="projects" element={<Projects />} />
        <Route path="projects/portfolio" element={<Portfolio />} />
        <Route path="projects/:id" element={<ProjectDetail />} />
        {/* Conformité — évaluations NIS 2 (au ReCyF) et déclarations réglementaires */}
        <Route path="assessments" element={<Assessments />} />
        <Route path="assessments/:id" element={<AssessmentDetail />} />
        <Route path="regulatory-notifications" element={<Declarations />} />
        <Route path="regulatory-notifications/:id" element={<DeclarationDetail />} />
        {/* Paramétrage */}
        <Route path="settings/categories" element={<Categories />} />
        <Route path="settings/naming" element={<FeatureGate feature="assisted-cmdb" title="Convention de nommage" name="La CMDB assistée, qui l’utilise,"><NamingConventions /></FeatureGate>} />
        <Route path="settings/discovery" element={<DiscoverySettings />} />
        <Route path="settings/nis2" element={<ReferentialSettings />} />
        <Route path="settings/continuity" element={<ContinuitySettings />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Suspense>
  )
}
