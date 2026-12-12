# 2026-12-12 — Vocabulaire : sous-titres, titres du menu, « Désactivée », icônes

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. les sous-titres de huit registres (incidents, demandes, problèmes, changements, registre
     des CI, catalogue des services, accords, connaissances) disent ce qu'on fait sur la page et
     ne finissent plus par « (ITIL) » ;
  2. les pages « Registre des CI » et « Accords (SLA) » portent le libellé de leur entrée de
     menu (elles se titraient « Configuration » et « Accords de niveau de service ») ;
  3. Fonctionnalités optionnelles : l'état « Coupée » de l'API se lit « Désactivée », le bouton
     « Désactiver » ; le détail du conteneur (message, version, index du tri) est replié sous
     « Détail technique », ouvert quand la fonctionnalité est indisponible ;
  4. messagerie : le destinataire du courriel d'essai a un libellé visible, la mention
     « Modifié le… » ne colle plus au bouton ;
  5. console : un lien « À suivre (n) » sous les tuiles mène au groupe du bas de page ; le
     titre d'une ligne coupée reste entier en infobulle ;
  6. les émojis (personne, groupe, sablier, flocon, case, avertissement) laissent la place aux
     icônes du jeu (`AssigneeIcon`, `IconClock`, `IconFreeze`, `IconBox`, `IconIncident`).
- **Pourquoi** : audit de design du 2026-12-11, lot 7 (A19, A26, A30, A31, A54), sur trois
  décisions du mainteneur du 2026-12-12 (#591) : « Désactivée » partout, le titre suit le menu,
  un lien plutôt qu'une cinquième tuile.
- **Non changé** : l'API garde l'état « Coupée » et l'énoncé d'OPT-04 ; le titre « Mes
  préférences » est celui du lien du menu du compte ; le signe d'incohérence de la cartographie
  (`map.css`) sera repris avec la cartographie.
