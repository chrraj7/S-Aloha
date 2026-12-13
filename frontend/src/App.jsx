import React, { useEffect, useState } from 'react'
import { Routes, Route, Navigate, useLocation } from 'react-router-dom'
import { api, getUser, loginUrl, setUser } from './api'
import Layout from './core/components/Layout'
import Login from './core/pages/Login'
import Console from './core/pages/Console'
import Reporting from './core/pages/Reporting'
import SearchIndexAdmin from './core/pages/SearchIndexAdmin'
import Perimeters from './core/pages/admin/Perimeters'
import PerimeterDetail from './core/pages/admin/PerimeterDetail'
import Health from './core/pages/admin/Health'
import PlatformSettings from './core/pages/admin/PlatformSettings'
import Organisation from './core/pages/admin/Organisation'
import OptionalFeatures from './core/pages/admin/OptionalFeatures'
import Preferences, { AccessTokensPage } from './core/pages/Preferences'
import Users from './core/pages/admin/Users'
import AuditLog from './core/pages/admin/AuditLog'
import Duplicates from './core/pages/admin/Duplicates'
import Categories from './core/pages/settings/Categories'
import Problems from './modules/problem-management/pages/Problems'
import ProblemDetail from './modules/problem-management/pages/ProblemDetail'
import Actions from './modules/problem-management/pages/Actions'
import Incidents from './modules/incident-management/pages/Incidents'
import IncidentDetail from './modules/incident-management/pages/IncidentDetail'
import Requests from './modules/service-request-management/pages/Requests'
import RequestCatalog from './modules/service-request-management/pages/RequestCatalog'
import RequestDetail from './modules/service-request-management/pages/RequestDetail'
import Changes from './modules/change-enablement/pages/Changes'
import ChangeDetail from './modules/change-enablement/pages/ChangeDetail'
import ChangeSchedule from './modules/change-enablement/pages/ChangeSchedule'
import StandardChanges from './modules/change-enablement/pages/StandardChanges'
import ConfigurationItems from './modules/service-configuration-management/pages/ConfigurationItems'
import ConfigurationItemDetail from './modules/service-configuration-management/pages/ConfigurationItemDetail'
import Inventory from './modules/service-configuration-management/pages/Inventory'
import Cartography from './modules/service-configuration-management/pages/Cartography'
import Resilience from './modules/service-configuration-management/pages/Resilience'
import Staging from './modules/service-configuration-management/pages/Staging'
import StagingAsset from './modules/service-configuration-management/pages/StagingAsset'
import DiscoverySettings from './modules/service-configuration-management/pages/DiscoverySettings'
import AssistedCmdb, { NamingConventions } from './modules/service-configuration-management/pages/AssistedCmdb'
import FeatureGate from './core/components/FeatureGate'
import Services from './modules/service-level-management/pages/Services'
import ServiceDetail from './modules/service-level-management/pages/ServiceDetail'
import Agreements from './modules/service-level-management/pages/Agreements'
import AgreementDetail from './modules/service-level-management/pages/AgreementDetail'
import Articles from './modules/knowledge-management/pages/Articles'
import ArticleDetail from './modules/knowledge-management/pages/ArticleDetail'
import Improvements from './modules/continual-improvement/pages/Improvements'
import ImprovementDetail from './modules/continual-improvement/pages/ImprovementDetail'
import Projects from './modules/project-management/pages/Projects'
import ProjectDetail from './modules/project-management/pages/ProjectDetail'
import Portfolio from './modules/project-management/pages/Portfolio'
import Assessments from './modules/compliance-assessment/pages/Assessments'
import AssessmentDetail from './modules/compliance-assessment/pages/AssessmentDetail'
import Declarations from './modules/regulatory-notifications/pages/Declarations'
import DeclarationDetail from './modules/regulatory-notifications/pages/DeclarationDetail'
import ReferentialSettings from './modules/compliance-assessment/pages/ReferentialSettings'
import Loading from './core/components/Loading'

/**
 * Restricted pages: the displayed user, or the session taken back from the HttpOnly cookie (new tab, reload: S5);
 * without a valid session, the sign-in page, which then brings back to the requested page (finding 83).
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
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route path="/" element={<Private><Layout /></Private>}>
        {/* Steering — across all the practices */}
        <Route index element={<Console />} />
        <Route path="reports" element={<Reporting />} />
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
        {/* Practice — Incident management */}
        <Route path="incidents" element={<Incidents />} />
        <Route path="incidents/:id" element={<IncidentDetail />} />
        {/* Practice — Service request management */}
        <Route path="requests" element={<Requests />} />
        <Route path="requests/catalog" element={<RequestCatalog />} />
        <Route path="requests/:id" element={<RequestDetail />} />
        {/* Practice — Problem management */}
        <Route path="problems" element={<Problems />} />
        <Route path="problems/:id" element={<ProblemDetail />} />
        <Route path="actions" element={<Actions />} />
        {/* Practice — Change enablement */}
        <Route path="changes" element={<Changes />} />
        <Route path="changes/schedule" element={<ChangeSchedule />} />
        <Route path="changes/models" element={<StandardChanges />} />
        <Route path="changes/:id" element={<ChangeDetail />} />
        {/* Practice — Service configuration management */}
        <Route path="configuration" element={<ConfigurationItems />} />
        <Route path="configuration/inventory" element={<Inventory />} />
        <Route path="configuration/map" element={<Cartography />} />
        <Route path="configuration/resilience" element={<Resilience />} />
        <Route path="configuration/staging" element={<Staging />} />
        <Route path="configuration/staging/:id" element={<StagingAsset />} />
        <Route path="configuration/assisted" element={<FeatureGate feature="assisted-cmdb" title="Assisted CMDB" name="The Assisted CMDB"><AssistedCmdb /></FeatureGate>} />
        <Route path="configuration/:id" element={<ConfigurationItemDetail />} />
        {/* Practice — Service level management */}
        <Route path="services" element={<Services />} />
        <Route path="services/:id" element={<ServiceDetail />} />
        <Route path="agreements" element={<Agreements />} />
        <Route path="agreements/:id" element={<AgreementDetail />} />
        {/* Practice — Knowledge management */}
        <Route path="knowledge" element={<Articles />} />
        <Route path="knowledge/:id" element={<ArticleDetail />} />
        {/* Practice — Continual improvement */}
        <Route path="improvements" element={<Improvements />} />
        <Route path="improvements/:id" element={<ImprovementDetail />} />
        {/* Projects — the method enables the components (Scrum, Kanban, V-model, PRINCE2, hybrid) */}
        <Route path="projects" element={<Projects />} />
        <Route path="projects/portfolio" element={<Portfolio />} />
        <Route path="projects/:id" element={<ProjectDetail />} />
        {/* Compliance — NIS 2 assessments (against ReCyF) and regulatory notifications */}
        <Route path="assessments" element={<Assessments />} />
        <Route path="assessments/:id" element={<AssessmentDetail />} />
        <Route path="regulatory-notifications" element={<Declarations />} />
        <Route path="regulatory-notifications/:id" element={<DeclarationDetail />} />
        {/* Settings */}
        <Route path="settings/categories" element={<Categories />} />
        <Route path="settings/naming" element={<FeatureGate feature="assisted-cmdb" title="Naming convention" name="The Assisted CMDB, which uses it,"><NamingConventions /></FeatureGate>} />
        <Route path="settings/discovery" element={<DiscoverySettings />} />
        <Route path="settings/nis2" element={<ReferentialSettings />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  )
}
