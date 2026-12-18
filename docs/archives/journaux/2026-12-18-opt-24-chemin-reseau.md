# 2026-12-18 — Pseudonymisation : un chemin réseau n'est plus pris pour un compte (OPT-24)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : le pseudonymiseur des fonctionnalités assistées remplace le serveur d'un chemin UNC
  (`\\srv-fic-01\paie`, nom court ou FQDN) par un jeton d'hôte, rétabli dans la réponse ; une adresse IP y reste au
  motif des IP. Le motif des comptes `DOMAINE\nom` ne prend plus un segment de chemin UNC. Référence : OPT-24.
- **Pourquoi** : dans le relevé du calibrage de la rédaction assistée (RED-12, 2026-12-11), le brouillon tiré de
  l'incident fictif INC-2026-0504 disait « le partage \l'utilisateur est plein » et « purgez … sur le partage
  \l'utilisateur » : `srv-fic-01\paie` était pris pour un compte, et un compte est rendu « l'utilisateur » dans un
  brouillon d'article (RED-08). L'article donnait une consigne fausse, sans que la validation des faits (RED-07) le voie.
  Relevé en préparant la note de relecture du mainteneur. Un nom court de serveur, qui partait jusqu'ici en clair
  quand il n'était pas déclaré, part désormais sous un jeton.
- **Vérifié** : `PseudonymizerTests.OPT_24_le_serveur_d_un_chemin_reseau_est_un_hote_et_le_chemin_n_est_pas_un_compte` ;
  la classe modifiée exercée à part sur huit cas (chemins court, profond, FQDN, IP, serveur déclaré, comptes, chemin
  local, mélange) : les comptes restent des comptes, un chemin local `C:\Users\…` garde le comportement d'avant.
  La suite complète tourne dans la CI de la PR.
- **Commit** : pseudonymisation des chemins réseau.
