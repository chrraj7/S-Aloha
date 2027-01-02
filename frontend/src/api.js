import { endSession } from './core/sessionEnd'

const API = '/api'

// S5 (ADR-0018) : le jeton de session vit dans un cookie HttpOnly posé par l'API, illisible
// par les scripts de la page ; le navigateur ne garde ici que l'utilisateur affiché (non secret).
export function getUser() {
  const raw = sessionStorage.getItem('user')
  return raw ? JSON.parse(raw) : null
}
export function setUser(user) { sessionStorage.setItem('user', JSON.stringify(user)) }
export function clearSession() { sessionStorage.clear(); endSession() }

/**
 * Constat 83 de l'audit du 2026-11-30 : après la connexion, retour à la page demandée. Seul un
 * chemin interne est suivi (« /incidents/12 »), jamais une autre origine (« //exemple »,
 * « https:… ») ni la connexion elle-même ; sinon la console.
 */
export function safeNext(next) {
  if (typeof next !== 'string' || !next.startsWith('/') || next.startsWith('//') || next.startsWith('/\\')) return '/'
  return next === '/login' || next.startsWith('/login?') || next.startsWith('/login#') ? '/' : next
}
export const loginUrl = here => (safeNext(here) === '/' ? '/login' : '/login?next=' + encodeURIComponent(here))

// #933 : version de chaque fiche lue (en-tête ETag de l'API), renvoyée en If-Match avec sa modification : si un autre
// l'a modifiée entre-temps, l'API refuse (409) au lieu d'effacer sa modification. Une écriture par une route de la fiche
// (action, approbation, requalification…) change sa version sans la rendre : elle l'oublie, jusqu'à la relecture.
const versions = new Map()
const remember = (key, res) => {
  const tag = res.headers?.get?.('ETag')
  if (tag) versions.set(key, tag)
  else versions.delete(key)
  return res.json()
}
const ifMatch = key => (versions.has(key) ? { 'If-Match': versions.get(key) } : {})

async function request(path, options = {}) {
  const res = await fetch(API + path, {
    ...options,
    credentials: 'same-origin',
    headers: {
      // Un formulaire de fichier (pièce jointe, SOC-25) laisse le navigateur poser son type multipart.
      ...(options.body instanceof FormData ? {} : { 'Content-Type': 'application/json' }),
      // Protection CSRF : exigé par l'API sur toute modification authentifiée par le cookie.
      'X-Tafarina': '1',
      ...options.headers
    }
  })
  // Session expirée (sauf à la connexion et à la reprise de session, qui gèrent leur 401).
  if (res.status === 401 && !options.quiet) {
    clearSession()
    window.location.href = loginUrl(window.location.pathname + window.location.search + window.location.hash)
    throw new Error('Session expirée')
  }
  if (!res.ok) {
    const body = await res.json().catch(() => ({}))
    if (res.status === 413 && !body.message) throw new Error('Fichier trop volumineux pour le serveur (413) : vérifier la taille admise par le proxy.')
    // Un refus d'accès ou une adresse inconnue sans message de l'API : le dire, pas « une erreur ».
    if (res.status === 403 && !body.message) throw Object.assign(new Error('Accès réservé : votre rôle ne permet pas d’ouvrir cette page ou de faire cette action.'), { body })
    if (res.status === 404 && !body.message) throw Object.assign(new Error('Introuvable : cette fiche ou cette page n’existe pas, ou plus.'), { body })
    // Le corps reste joint à l'erreur : un rapport détaillé (import CSV, CFG-30) s'y lit.
    throw Object.assign(new Error(body.message || 'Une erreur est survenue (' + res.status + ')'), { body })
  }
  const record = /^(.*\/\d+)\/./.exec(path.split('?')[0])?.[1]
  if (record && (options.method ?? 'GET') !== 'GET') versions.delete(record)
  if (options.raw) return res
  return res.status === 204 ? null : res.json()
}

/** Téléchargement d'un fichier servi par l'API (export CSV), sous le nom qu'elle propose. */
async function download(path, opts = {}) {
  const res = await request(path, { ...opts, raw: true })
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)/i.exec(res.headers.get('Content-Disposition') ?? '')?.[1] ?? 'export.csv'
  const a = document.createElement('a')
  a.href = URL.createObjectURL(await res.blob())
  a.download = decodeURIComponent(name)
  a.click()
  URL.revokeObjectURL(a.href)
}

/** Client CRUD d'un processus servi par le RecordController commun de l'API. */
/** Transition forcée par un Admin (SOC-05) : motif transmis à l'API, tracé au journal. */
/** Paramètres d'adresse : les valeurs vides ne sont pas envoyées. */
const query = (values) => {
  const p = new URLSearchParams(Object.entries(values).filter(([, v]) => v !== '' && v != null))
  return p.size ? '?' + p : ''
}

const forced = (opts) => (opts?.force ? `?force=true&reason=${encodeURIComponent(opts.reason ?? '')}` : '')

const records = (path) => ({
  list: (params = {}) => request(path + '?' + new URLSearchParams(params)),
  // F15, constat 12 : une page du registre et le total (en-tête X-Total-Count).
  page: (params = {}) => request(path + '?' + new URLSearchParams(params), { raw: true })
    .then(async res => ({ items: await res.json(), total: Number(res.headers.get('X-Total-Count') ?? 0) })),
  get: (id) => request(`${path}/${id}`, { raw: true }).then(res => remember(`${path}/${id}`, res)),
  // `opts.headers` : en-têtes propres à la création (suggestions appliquées à la saisie, TRI-09).
  create: (dto, opts = {}) => request(path, { method: 'POST', body: JSON.stringify(dto), headers: opts.headers }),
  update: (id, dto, opts) => request(`${path}/${id}${forced(opts)}`, { method: 'PUT', body: JSON.stringify(dto), headers: ifMatch(`${path}/${id}`), raw: true })
    .then(res => remember(`${path}/${id}`, res)),
  remove: (id) => request(`${path}/${id}`, { method: 'DELETE' }),
  // SOC-14 : ce que la suppression emporterait (Admin).
  deletion: (id) => request(`${path}/${id}/deletion`),
  transitions: () => request(`${path}/transitions`),
  // OPT-15 : propositions ouvertes des fonctionnalités optionnelles ; accepter passe par la modification,
  // avec l'en-tête X-Tafarina-Proposal (acceptée si la valeur retenue est la proposée, corrigée sinon).
  proposals: (id) => request(`${path}/${id}/proposals`),
  applyProposal: (id, proposal, dto) => request(`${path}/${id}`, { method: 'PUT', body: JSON.stringify(dto), headers: { 'X-Tafarina-Proposal': String(proposal), ...ifMatch(`${path}/${id}`) }, raw: true })
    .then(res => remember(`${path}/${id}`, res)),
  rejectProposal: (id, proposal) => request(`${path}/${id}/proposals/${proposal}/reject`, { method: 'POST' })
})

export const api = {
  audit: {
    page: (type, id, { page = 1, size = 100, origin = '' } = {}) =>
      request('/audit?' + new URLSearchParams({ type, id, page, size, ...(origin && { origin }) }), { raw: true })
      .then(async res => ({ items: await res.json(), total: Number(res.headers.get('X-Total-Count') ?? 0) })),
    origins: (type, id) => request(`/audit/origins?type=${type}&id=${id}`),
  },
  // ORG-07 : lecture publique (le fuseau, à l'étape 1a) ; ORG-16 : calendrier ouvré proposé à un nouveau service.
  organisation: {
    get: () => request('/organisation', { quiet: true }),
    calendar: () => request('/organisation/calendar')
  },
  // OPT-04 : clés des fonctionnalités optionnelles activées.
  features: () => request('/features'),
  // TRI-02 : suggestions du tri assisté à la saisie d'un incident.
  triage: { suggest: draft => request('/triage/suggest', { method: 'POST', body: JSON.stringify(draft) }) },
  // RED-02 à RED-09 : rédaction assistée — tâches proposées, demandes de brouillon, acceptation d'un brouillon d'article
  // (la revue s'accepte par la modification du problème, applyProposal).
  assistedDrafting: {
    settings: () => request('/assisted-drafting/settings'),
    request: (task, targetType, targetId) => request('/assisted-drafting/requests', { method: 'POST', body: JSON.stringify({ task, targetType, targetId }) }),
    get: id => request(`/assisted-drafting/requests/${id}`),
    list: (targetType, targetId) => request(`/assisted-drafting/requests?targetType=${targetType}&targetId=${targetId}`),
    acceptArticle: (proposal, draft) => request(`/assisted-drafting/proposals/${proposal}/article`, { method: 'POST', body: JSON.stringify(draft) }),
  },
  // CMA-01, CMA-03, CMA-04 : CMDB assistée — analyses, file des propositions, convention de nommage.
  assistedCmdb: {
    analyses: (perimeter) => request('/assisted-cmdb/analyses' + (perimeter ? `?perimeter=${perimeter}` : '')),
    launch: (dto) => request('/assisted-cmdb/analyses', { method: 'POST', body: JSON.stringify(dto) }),
    proposals: (params = {}) => request('/assisted-cmdb/proposals?' + new URLSearchParams(params)),
    // CMA-05 : fusion décidée, en gardant l'un des deux CI de la proposition.
    merge: (id, keepId) => request(`/assisted-cmdb/proposals/${id}/merge`, { method: 'POST', body: JSON.stringify({ keepId }) }),
    // CMA-02 : relation acceptée, au besoin avec un autre type.
    relate: (id, type) => request(`/assisted-cmdb/proposals/${id}/relate`, { method: 'POST', body: JSON.stringify({ type }) }),
    // CMA-12 : tâches proposées, CI au plus par analyse, aide au sas, réglés par l'Admin.
    settings: () => request('/assisted-cmdb/settings'),
    naming: () => request('/assisted-cmdb/naming'),
    saveNaming: (ciType, dto) => request(`/assisted-cmdb/naming/${encodeURIComponent(ciType)}`, { method: 'PUT', body: JSON.stringify(dto) })
  },
  // Administration (ADM, Admin) : santé, journal d'audit global.
  // SOC-25 : pièces jointes d'un enregistrement (le téléchargement est un simple lien).
  attachments: {
    list: (type, id) => request(`/attachments?type=${type}&id=${id}`),
    upload: (type, id, file) => {
      const form = new FormData()
      form.append('type', type); form.append('id', String(id)); form.append('file', file)
      return request('/attachments', { method: 'POST', body: form })
    },
    remove: (id) => request(`/attachments/${id}`, { method: 'DELETE' }),
    contentUrl: (id) => `${API}/attachments/${id}/content`
  },
  // SOC-22 : mes courriels de notification. Pas sous `me` : `api.me()` (session
  // courante, plus bas) écraserait la clé, et la page Mes préférences planterait.
  preferences: {
    mail: () => request('/me/mail-preferences'),
    saveMail: (dto) => request('/me/mail-preferences', { method: 'PUT', body: JSON.stringify(dto) })
  },
  // MCP-03 : jetons d'accès personnels du serveur MCP (les siens ; tous pour l'Admin).
  tokens: {
    mine: () => request('/me/tokens'),
    create: (dto) => request('/me/tokens', { method: 'POST', body: JSON.stringify(dto) }),
    revoke: (id) => request(`/me/tokens/${id}`, { method: 'DELETE' }),
    all: () => request('/admin/tokens'),
    revokeAny: (id) => request(`/admin/tokens/${id}`, { method: 'DELETE' })
  },
  admin: {
    health: () => request('/admin/health'),
    users: (params = {}) => request('/admin/users?' + new URLSearchParams(params)),
    duplicates: () => request('/admin/duplicates'),
    mergeDuplicate: (dto) => request('/admin/duplicates/merge', { method: 'POST', body: JSON.stringify(dto) }),
    dismissDuplicate: (dto) => request('/admin/duplicates/dismiss', { method: 'POST', body: JSON.stringify(dto) }),
    audit: (params = {}) => request('/admin/audit?' + new URLSearchParams(params)),
    auditExport: (params = {}) => download('/admin/audit/export?' + new URLSearchParams(params)),
    mail: () => request('/admin/settings/mail'),
    saveMail: (dto) => request('/admin/settings/mail', { method: 'PUT', body: JSON.stringify(dto) }),
    testMail: (to) => request('/admin/settings/mail/test', { method: 'POST', body: JSON.stringify({ to }) }),
    storage: () => request('/admin/settings/storage'),
    saveStorage: (dto) => request('/admin/settings/storage', { method: 'PUT', body: JSON.stringify(dto) }),
    testStorage: () => request('/admin/settings/storage/test', { method: 'POST' }),
    // OPT-01 à OPT-03 : fonctionnalités optionnelles, activation et coupure.
    features: () => request('/admin/features'),
    switchFeature: (key, enabled) => request(`/admin/features/${key}`, { method: 'PUT', body: JSON.stringify({ enabled }) }),
    // TRI-13 : réglages propres d'une fonctionnalité ; TRI-10 : mesure du tri assisté.
    featureSettings: key => request(`/admin/features/${key}/settings`),
    saveFeatureSettings: (key, settings) => request(`/admin/features/${key}/settings`, { method: 'PUT', body: JSON.stringify(settings) }),
    triageMetrics: () => request('/admin/triage/metrics'),
    // CMA-10 : mesure de la CMDB assistée.
    assistedCmdbMetrics: () => request('/admin/assisted-cmdb/metrics'),
    // RED-11 : mesure de la rédaction assistée.
    assistedDraftingMetrics: () => request('/admin/assisted-drafting/metrics'),
    // OPT-20 à OPT-27 : modèle de langage, essai et compteurs des appels.
    languageModel: () => request('/admin/settings/language-model'),
    saveLanguageModel: (dto) => request('/admin/settings/language-model', { method: 'PUT', body: JSON.stringify(dto) }),
    testLanguageModel: () => request('/admin/settings/language-model/test', { method: 'POST' }),
    languageModelUsage: (days = 30) => request(`/admin/settings/language-model/usage?days=${days}`),
    // ORG-10, ORG-16, ORG-18 : Administration › Organisation, carte « Heure ».
    organisation: () => request('/admin/settings/organisation'),
    saveOrganisation: (dto) => request('/admin/settings/organisation', { method: 'PUT', body: JSON.stringify(dto) }),
    // ORG-05 : logos de l'organisation, déposés par un formulaire de fichier, un par thème (clair, sombre).
    saveOrganisationLogo: (theme, file) => {
      const form = new FormData()
      form.append('file', file)
      return request('/admin/settings/organisation/logo?theme=' + theme, { method: 'PUT', body: form })
    },
    removeOrganisationLogo: (theme) => request('/admin/settings/organisation/logo?theme=' + theme, { method: 'DELETE' })
  },
  login: (username, password) =>
    request('/auth/login', { method: 'POST', body: JSON.stringify({ username, password }), quiet: true }),
  me: () => request('/auth/me', { quiet: true }),
  logout: () => request('/auth/logout', { method: 'POST', quiet: true }),
  // F15, constat 18 : le registre des problèmes est le registre commun (page et total).
  problems: { ...records('/problems') },
  analyses: {
    create: (pid, dto) => request(`/problems/${pid}/analyses`, { method: 'POST', body: JSON.stringify(dto) }),
    update: (pid, id, dto) => request(`/problems/${pid}/analyses/${id}`, { method: 'PUT', body: JSON.stringify(dto) }),
    remove: (pid, id) => request(`/problems/${pid}/analyses/${id}`, { method: 'DELETE' }),
    // PRB-07 : conclusion validée comme cause racine (gestionnaire).
    validate: (pid, id) => request(`/problems/${pid}/analyses/${id}/validate`, { method: 'POST' })
  },
  actions: {
    // #959 : une page du suivi transverse et le total (en-tête X-Total-Count).
    page: (params = {}) => request('/actions?' + new URLSearchParams(params), { raw: true })
      .then(async res => ({ items: await res.json(), total: Number(res.headers.get('X-Total-Count') ?? 0) })),
    create: (pid, dto) => request(`/problems/${pid}/actions`, { method: 'POST', body: JSON.stringify(dto) }),
    update: (id, dto) => request('/actions/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
    remove: (id) => request('/actions/' + id, { method: 'DELETE' }),
    requestApproval: id => request(`/actions/${id}/request-approval`, { method: 'POST' }),
    setChange: (id, reference) => request(`/actions/${id}/change`, { method: 'PUT', body: JSON.stringify({ reference }) })
  },
  incidents: {
    ...records('/incidents'),
    // INC-41 : qualification réglementaire d'un incident de sécurité (gestionnaire).
    qualify: (id, dto) => request(`/incidents/${id}/qualification`, { method: 'POST', body: JSON.stringify(dto) }),
    // INC-16 : parent et enfants (même panne).
    family: id => request(`/incidents/${id}/family`),
    setParent: (id, parentReference) => request(`/incidents/${id}/parent`, { method: 'PUT', body: JSON.stringify({ parentReference }) }),
    // TRI-07 : panne probable de l'incident (bandeau de la fiche).
    triage: id => request(`/incidents/${id}/triage`)
  },
  regulatoryNotifications: records('/regulatory-notifications'),
  requests: {
    ...records('/requests'),
    // REQ-12 : requalification en changement ou en incident (la demande est annulée).
    requalify: (id, dto) => request(`/requests/${id}/requalify`, { method: 'POST', body: JSON.stringify(dto) }),
    // REQ-24 : tâches d'exécution ; REQ-32 : enquête de satisfaction.
    tasks: id => request(`/requests/${id}/tasks`),
    addTask: (id, dto) => request(`/requests/${id}/tasks`, { method: 'POST', body: JSON.stringify(dto) }),
    updateTask: (id, taskId, dto) => request(`/requests/${id}/tasks/${taskId}`, { method: 'PUT', body: JSON.stringify(dto) }),
    removeTask: (id, taskId) => request(`/requests/${id}/tasks/${taskId}`, { method: 'DELETE' }),
    rate: (id, dto) => request(`/requests/${id}/satisfaction`, { method: 'POST', body: JSON.stringify(dto) })
  },
  changes: {
    ...records('/changes'),
    schedule: (from, to) => request('/changes/schedule' + (from ? `?from=${encodeURIComponent(from)}${to ? `&to=${encodeURIComponent(to)}` : ''}` : '')),
    conflicts: (id) => request(`/changes/${id}/conflicts`),
    // CHG-20 : décisions du CAB.
    approvals: (id) => request(`/changes/${id}/approvals`),
    decide: (id, dto) => request(`/changes/${id}/approvals`, { method: 'POST', body: JSON.stringify(dto) })
  },
  // CHG-25 : périodes de gel.
  changeFreezes: {
    list: (from, to) => request('/change-freezes' + (from ? `?from=${encodeURIComponent(from)}${to ? `&to=${encodeURIComponent(to)}` : ''}` : '')),
    create: dto => request('/change-freezes', { method: 'POST', body: JSON.stringify(dto) }),
    remove: id => request('/change-freezes/' + id, { method: 'DELETE' })
  },
  // CHG-26 : modèles de changement standard.
  standardChanges: {
    list: (all = false) => request('/standard-changes' + (all ? '?all=true' : '')),
    create: dto => request('/standard-changes', { method: 'POST', body: JSON.stringify(dto) }),
    update: (id, dto) => request('/standard-changes/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
    // CHG-27 : revue d'un modèle suspendu après un échec.
    review: (id, dto) => request(`/standard-changes/${id}/review`, { method: 'POST', body: JSON.stringify(dto) })
  },
  configurationItems: {
    impact: (id) => request(`/configuration-items/${id}/impact`),
    impactOf: (type, id) => request(`/configuration-items/impact-of?type=${type}&id=${id}`),
    verify: (id) => request(`/configuration-items/${id}/verify`, { method: 'POST' }),
    // CFG-16 : attributs définis par type ; CFG-30 : import CSV (Admin), contrôle seul avec dryRun.
    attributeTypes: () => request('/configuration-items/attribute-types'),
    importCsv: (csv, dryRun) => request('/configuration-items/import' + (dryRun ? '?dryRun=true' : ''), { method: 'POST', body: JSON.stringify({ csv }) }),
    ...records('/configuration-items'),
    addRelation: (id, dto) => request(`/configuration-items/${id}/relations`, { method: 'POST', body: JSON.stringify(dto) }),
    removeRelation: (relId) => request('/configuration-items/relations/' + relId, { method: 'DELETE' }),
    // CFG-39 : rapport d'inventaire (portefeuille applicatif, actifs matériels).
    // #959 : `list`, `page` et `size` rendent une page de cette liste (total dans X-Total-Count) ; `q` et `only` filtrent ;
    // sans `page`, les listes filtrées entières (export).
    inventory: (params = {}) => request('/configuration-items/inventory' + query({ ...params, retired: params.retired || '' }), { raw: true })
      .then(async res => ({ ...(await res.json()), total: Number(res.headers.get('X-Total-Count') ?? 0) })),
    // CAR-06, CAR-07 : carte d'un CI (profondeur 1 à 5), carte de la CMDB filtrée.
    map: (id, depth = 2) => request(`/configuration-items/${id}/map?depth=${depth}`),
    cmdbMap: (filters = {}) => {
      const q = new URLSearchParams(Object.entries(filters).filter(([, v]) => v !== '' && v != null))
      return request('/configuration-items/map' + (q.toString() ? '?' + q : ''))
    },
    // CAR-15, CAR-17 : fiche de reconstruction et tests de restauration.
    reconstruction: (id) => request(`/configuration-items/${id}/reconstruction`),
    saveReconstruction: (id, dto) => request(`/configuration-items/${id}/reconstruction`, { method: 'PUT', body: JSON.stringify(dto) }),
    addRestorationTest: (id, dto) => request(`/configuration-items/${id}/restoration-tests`, { method: 'POST', body: JSON.stringify(dto) }),
    // CAR-14, CAR-17 : composants critiques, tests de restauration à refaire.
    critical: () => request('/configuration-items/critical'),
    restorationDue: () => request('/configuration-items/restoration-due')
  },
  // Découverte automatique (CFG-40 à CFG-47) : sas de staging, tâches de scan, coffre, fins de support.
  discovery: {
    // CFG-50 : base des constructeurs par préfixe MAC (registre OUI de l'IEEE, importé par l'Admin).
    // CFG-53 : clés d'hôte SSH retenues au premier contact.
    // CFG-55 : relations proposées par la découverte.
    relations: {
      list: (params = {}) => request('/discovery/relations?' + new URLSearchParams(params)),
      accept: id => request(`/discovery/relations/${id}/accept`, { method: 'POST' }),
      dismiss: id => request(`/discovery/relations/${id}/dismiss`, { method: 'POST' })
    },
    sshHostKeys: {
      list: () => request('/discovery/ssh-host-keys'),
      accept: id => request(`/discovery/ssh-host-keys/${id}/accept`, { method: 'POST' }),
      forget: id => request('/discovery/ssh-host-keys/' + id, { method: 'DELETE' })
    },
    macVendors: {
      get: () => request('/discovery/mac-vendors'),
      import: csv => request('/discovery/mac-vendors/import', { method: 'POST', body: JSON.stringify({ csv }) })
    },
    staging: {
      list: (params = {}) => request('/discovery/staging?' + new URLSearchParams(params)),
      // F15, constat 24 : une page du sas et le total (en-tête X-Total-Count).
      page: (params = {}) => request('/discovery/staging?' + new URLSearchParams(params), { raw: true })
        .then(async res => ({ items: await res.json(), total: Number(res.headers.get('X-Total-Count') ?? 0) })),
      summary: () => request('/discovery/staging/summary'),
      get: (id) => request('/discovery/staging/' + id),
      reconcile: (id, dto) => request(`/discovery/staging/${id}/reconcile`, { method: 'POST', body: JSON.stringify(dto) }),
      ignore: (id) => request(`/discovery/staging/${id}/ignore`, { method: 'POST' }),
      restore: (id) => request(`/discovery/staging/${id}/restore`, { method: 'POST' }),
      remove: (id) => request('/discovery/staging/' + id, { method: 'DELETE' }),
      // CMA-08 : aide au sas de la CMDB assistée (CI candidat ou type pour la création).
      proposals: (id) => request(`/discovery/staging/${id}/proposals`),
      rejectProposal: (id, proposal) => request(`/discovery/staging/${id}/proposals/${proposal}/reject`, { method: 'POST' })
    },
    jobs: {
      list: () => request('/discovery/jobs'),
      get: (id) => request('/discovery/jobs/' + id),
      create: (dto) => request('/discovery/jobs', { method: 'POST', body: JSON.stringify(dto) }),
      update: (id, dto) => request('/discovery/jobs/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
      remove: (id) => request('/discovery/jobs/' + id, { method: 'DELETE' }),
      run: (id) => request(`/discovery/jobs/${id}/run`, { method: 'POST' })
    },
    // CFG-58 à CFG-62 : agents d'inventaire (jetons d'enrôlement, suivi, accord, révocation, fréquence).
    agents: {
      tokens: () => request('/discovery/agent-tokens'),
      createToken: (dto) => request('/discovery/agent-tokens', { method: 'POST', body: JSON.stringify(dto) }),
      revokeToken: (id) => request('/discovery/agent-tokens/' + id, { method: 'DELETE' }),
      list: () => request('/discovery/agents'),
      revoke: (id) => request('/discovery/agents/' + id, { method: 'DELETE' }),
      approve: (ids) => request('/discovery/agents/approve', { method: 'POST', body: JSON.stringify({ ids }) }),
      setInterval: (perimeterId, intervalHours) => request('/discovery/agents/settings', { method: 'PUT', body: JSON.stringify({ perimeterId, intervalHours }) })
    },
    credentials: {
      list: () => request('/discovery/credentials'),
      create: (dto) => request('/discovery/credentials', { method: 'POST', body: JSON.stringify(dto) }),
      update: (id, dto) => request('/discovery/credentials/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
      remove: (id) => request('/discovery/credentials/' + id, { method: 'DELETE' })
    },
    endOfLife: {
      list: () => request('/discovery/end-of-life'),
      create: (dto) => request('/discovery/end-of-life', { method: 'POST', body: JSON.stringify(dto) }),
      update: (id, dto) => request('/discovery/end-of-life/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
      remove: (id) => request('/discovery/end-of-life/' + id, { method: 'DELETE' })
    }
  },
  services: {
    ...records('/services'),
    // CFG-18 : CI hors service qui dégradent le service.
    degradation: id => request(`/services/${id}/degradation`),
    // CAR-05, CAR-13 : carte d'un service et écarts de continuité.
    map: id => request(`/services/${id}/map`),
    // CAR-16, CAR-18 : ordre et durée de reconstruction ; export CSV.
    reconstruction: id => request(`/services/${id}/reconstruction`),
    reconstructionCsv: id => download(`/services/${id}/reconstruction?format=csv`),
    // SCM-20, SCM-34, SCM-37 : niveau, dernière épreuve et preuve à confirmer d'un service.
    continuityProof: id => request(`/services/${id}/continuity-proof`),
    confirmProof: (id, reason) => request(`/services/${id}/proof-confirmation`, { method: 'POST', body: JSON.stringify({ reason }) }),
    // CAR-13, CAR-18 : continuité des services en service (page Résilience).
    continuity: () => request('/services/continuity')
  },
  // ADM-50 : catégories d'incident et de problème (lecture par tous, tenue par les gestionnaires).
  categories: {
    list: practice => request('/categories?practice=' + practice),
    create: dto => request('/categories', { method: 'POST', body: JSON.stringify(dto) }),
    update: (id, dto) => request('/categories/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
    remove: id => request('/categories/' + id, { method: 'DELETE' })
  },
  // REQ-20 : catalogue de demandes (modèles).
  requestCatalog: {
    list: (all = false) => request('/request-catalog' + (all ? '?all=true' : '')),
    create: dto => request('/request-catalog', { method: 'POST', body: JSON.stringify(dto) }),
    update: (id, dto) => request('/request-catalog/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
    remove: id => request('/request-catalog/' + id, { method: 'DELETE' })
  },
  agreements: {
    ...records('/agreements'),
    review: (id, dto) => request(`/agreements/${id}/reviews`, { method: 'POST', body: JSON.stringify(dto) }),
    compliance: (id, params = {}) => request(`/agreements/${id}/compliance?` + new URLSearchParams(params))
  },
  knowledge: {
    ...records('/knowledge'),
    submit: (id) => request(`/knowledge/${id}/submit`, { method: 'POST' }),
    review: (id, nextReviewDate) => request(`/knowledge/${id}/review`, { method: 'POST', body: JSON.stringify({ nextReviewDate }) }),
    requestArchive: (id, reason) => request(`/knowledge/${id}/archive-request`, { method: 'POST', body: JSON.stringify({ reason }) }),
    usage: (id) => request(`/knowledge/${id}/usage`),
    // KB-15 : versions publiées ; KB-13 : retour des lecteurs.
    versions: (id) => request(`/knowledge/${id}/versions`),
    myFeedback: (id) => request(`/knowledge/${id}/feedback`),
    feedback: (id, helpful) => request(`/knowledge/${id}/feedback`, { method: 'POST', body: JSON.stringify({ helpful }) })
  },
  improvements: {
    ...records('/improvements'),
    // CSI-15 : conclusion du contrôle de durabilité.
    followUp: (id, dto) => request(`/improvements/${id}/follow-up`, { method: 'POST', body: JSON.stringify(dto) })
  },
  assessments: {
    ...records('/assessments'),
    questionnaire: (id) => request(`/assessments/${id}/questionnaire`),
    answer: (id, requirementId, dto) =>
      request(`/assessments/${id}/responses/${requirementId}`, { method: 'PUT', body: JSON.stringify(dto) }),
    score: (id) => request(`/assessments/${id}/score`),
    export: (id) => request(`/assessments/${id}/export`),
    addEvidence: (id, requirementId, reference) =>
      request(`/assessments/${id}/responses/${requirementId}/evidence`, { method: 'POST', body: JSON.stringify({ reference }) }),
    // NIS-25 : état de la découverte du périmètre, figé à sa date ; le joindre de nouveau le remplace.
    addDiscoveryEvidence: (id, requirementId) =>
      request(`/assessments/${id}/responses/${requirementId}/discovery-evidence`, { method: 'POST' }),
    // CAR-19 : état de la résilience du périmètre, figé à sa date.
    addResilienceEvidence: (id, requirementId) =>
      request(`/assessments/${id}/responses/${requirementId}/resilience-evidence`, { method: 'POST' }),
    removeEvidence: (id, evidenceId) => request(`/assessments/${id}/evidence/${evidenceId}`, { method: 'DELETE' }),
    compare: (id, otherId) => request(`/assessments/${id}/compare/${otherId}`),
    createImprovement: (id, code) =>
      request(`/assessments/${id}/improvements`, { method: 'POST', body: JSON.stringify({ code }) })
  },
  projects: {
    ...records('/projects'),
    summary: (id) => request(`/projects/${id}/summary`),
    /** Éléments d'un projet : phases, milestones, deliverables, sprints, workitems, risks, issues. */
    parts: (id, segment) => ({
      list: () => request(`/projects/${id}/${segment}`),
      create: (dto) => request(`/projects/${id}/${segment}`, { method: 'POST', body: JSON.stringify(dto) }),
      update: (partId, dto) => request(`/projects/${id}/${segment}/${partId}`, { method: 'PUT', body: JSON.stringify(dto) }),
      remove: (partId) => request(`/projects/${id}/${segment}/${partId}`, { method: 'DELETE' })
    }),
    approveStage: (id, phaseId) => request(`/projects/${id}/phases/${phaseId}/approve`, { method: 'POST' }),
    burndown: (id, sprintId) => request(`/projects/${id}/sprints/${sprintId}/burndown`)
  },
  compliance: {
    referential: () => request('/compliance/referential'),
    importText: (csv) => request('/compliance/referential/import', { method: 'POST', body: JSON.stringify({ csv }) }),
    // NIS-26 : structure complète en CSV ou XLSX (contenu en base64), aperçu ou enregistrement.
    importStructure: (dto) => request('/compliance/referential/structure', { method: 'POST', body: JSON.stringify(dto) }),
    exportStructure: () => request('/compliance/referential/structure/export'),
    restoreEmbedded: () => request('/compliance/referential/structure/embedded', { method: 'POST' }),
    // NIS-27 : niveau d'une exigence (2 à 5, ou null).
    setLevel: (id, level) => request(`/compliance/referential/requirements/${id}/level`, { method: 'PUT', body: JSON.stringify({ level }) })
  },
  // Continuité des services : exercices de reprise et de crise (SCM-01 à SCM-09).
  exercises: {
    ...records('/continuity-exercises'),
    // SCM-11 : le registre en CSV, avec ses filtres.
    exportCsv: filters => download('/continuity-exercises/export' + query(filters)),
    // SCM-10 : programme annuel, et son export.
    programme: (year, perimeter) => request('/continuity-exercises/programme' + query({ year, perimeter })),
    programmeCsv: (year, perimeter) => download('/continuity-exercises/programme' + query({ year, perimeter, format: 'csv' })),
    // SCM-12 : plan d'exécution d'une Reprise mesurée, ses étapes, sa feuille de conduite.
    plan: id => request(`/continuity-exercises/${id}/plan`),
    dressPlan: id => request(`/continuity-exercises/${id}/plan`, { method: 'POST' }),
    planCsv: id => download(`/continuity-exercises/${id}/plan?format=csv`),
    addStep: (id, dto) => request(`/continuity-exercises/${id}/steps`, { method: 'POST', body: JSON.stringify(dto) }),
    updateStep: (id, stepId, dto) => request(`/continuity-exercises/${id}/steps/${stepId}`, { method: 'PUT', body: JSON.stringify(dto) }),
    removeStep: (id, stepId) => request(`/continuity-exercises/${id}/steps/${stepId}`, { method: 'DELETE' }),
    // SCM-13 à SCM-18, SCM-25 : conduite en direct d'une opération.
    conduct: id => request(`/continuity-exercises/${id}/conduct`),
    start: id => request(`/continuity-exercises/${id}/start`, { method: 'POST' }),
    correctStart: (id, dto) => request(`/continuity-exercises/${id}/start`, { method: 'PUT', body: JSON.stringify(dto) }),
    stepGesture: (id, stepId, gesture) => request(`/continuity-exercises/${id}/steps/${stepId}/${gesture}`, { method: 'POST' }),
    stepTimes: (id, stepId, dto) => request(`/continuity-exercises/${id}/steps/${stepId}/times`, { method: 'PUT', body: JSON.stringify(dto) }),
    recover: (id, serviceId, dto) => request(`/continuity-exercises/${id}/services/${serviceId}/recovery`, { method: 'POST', body: JSON.stringify(dto) }),
    // SCM-04, SCM-17 : la fin d'une opération note aussi la présence des participants.
    finish: (id, result, presences) => request(`/continuity-exercises/${id}/finish`, { method: 'POST', body: JSON.stringify({ result, presences }) }),
    log: id => request(`/continuity-exercises/${id}/log`),
    // SCM-51 : avec une proposition, l'entrée accepte un point de situation préparé par la rédaction assistée.
    addLog: (id, dto, proposal) => request(`/continuity-exercises/${id}/log`, { method: 'POST', body: JSON.stringify(dto),
      ...(proposal ? { headers: { 'X-Tafarina-Proposal': String(proposal) } } : {}) }),
    // SCM-17 : durée mesurée d'une étape, retenue comme durée de reconstruction du CI ou écartée.
    reviewDuration: (id, stepId, retain) => request(`/continuity-exercises/${id}/steps/${stepId}/duration-review`, { method: 'POST', body: JSON.stringify({ retain }) }),
    // SCM-27 : réglages de la pratique.
    settings: () => request('/settings/continuity'),
    saveSettings: dto => request('/settings/continuity', { method: 'PUT', body: JSON.stringify(dto) }),
    // SCM-16 : activation réelle ouverte depuis un incident majeur.
    activate: (incidentId, dto = {}) => request(`/incidents/${incidentId}/activation`, { method: 'POST', body: JSON.stringify(dto) }),
    // SCM-05 : réalisation sans conduite.
    // SCM-04 : une présence notée ne se corrige que par l'Admin, avec un motif.
    correctPresences: (id, presences, reason) => request(`/continuity-exercises/${id}/presences`, { method: 'PUT', body: JSON.stringify({ presences, reason }) }),
    realize: (id, dto) => request(`/continuity-exercises/${id}/realization`, { method: 'POST', body: JSON.stringify(dto) }),
    // SCM-07, SCM-08 : constats, suites, clôture.
    findings: id => request(`/continuity-exercises/${id}/findings`),
    addFinding: (id, dto) => request(`/continuity-exercises/${id}/findings`, { method: 'POST', body: JSON.stringify(dto) }),
    updateFinding: (id, findingId, dto) => request(`/continuity-exercises/${id}/findings/${findingId}`, { method: 'PUT', body: JSON.stringify(dto) }),
    removeFinding: (id, findingId) => request(`/continuity-exercises/${id}/findings/${findingId}`, { method: 'DELETE' }),
    proposeImprovement: (id, findingId) => request(`/continuity-exercises/${id}/findings/${findingId}/improvement`, { method: 'POST' }),
    close: (id, feedback) => request(`/continuity-exercises/${id}/closure`, { method: 'POST', body: JSON.stringify({ feedback }) }),
    // SCM-08, SCM-51 : le retour d'expérience, gardé avant la clôture ; avec une proposition, il accepte le brouillon assisté.
    saveFeedback: (id, feedback, proposal) => request(`/continuity-exercises/${id}/feedback`, { method: 'PUT', body: JSON.stringify({ feedback }),
      ...(proposal ? { headers: { 'X-Tafarina-Proposal': String(proposal) } } : {}) }),
  },
  // Continuité des services : poste de pilotage de la capacité de reconstruction (SCM-30 à SCM-36).
  continuity: {
    capacity: perimeter => request('/continuity/capacity' + query({ perimeter })),
    // SCM-32 : relevés hebdomadaires, sur 12 mois.
    history: perimeter => request('/continuity/capacity/history' + query({ perimeter })),
    capacityCsv: filters => download('/continuity/capacity/services' + query({ ...filters, format: 'csv' })),
    simulate: (perimeter, levels) =>
      request('/continuity/capacity/simulation' + query({ perimeter }), { method: 'POST', body: JSON.stringify({ levels }) }),
    setTarget: (perimeter, dto) => request('/continuity/capacity/target' + query({ perimeter }), { method: 'PUT', body: JSON.stringify(dto) }),
    removeTarget: perimeter => request('/continuity/capacity/target' + query({ perimeter }), { method: 'DELETE' }),
    // SCM-40 : référentiel des points de préparation (Admin).
    preparationPoints: () => request('/settings/preparation-points'),
    // SCM-42 : dossier de reconstruction hors ligne — date du dernier, archive, contenu à imprimer ; produire le trace.
    offlineKit: perimeter => request('/continuity/offline-kit' + query({ perimeter })),
    offlineKitArchive: perimeter => download('/continuity/offline-kit' + query({ perimeter }), { method: 'POST' }),
    offlineKitContent: perimeter => request('/continuity/offline-kit' + query({ perimeter, format: 'json' }), { method: 'POST' }),
    // SCM-41 : état de préparation d'un périmètre (l'organisation par défaut).
    preparation: perimeter => request('/continuity/preparation' + query({ perimeter })),
    savePreparation: (pointId, perimeter, dto) => request(`/continuity/preparation/${pointId}` + query({ perimeter }), { method: 'PUT', body: JSON.stringify(dto) }),
    savePreparationPoints: points => request('/settings/preparation-points', { method: 'PUT', body: JSON.stringify({ points }) }),
  },
  perimeters: {
    mine: () => request('/perimeters'),
    // Administration › Périmètres (Admin, PER-01, PER-02, PER-12)
    list: () => request('/admin/perimeters'),
    get: (id) => request('/admin/perimeters/' + id),
    create: (dto) => request('/admin/perimeters', { method: 'POST', body: JSON.stringify(dto) }),
    update: (id, dto) => request('/admin/perimeters/' + id, { method: 'PUT', body: JSON.stringify(dto) }),
    remove: (id) => request('/admin/perimeters/' + id, { method: 'DELETE' }),
    restore: (id) => request(`/admin/perimeters/${id}/restore`, { method: 'POST' }),
    purge: (id) => request(`/admin/perimeters/${id}/purge`, { method: 'DELETE' }),
    assign: (id, dto) => request(`/admin/perimeters/${id}/assignments`, { method: 'POST', body: JSON.stringify(dto) }),
    unassign: (assignmentId) => request('/admin/assignments/' + assignmentId, { method: 'DELETE' })
  },
  notifications: {
    list: () => request('/notifications'),
    read: (id) => request(`/notifications/${id}/read`, { method: 'POST' }),
    readAll: () => request('/notifications/read-all', { method: 'POST' })
  },
  comments: {
    list: (type, id) => request(`/comments?type=${type}&id=${id}`),
    create: (dto) => request('/comments', { method: 'POST', body: JSON.stringify(dto) }),
    remove: (id) => request('/comments/' + id, { method: 'DELETE' })
  },
  links: {
    list: (type, id) => request(`/links?type=${type}&id=${id}`),
    create: (dto) => request('/links', { method: 'POST', body: JSON.stringify(dto) }),
    remove: (id) => request('/links/' + id, { method: 'DELETE' }),
    // NAV-03 : fiche désignée par sa référence (palette « Aller à »).
    resolve: (reference) => request('/links/resolve?' + new URLSearchParams({ reference }))
  },
  search: {
    query: (q, types) => request('/search?' + new URLSearchParams({ q, ...(types ? { types } : {}) })),
    similar: (type, id) => request('/search/similar?' + new URLSearchParams({ type, id })),
    status: () => request('/search/status'),
    reindex: () => request('/search/reindex', { method: 'POST' })
  },
  console: {
    // F15, constat 2 : `limit` plafonne chaque liste ; le total vient dans `totals`.
    get: (perimeter, limit) => {
      const q = new URLSearchParams({ ...(perimeter ? { perimeter } : {}), ...(limit ? { limit } : {}) }).toString()
      return request('/console' + (q ? '?' + q : ''))
    },
    // NAV-04 : compteurs des files de la navigation.
    counters: () => request('/console/counters'),
  },
  directory: { search: (q) => request('/directory/search?q=' + encodeURIComponent(q)) },
  reports: {
    summary: () => request('/reports/summary'),
    dashboard: (tab, params = {}) => request(`/reports/dashboard/${tab}?` + new URLSearchParams(params))
  }
}
