import React from 'react'
import { createRoot } from 'react-dom/client'
import { BrowserRouter } from 'react-router-dom'
import App from './App'
import ErrorBoundary from './core/components/ErrorBoundary'
import { printInLightTheme } from './core/printTheme'
import { loadOrganisation } from './core/organisation'
import './styles.css'

printInLightTheme()

// ORG-13 : le fuseau de l'organisation avant le premier affichage ; sans réponse, celui du poste.
loadOrganisation().finally(() => createRoot(document.getElementById('root')).render(
  <ErrorBoundary level="app"><BrowserRouter><App /></BrowserRouter></ErrorBoundary>
))
