import { api } from '../../api'
import { titleField, descriptionField, ownerField, dateFr, dateTimeFr, calendarFr } from '../../core/fields'

export const ARTICLE_TYPES = ['Solution', 'Procedure', 'Known error', 'FAQ']

// Gestion des connaissances (ITIL) : maintenir et améliorer l'usage
// efficace, efficient et pratique de l'information et des connaissances.
export const knowledgeConfig = {
  // F15, étape 6 : fiche cible (en-tête d'action, informations en lecture par blocs).
  // Intention de l'étape (bouton principal de la fiche) : un pas qui arrête ou recule n'est jamais le bouton plein.
  stepIntent: (from, to) => ({ Archived: 'stop', Draft: 'back' }[to]),
  stepLabel: (from, to) => ({ Published: 'Publish', Archived: 'Archive', Draft: 'Back to draft' }[to]),
  // F15, constat 70 : on vient lire un article : la fiche s'ouvre sur cet onglet.
  defaultTab: 'Reading',
  title: 'Knowledge',
  sub: 'Solutions, procedures, known errors and FAQ: find an answer, or write the missing one.',
  api: api.knowledge, basePath: '/knowledge', linkType: 'article',
  createLabel: '+ Write an article', createTitle: 'New article',
  empty: 'No article in the knowledge base.', ownerLabel: 'That I own',
  // La page porte déjà « Chercher d'abord » (par le sens) : le champ du registre filtre la liste, et le dit.
  searchLabel: 'Filter the articles', searchSubmit: 'Filter', searchPlaceholder: 'Title, keywords, content',
  filter: { key: 'type', label: 'All types', options: ARTICLE_TYPES },
  statuses: [
    { value: 'Draft', tone: 'new' }, { value: 'Published', tone: 'done', manager: true }, { value: 'Archived', tone: 'closed' },
  ],
  fields: [
    titleField('Title', 'E.g.: Reset a user\'s VPN access'),
    { key: 'articleType', label: 'Type', type: 'select', options: ARTICLE_TYPES, required: true, default: 'Solution' },
    { key: 'keywords', label: 'Keywords', placeholder: 'vpn, access, remote' },
    { key: 'reviewDate', label: 'Next review', type: 'date' },
    ownerField('Article owner'),
    descriptionField('Summary', 'In one or two sentences: what this article is for', 2),
    { key: 'content', label: 'Content (Markdown)', type: 'textarea', rows: 12,
      placeholder: '## Context\n…\n\n## Steps\n1. …\n2. …\n\nCode: `command` or a block between ```' },
  ],
  columns: [
    { h: 'Type', v: r => r.articleType },
    { h: 'Keywords', fold: true, v: r => r.keywords || '—' },
    { h: 'Review', v: r => calendarFr(r.reviewDate) },
  ],
  meta: r => [r.publishedAt && `Published by ${r.publishedBy} on ${dateTimeFr(r.publishedAt)}`,
    r.lastReviewedAt && `Reviewed by ${r.lastReviewedBy} on ${dateFr(r.lastReviewedAt)}`],
  badges: r => <>
    {r.submittedAt && <span className="badge t-progress">Submitted for publication</span>}
    {r.archiveRequestedAt && <span className="badge t-wait">Archiving requested</span>}
  </>,
  help: 'The author submits their draft, a manager publishes it, unless they are its only author (four eyes, except Admin); content required; review set to one year by default; each publication keeps its version; edited by another user, it goes back to draft. At the review, the owner confirms the article or asks for its archiving; three “not useful” more than “useful” flag it. Archiving and reactivating are manager decisions.',
  linkHint: 'Problem (known error), incidents resolved thanks to the article…',
}
