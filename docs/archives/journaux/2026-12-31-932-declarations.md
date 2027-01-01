# 2026-12-31 — Déclarations réglementaires : contenu figé complet, notification à la création seule (DRG-08, DRG-13)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : chaque version envoyée d'une déclaration garde aussi la malveillance supposée, les effets transfrontières,
  les catégories de données et le nombre de personnes (DRG-08) ; « Déclaration réglementaire créée » part aux
  gestionnaires à la création à la main, et plus à chaque édition (DRG-13).
- **Pourquoi** : la version figée n'avait que le résumé, l'impact, les mesures et les rubriques ajoutées depuis ; la
  notification testait « statut inchangé » (`from` nul) au lieu de la création (`from` vide) (#932, deux premiers
  points). Le troisième, la requalification de oui à non (À déclarer → Non requise), change le cycle de vie du § 4 :
  il attend une décision.
- **Fichiers** : `RegulatoryNotificationsController.cs`, `Entities.cs` (déclarations), `RegulatoryNotificationsTests.cs`.
- **Documentation** : DRG-08, DRG-13.
- **Vérifié** : `DRG_08_DRG_13_creee_a_la_main_notifiee_une_fois_et_rubriques_figees_a_l_envoi`, rouge sur `main` à la
  notification (aucune à la création, deux pour deux éditions) puis, la notification corrigée seule, à la version figée ;
  vert ensuite.
- **Commit** : correction en partie de #932.
