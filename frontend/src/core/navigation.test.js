import { describe, expect, it } from 'vitest'
import { REFERENCE, activeIn, creationsFor, destinations, fold, homeSpace, navTree } from './navigation'

const ALL = new Set(['assisted-ticket-triage', 'assisted-cmdb', 'mcp-server'])
const space = (tree, id) => tree.find((s) => s.id === id)
const at = (url) => {
  const u = new URL(url, 'http://s-aloha.test')
  return { pathname: u.pathname, search: u.search, hash: u.hash }
}
const active = (tree, id, url) => {
  const a = activeIn(space(tree, id), at(url))
  return a && [a.entry.label, a.page?.label ?? null]
}

describe('NAV-01 : espaces du rail selon le rôle et les fonctionnalités', () => {
  it.each([
    ['User', ['pilotage', 'practices', 'projects', 'compliance', 'settings']],
    ['Manager', ['pilotage', 'practices', 'projects', 'compliance', 'settings']],
    ['Admin', ['pilotage', 'practices', 'projects', 'compliance', 'settings']],
  ])('sans fonctionnalité assistée, un %s n’a pas d’Assistance', (role, ids) => {
    expect(navTree(role, new Set()).map((s) => s.id)).toEqual(ids)
  })

  it('l’Assistance n’apparaît qu’avec une fonctionnalité activée, et ne montre que ses sections', () => {
    expect(space(navTree('User', new Set(['mcp-server'])), 'assistance').blocks.map((b) => b.label)).toEqual(['MCP server'])
    const admin = space(navTree('Admin', ALL), 'assistance')
    expect(admin.blocks.map((b) => b.label)).toEqual(['Assisted ticket triage', 'Assisted CMDB', 'MCP server'])
    // Un User ne voit que ce qui le concerne : déclarer un incident, ses jetons.
    const user = space(navTree('User', ALL), 'assistance')
    expect(user.blocks.flatMap((b) => b.entries.map((e) => e.label))).toEqual(['Report an incident', 'My access tokens'])
  })

  it('Réglages : Mon compte pour tous, Paramétrage pour les gestionnaires, Administration pour l’Admin', () => {
    const blocks = (role) => space(navTree(role, new Set()), 'settings').blocks.map((b) => b.label)
    expect(blocks('User')).toEqual(['My account'])
    expect(blocks('Manager')).toEqual(['My account', 'Settings'])
    expect(blocks('Admin')).toEqual(['My account', 'Settings', 'Administration'])
    // Les jetons d'accès n'existent qu'avec le serveur MCP (OPT-04).
    const account = (features) => space(navTree('User', features), 'settings').blocks[0].entries.map((e) => e.label)
    expect(account(new Set())).toEqual(['Preferences'])
    expect(account(new Set(['mcp-server']))).toEqual(['Preferences', 'Access tokens'])
  })

  it('libellés : Évaluations et Déclarations en Conformité, Amélioration continue dans les pratiques', () => {
    const tree = navTree('User', new Set())
    expect(space(tree, 'compliance').label).toBe('Compliance')
    expect(space(tree, 'compliance').blocks[0].entries.map((e) => e.label)).toEqual(['Assessments', 'Notifications'])
    expect(space(tree, 'practices').blocks[0].entries.map((e) => e.label)).toContain('Continual improvement')
    expect(space(tree, 'practices').blocks[0].entries.map((e) => e.label)).not.toContain('Assessments')
  })
})

describe('NAV-02 : une seule entrée active, d’après l’adresse ouverte', () => {
  const tree = navTree('Admin', ALL)

  it('le registre filtré a sa sous-entrée ; un autre filtre et une fiche restent au registre', () => {
    expect(active(tree, 'practices', '/problems?status=Known+error')).toEqual(['Problems', 'Known errors'])
    expect(active(tree, 'practices', '/problems?status=New')).toEqual(['Problems', 'Problem register'])
    expect(active(tree, 'practices', '/problems/12')).toEqual(['Problems', 'Problem register'])
    expect(active(tree, 'practices', '/actions')).toEqual(['Problems', 'Corrective actions'])
  })

  it('le portefeuille a sa sous-entrée dans l’espace Projets ; une fiche reste au registre (PRJ-35)', () => {
    expect(active(tree, 'projects', '/projects/portfolio')).toEqual(['Projects', 'Portfolio'])
    expect(active(tree, 'projects', '/projects/12')).toEqual(['Projects', 'Project register'])
    expect(active(tree, 'projects', '/projects')).toEqual(['Projects', 'Project register'])
  })

  it('les vues prédéfinies des projets ont leur sous-entrée ; un autre statut reste au registre (lot 9)', () => {
    const pages = space(tree, 'projects').blocks[0].entries[0].pages.map((p) => p.label)
    expect(pages).toEqual(['Project register', 'My projects', 'Scoping', 'In progress', 'Portfolio'])
    expect(active(tree, 'projects', '/projects?mine=1')).toEqual(['Projects', 'My projects'])
    expect(active(tree, 'projects', '/projects?status=Scoping')).toEqual(['Projects', 'Scoping'])
    expect(active(tree, 'projects', '/projects?status=In+progress')).toEqual(['Projects', 'In progress'])
    expect(active(tree, 'projects', '/projects?status=Suspended')).toEqual(['Projects', 'Project register'])
  })

  it('le préfixe le plus long l’emporte : une fiche d’actif reste sous le sas', () => {
    expect(active(tree, 'practices', '/configuration/staging/3')).toEqual(['Configuration', 'Staging area'])
    expect(active(tree, 'practices', '/configuration/7')).toEqual(['Configuration', 'CI register'])
    expect(active(tree, 'practices', '/incidents/5')).toEqual(['Incidents', 'Incident register'])
  })

  it('une adresse à filtre ou à ancre ne vaut que pour elle-même', () => {
    expect(active(tree, 'assistance', '/incidents?new=1')).toEqual(['Report an incident', null])
    expect(active(tree, 'assistance', '/incidents/5')).toBeNull()
    expect(active(tree, 'assistance', '/admin/features#assisted-cmdb')).toEqual(['Settings and measurement', null])
    expect(activeIn(space(tree, 'assistance'), at('/admin/features#assisted-cmdb')).entry.href).toBe('/admin/features#assisted-cmdb')
    expect(active(tree, 'assistance', '/admin/features')).toBeNull()
  })

  it('la console ne couvre que « / » ; Préférences ne couvre pas ses jetons', () => {
    expect(active(tree, 'pilotage', '/')).toEqual(['Ma console', null])
    expect(active(tree, 'pilotage', '/incidents')).toBeNull()
    expect(active(tree, 'settings', '/preferences/tokens')).toEqual(['Access tokens', null])
    expect(active(tree, 'settings', '/admin/perimeters/4')).toEqual(['Perimeters', null])
  })

  it('l’espace de rattachement suit la page, jamais l’Assistance (NAV-07)', () => {
    expect(homeSpace(tree, at('/configuration/assisted'))).toBe('practices')
    expect(homeSpace(tree, at('/assessments/3'))).toBe('compliance')
    expect(homeSpace(tree, at('/projects/2'))).toBe('projects')
    expect(homeSpace(tree, at('/settings/naming'))).toBe('settings')
    expect(homeSpace(tree, at('/reports'))).toBe('pilotage')
    // Lien direct vers une page réservée : rangée quand même dans les Réglages.
    expect(homeSpace(navTree('User', new Set()), at('/admin/health'))).toBe('settings')
    expect(homeSpace(tree, at('/unknown'))).toBe('pilotage')
  })
})

describe('NAV-03, NAV-05 : palette et créations', () => {
  it('chaque page une fois, avec son chemin ; l’Assistance ne double rien', () => {
    const list = destinations(navTree('Admin', ALL))
    const hrefs = list.map((d) => d.href)
    expect(new Set(hrefs).size).toBe(hrefs.length)
    expect(list.find((d) => d.href === '/configuration/staging').path).toBe('Practices › Configuration')
    expect(list.find((d) => d.href === '/admin/health').path).toBe('Settings › Administration')
    expect(list.find((d) => d.href === '/settings/naming').path).toBe('Settings › Settings')
    // Les raccourcis propres à l'Assistance restent trouvables.
    expect(list.find((d) => d.href === '/incidents?new=1').path).toBe('Assistance › Assisted ticket triage')
  })

  it('les créations réservées suivent le rôle de gestionnaire', () => {
    expect(creationsFor('User', new Set()).map((c) => c.label)).not.toContain('NIS 2 assessment')
    expect(creationsFor('Manager', new Set()).map((c) => c.label)).toContain('NIS 2 assessment')
  })

  it('références et recherche sans accents', () => {
    expect(REFERENCE.test('INC-2026-0007')).toBe(true)
    expect(REFERENCE.test('ci-2026-0011')).toBe(true)
    expect(REFERENCE.test('INC-2026')).toBe(false)
    expect(fold('Settings › Assessments')).toBe('settings › assessments')
  })
})

describe('F15, étape 3b (constat 15) : vues prédéfinies du registre des incidents', () => {
  const tree = navTree('User', new Set())
  it('le panneau propose mes incidents, non pris en charge, SLA at risk et majeurs', () => {
    const incidents = space(tree, 'practices').blocks.flatMap((b) => b.entries).find((e) => e.label === 'Incidents')
    expect(incidents.pages.map((p) => [p.label, p.href])).toEqual(expect.arrayContaining([
      ['Mes incidents', '/incidents?mine=1'], ['Not taken on', '/incidents?status=New'],
      ['SLA at risk', '/incidents?sla=at-risk'], ['Major', '/incidents?major=1'],
    ]))
  })
  it('chaque vue est l’entrée active de son adresse ; une fiche revient au registre', () => {
    expect(active(tree, 'practices', '/incidents?sla=at-risk')).toEqual(['Incidents', 'SLA at risk'])
    expect(active(tree, 'practices', '/incidents?major=1')).toEqual(['Incidents', 'Major'])
    expect(active(tree, 'practices', '/incidents/5')).toEqual(['Incidents', 'Incident register'])
  })
})
