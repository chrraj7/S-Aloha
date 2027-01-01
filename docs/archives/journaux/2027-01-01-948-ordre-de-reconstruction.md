# 2027-01-01 — La page « Ordre de reconstruction » montre l'ordre de reconstruction (#948)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `/configuration/resilience` se titre « Ordre de reconstruction », comme son entrée de menu, et s'ouvre
  sur un premier onglet du même nom : les services En service, du premier à remonter au dernier (criticité la plus
  haute, puis RTO cible le plus court, sans RTO en dernier), avec leur durée estimée et « Au-delà du RTO » ; sous la
  liste, les vagues du service choisi (le premier par défaut, `?service=`), par le composant de l'onglet
  « Reconstruction » d'un service (durée, chemin critique, export CSV). Composants critiques (`?tab=critical`), tests
  de restauration à refaire et continuité des services suivent en onglets. Le lien du reporting vers les composants
  critiques mène à `?tab=critical`.
- **Pourquoi** : #948 — le menu annonçait « Séquence et durée face au RTO », la page s'appelait « Résilience » et
  s'ouvrait sur les composants critiques. Décision du mainteneur du 2026-12-30 (option A) : la page prend le nom du
  menu et ouvre sur la séquence, les onglets actuels ensuite (règle « le titre suit le menu », #591).
- **Fichiers** : `Resilience.jsx`, `ConfigurationTab.jsx` (reporting), leurs tests. Aucune route d'API nouvelle :
  la liste vient de `GET /api/services/continuity`, les vagues de `GET /api/services/{id}/reconstruction`.
- **Documentation** : `cartographie-et-resilience.md` § 4, `frontend.md` (route et ligne de la page).
- **Vérifié** : `Resilience.test.jsx` — titre de la page, ordre Paie (Élevée, 2 h), Sinistres (Élevée, 4 h),
  Intranet (Faible) pour des services rendus dans un autre ordre, vagues du premier service ouvertes, puis celles de
  Sinistres au clic avec « La durée estimée dépasse le RTO cible du service. ». Rouge sur `main` 7078f42 (titre
  « Résilience »), vert avec le changement ; les trois onglets existants restent couverts.
- **Commit** : correction de #948.
