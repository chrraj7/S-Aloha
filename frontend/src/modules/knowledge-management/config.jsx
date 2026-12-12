import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateFr, dateTimeFr, calendarFr } from '../../core/fields'

export const ARTICLE_TYPES = ['Solution', 'Procédure', 'Erreur connue', 'FAQ']

// Gestion des connaissances (ITIL) : maintenir et améliorer l'usage
// efficace, efficient et pratique de l'information et des connaissances.
export const knowledgeConfig = {
  // F15, étape 6 : fiche cible (en-tête d'action, informations en lecture par blocs).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => ({ Archivé: 'arrête', Brouillon: 'recule' }[to]),
  stepLabel: (from, to) => ({ Publié: 'Publier', Archivé: 'Archiver', Brouillon: 'Repasser en brouillon' }[to]),
  // F15, constat 70 : on vient lire un article : la fiche s'ouvre sur cet onglet.
  defaultTab: 'Lecture',
  title: 'Connaissances',
  sub: 'Solutions, procédures, erreurs connues et FAQ : capitaliser pour résoudre plus vite et former (ITIL).',
  api: api.knowledge, basePath: '/knowledge', linkType: 'article',
  createLabel: '+ Rédiger un article', createTitle: 'Nouvel article',
  empty: 'Aucun article dans la base de connaissances.', ownerLabel: 'Dont je suis responsable',
  // La page porte déjà « Chercher d'abord » (par le sens) : le champ du registre filtre la liste, et le dit.
  searchLabel: 'Filtrer les articles', searchSubmit: 'Filtrer', searchPlaceholder: 'Titre, mots-clés, contenu',
  filter: { key: 'type', label: 'Tous les types', options: ARTICLE_TYPES },
  statuses: [
    { value: 'Brouillon', tone: 'new' }, { value: 'Publié', tone: 'done', manager: true }, { value: 'Archivé', tone: 'closed' },
  ],
  fields: [
    titleField('Titre', 'Ex. : Réinitialiser l\'accès VPN d\'un utilisateur'),
    { key: 'articleType', label: 'Type', type: 'select', options: ARTICLE_TYPES, required: true, default: 'Solution' },
    { key: 'keywords', label: 'Mots-clés', placeholder: 'vpn, accès, nomade' },
    { key: 'reviewDate', label: 'Prochaine revue', type: 'date' },
    ownerField('Responsable de l\'article'),
    descriptionField('Résumé', 'En une ou deux phrases : à quoi sert cet article', 2),
    { key: 'content', label: 'Contenu (Markdown)', type: 'textarea', rows: 12,
      placeholder: '## Contexte\n…\n\n## Étapes\n1. …\n2. …\n\nCode : `commande` ou bloc entre ```' },
  ],
  columns: [
    { h: 'Type', v: r => r.articleType },
    { h: 'Mots-clés', fold: true, v: r => r.keywords || '—' },
    { h: 'Revue', v: r => calendarFr(r.reviewDate) },
  ],
  meta: r => [r.publishedAt && `Publié par ${r.publishedBy} le ${dateTimeFr(r.publishedAt)}`,
    r.lastReviewedAt && `Revu par ${r.lastReviewedBy} le ${dateFr(r.lastReviewedAt)}`],
  badges: r => <>
    {r.submittedAt && <span className="badge t-progress">Soumis à publication</span>}
    {r.archiveRequestedAt && <span className="badge t-wait">Archivage demandé</span>}
  </>,
  help: 'Le rédacteur soumet son brouillon, un gestionnaire le publie, s\'il n\'en est pas le seul rédacteur (quatre yeux, sauf Admin) ; contenu obligatoire ; revue fixée à un an par défaut ; chaque publication garde sa version ; retouché par un autre utilisateur, il repasse en brouillon. À la revue, le responsable confirme l\'article ou demande son archivage ; trois « pas utile » de plus que d\'« utile » le signalent. Archiver et réactiver sont des décisions de gestionnaire.',
  linkHint: 'Problème (erreur connue), incidents résolus grâce à l\'article…',
}
