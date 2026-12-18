# 2026-12-18 — Connaissances : la rédaction assistée n'est plus marquée « à venir » (KB-12, KB-16)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : dans la référence des connaissances, la cellule de statut de KB-12 marque ✅ le brouillon d'article
  depuis un incident résolu (RED-01, fonctionnalité optionnelle), au lieu de « (RED-01, 🔜) » ; celle de KB-16
  marque « (RED-10, ✅) » au lieu de « (RED-10, 🔜) ».
- **Pourquoi** : RED-01 et RED-10 sont ✅ dans `docs/reference/redaction-assistee.md` (test
  `AssistedDraftingTests.RED_09_RED_10_brouillon_d_article_vu_et_accepte_par_son_seul_demandeur_article_cree_relie_et_trace`) ;
  les corrections de #719 et #721 cherchaient l’identifiant entre crochets suivi de « (🔜 », pas « (RED-01, 🔜) », où
  l'identifiant suit le lien (#729).
- **Vérifié** : `git grep -nE "🔜[^|]{0,40}(F17|RED-)|(F17|RED-0|RED-1[0134]|rédaction assistée|assisted drafting)[^|]{0,60}🔜" -- docs README.md CHANGELOG.md`
  ne sort plus que les archives ; `python3 scripts/check-docs.py` sans erreur. Aucun code touché. Le même geste
  est proposé à part pour l'édition anglaise.
- **Commit** : correction de #729.
