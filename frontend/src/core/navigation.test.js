import { describe, expect, it } from 'vitest'
import { REFERENCE, activeIn, creationsFor, destinations, fold, homeSpace, navTree } from './navigation'

const ALL = new Set(['assisted-ticket-triage', 'assisted-cmdb', 'mcp-server'])
const space = (tree, id) => tree.find((s) => s.id === id)
const at = (url) => {
  const u = new URL(url, 'http://tafarina.test')
  return { pathname: u.pathname, search: u.search, hash: u.hash }
}
const active = (tree, id, url) => {
  const a = activeIn(space(tree, id), at(url))
  return a && [a.entry.label, a.page?.label ?? null]
}

describe('NAV-01 : espaces du rail selon le rôle et les fonctionnalités', () => {
  it.each([
    ['User', ['pilotage', 'reconstruction', 'cartography', 'compliance', 'practices', 'projects', 'settings']],
    ['Manager', ['pilotage', 'reconstruction', 'cartography', 'compliance', 'practices', 'projects', 'settings']],
    ['Admin', ['pilotage', 'reconstruction', 'cartography', 'compliance', 'practices', 'projects', 'settings']],
  ])('sans fonctionnalité assistée, un %s n’a pas d’Assistance', (role, ids) => {
    expect(navTree(role, new Set()).map((s) => s.id)).toEqual(ids)
  })

  it('l’Assistance n’apparaît qu’avec une fonctionnalité activée, et ne montre que ses sections', () => {
    expect(space(navTree('User', new Set(['mcp-server'])), 'assistance').blocks.map((b) => b.label)).toEqual(['Serveur MCP'])
    const admin = space(navTree('Admin', ALL), 'assistance')
    expect(admin.blocks.map((b) => b.label)).toEqual(['Tri assisté des tickets', 'CMDB assistée', 'Serveur MCP'])
    // Un User ne voit que ce qui le concerne : déclarer un incident, ses jetons.
    const user = space(navTree('User', ALL), 'assistance')
    expect(user.blocks.flatMap((b) => b.entries.map((e) => e.label))).toEqual(['Déclarer un incident', 'Mes jetons d’accès'])
  })

  it('Réglages : Mon compte pour tous, Paramétrage pour les gestionnaires, Administration pour l’Admin', () => {
    const blocks = (role) => space(navTree(role, new Set()), 'settings').blocks.map((b) => b.label)
    expect(blocks('User')).toEqual(['Mon compte'])
    expect(blocks('Manager')).toEqual(['Mon compte', 'Paramétrage'])
    expect(blocks('Admin')).toEqual(['Mon compte', 'Paramétrage', 'Administration'])
    // Les jetons d'accès n'existent qu'avec le serveur MCP (OPT-04).
    const account = (features) => space(navTree('User', features), 'settings').blocks[0].entries.map((e) => e.label)
    expect(account(new Set())).toEqual(['Préférences'])
    expect(account(new Set(['mcp-server']))).toEqual(['Préférences', 'Jetons d’accès'])
  })

  it('libellés : Évaluations et Déclarations en Conformité, Amélioration continue dans les pratiques', () => {
    const tree = navTree('User', new Set())
    expect(space(tree, 'compliance').label).toBe('Conformité')
    expect(space(tree, 'compliance').blocks[0].entries.map((e) => e.label)).toEqual(['Évaluations', 'Déclarations'])
    expect(space(tree, 'practices').blocks[0].entries.map((e) => e.label)).toContain('Amélioration continue')
    expect(space(tree, 'practices').blocks[0].entries.map((e) => e.label)).not.toContain('Évaluations')
  })
})

describe('NAV-02 : une seule entrée active, d’après l’adresse ouverte', () => {
  const tree = navTree('Admin', ALL)

  it('le registre filtré a sa sous-entrée ; un autre filtre et une fiche restent au registre', () => {
    expect(active(tree, 'practices', '/problems?status=Erreur+connue')).toEqual(['Problèmes', 'Erreurs connues'])
    expect(active(tree, 'practices', '/problems?status=Nouveau')).toEqual(['Problèmes', 'Registre des problèmes'])
    expect(active(tree, 'practices', '/problems/12')).toEqual(['Problèmes', 'Registre des problèmes'])
    expect(active(tree, 'practices', '/actions')).toEqual(['Problèmes', 'Actions correctives'])
  })

  it('le portefeuille a sa sous-entrée dans l’espace Projets ; une fiche reste au registre (PRJ-35)', () => {
    expect(active(tree, 'projects', '/projects/portfolio')).toEqual(['Projets', 'Portefeuille'])
    expect(active(tree, 'projects', '/projects/12')).toEqual(['Projets', 'Registre des projets'])
    expect(active(tree, 'projects', '/projects')).toEqual(['Projets', 'Registre des projets'])
  })

  it('les vues prédéfinies des projets ont leur sous-entrée ; un autre statut reste au registre (lot 9)', () => {
    const pages = space(tree, 'projects').blocks[0].entries[0].pages.map((p) => p.label)
    expect(pages).toEqual(['Registre des projets', 'Mes projets', 'En cadrage', 'En cours', 'Portefeuille'])
    expect(active(tree, 'projects', '/projects?mine=1')).toEqual(['Projets', 'Mes projets'])
    expect(active(tree, 'projects', '/projects?status=Cadrage')).toEqual(['Projets', 'En cadrage'])
    expect(active(tree, 'projects', '/projects?status=En+cours')).toEqual(['Projets', 'En cours'])
    expect(active(tree, 'projects', '/projects?status=Suspendu')).toEqual(['Projets', 'Registre des projets'])
  })

  it('le préfixe le plus long l’emporte : une fiche d’actif reste sous le sas', () => {
    // Cartographie et Reconstruction sont à plat : la page est l'entrée, sans sous-entrée.
    expect(active(tree, 'cartography', '/configuration/staging/3')).toEqual(['Sas de staging', null])
    expect(active(tree, 'cartography', '/configuration/7')).toEqual(['Registre des CI', null])
    expect(active(tree, 'cartography', '/services/4')).toEqual(['Catalogue des services', null])
    expect(active(tree, 'reconstruction', '/configuration/resilience')).toEqual(['Ordre de reconstruction', null])
    expect(active(tree, 'reconstruction', '/continuity/exercises/9')).toEqual(['Exercices', null])
    expect(active(tree, 'practices', '/incidents/5')).toEqual(['Incidents', 'Registre des incidents'])
  })

  it('une adresse à filtre ou à ancre ne vaut que pour elle-même', () => {
    expect(active(tree, 'assistance', '/incidents?nouveau=1')).toEqual(['Déclarer un incident', null])
    expect(active(tree, 'assistance', '/incidents/5')).toBeNull()
    expect(active(tree, 'assistance', '/admin/features#assisted-cmdb')).toEqual(['Réglages et mesure', null])
    expect(activeIn(space(tree, 'assistance'), at('/admin/features#assisted-cmdb')).entry.href).toBe('/admin/features#assisted-cmdb')
    expect(active(tree, 'assistance', '/admin/features')).toBeNull()
  })

  it('la console ne couvre que « / » ; Préférences ne couvre pas ses jetons', () => {
    expect(active(tree, 'pilotage', '/')).toEqual(['Ma console', null])
    expect(active(tree, 'pilotage', '/incidents')).toBeNull()
    expect(active(tree, 'settings', '/preferences/tokens')).toEqual(['Jetons d’accès', null])
    expect(active(tree, 'settings', '/admin/perimeters/4')).toEqual(['Périmètres', null])
  })

  it('l’espace de rattachement suit la page, jamais l’Assistance (NAV-07)', () => {
    expect(homeSpace(tree, at('/configuration/assisted'))).toBe('cartography')
    expect(homeSpace(tree, at('/configuration/resilience'))).toBe('reconstruction')
    expect(homeSpace(tree, at('/services/4'))).toBe('cartography')
    expect(homeSpace(tree, at('/agreements'))).toBe('practices')
    expect(homeSpace(tree, at('/incidents/5'))).toBe('practices')
    expect(homeSpace(tree, at('/assessments/3'))).toBe('compliance')
    expect(homeSpace(tree, at('/projects/2'))).toBe('projects')
    expect(homeSpace(tree, at('/settings/naming'))).toBe('settings')
    expect(homeSpace(tree, at('/reports'))).toBe('pilotage')
    // Lien direct vers une page réservée : rangée quand même dans les Réglages.
    expect(homeSpace(navTree('User', new Set()), at('/admin/health'))).toBe('settings')
    expect(homeSpace(tree, at('/inconnue'))).toBe('pilotage')
  })
})

describe('NAV-03, NAV-05 : palette et créations', () => {
  it('chaque page une fois, avec son chemin ; l’Assistance ne double rien', () => {
    const list = destinations(navTree('Admin', ALL))
    const hrefs = list.map((d) => d.href)
    expect(new Set(hrefs).size).toBe(hrefs.length)
    expect(list.find((d) => d.href === '/configuration/staging').path).toBe('Cartographie')
    expect(list.find((d) => d.href === '/configuration/resilience').path).toBe('Reconstruction')
    expect(list.find((d) => d.href === '/agreements').path).toBe('Pratiques › Niveaux de service')
    expect(list.find((d) => d.href === '/admin/health').path).toBe('Réglages › Administration')
    expect(list.find((d) => d.href === '/settings/naming').path).toBe('Réglages › Paramétrage')
    // Les raccourcis propres à l'Assistance restent trouvables.
    expect(list.find((d) => d.href === '/incidents?nouveau=1').path).toBe('Assistance › Tri assisté des tickets')
  })

  it('les créations réservées suivent le rôle de gestionnaire', () => {
    expect(creationsFor('User', new Set()).map((c) => c.label)).not.toContain('Évaluation NIS 2')
    expect(creationsFor('Manager', new Set()).map((c) => c.label)).toContain('Évaluation NIS 2')
  })

  it('références et recherche sans accents', () => {
    expect(REFERENCE.test('INC-2026-0007')).toBe(true)
    expect(REFERENCE.test('ci-2026-0011')).toBe(true)
    expect(REFERENCE.test('INC-2026')).toBe(false)
    expect(fold('Réglages › Évaluations')).toBe('reglages › evaluations')
  })
})

describe('F15, étape 3b (constat 15) : vues prédéfinies du registre des incidents', () => {
  const tree = navTree('User', new Set())
  it('le panneau propose mes incidents, non pris en charge, SLA en risque et majeurs', () => {
    const incidents = space(tree, 'practices').blocks.flatMap((b) => b.entries).find((e) => e.label === 'Incidents')
    expect(incidents.pages.map((p) => [p.label, p.href])).toEqual(expect.arrayContaining([
      ['Mes incidents', '/incidents?mine=1'], ['Non pris en charge', '/incidents?status=Nouveau'],
      ['SLA en risque', '/incidents?sla=risque'], ['Majeurs', '/incidents?major=1'],
    ]))
  })
  it('chaque vue est l’entrée active de son adresse ; une fiche revient au registre', () => {
    expect(active(tree, 'practices', '/incidents?sla=risque')).toEqual(['Incidents', 'SLA en risque'])
    expect(active(tree, 'practices', '/incidents?major=1')).toEqual(['Incidents', 'Majeurs'])
    expect(active(tree, 'practices', '/incidents/5')).toEqual(['Incidents', 'Registre des incidents'])
  })
})

describe('Espaces à plat : Reconstruction et Cartographie', () => {
  const tree = navTree('Admin', new Set(['assisted-cmdb']))
  const entries = (id) => tree.find((s) => s.id === id).blocks.flatMap((b) => b.entries)

  it('chaque page est une entrée, dans l’ordre du menu, sans sous-entrée', () => {
    expect(entries('reconstruction').map((e) => e.label)).toEqual(['Ordre de reconstruction', 'Exercices', 'Programme annuel', 'Préparation', 'Dossier hors ligne'])
    expect(entries('cartography').map((e) => e.label)).toEqual(['Cartographie', 'Catalogue des services', 'Registre des CI', 'Inventaire', 'Sas de staging', 'CMDB assistée'])
    for (const e of [...entries('reconstruction'), ...entries('cartography')]) expect(e.pages).toBeUndefined()
  })

  it('aucune icône ne sert deux fois dans un espace, et chaque entrée a sa description', () => {
    for (const id of ['reconstruction', 'cartography']) {
      const icons = entries(id).map((e) => e.icon)
      expect(new Set(icons).size).toBe(icons.length)
      for (const e of entries(id)) expect(e.description).toBeTruthy()
    }
  })

  it('un simple utilisateur ne voit ni le sas ni la CMDB assistée dans la Cartographie', () => {
    const user = navTree('User', new Set(['assisted-cmdb'])).find((s) => s.id === 'cartography').blocks[0].entries.map((e) => e.label)
    expect(user).toEqual(['Cartographie', 'Catalogue des services', 'Registre des CI', 'Inventaire'])
  })
})
