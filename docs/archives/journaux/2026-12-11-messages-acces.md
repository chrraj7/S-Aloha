# 2026-12-11 — Interface : refus d'accès et fonctionnalité coupée dits en clair

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : la revue du produit de bout en bout du même jour a relevé deux messages bruts.
  - Une page réservée ouverte par son adresse (Administration pour un Manager ou un Utilisateur,
    sas de staging et découverte pour un Utilisateur) affichait « Une erreur est survenue (403) » :
    le client d'API dit désormais « Accès réservé : votre rôle ne permet pas d'ouvrir cette page
    ou de faire cette action. », et pour un 404 sans message « Introuvable : cette fiche ou cette
    page n'existe pas, ou plus. » ; un message de l'API l'emporte toujours.
  - La CMDB assistée coupée, sa page et la convention de nommage affichaient « Une erreur est
    survenue (404) » : un composant `FeatureGate` les précède ; coupée, la page dit que la
    fonctionnalité n'est pas activée et, à l'Admin, où l'activer, sans appeler l'API (OPT-04).
    Tant que la liste des fonctionnalités n'est pas revenue, rien n'est affiché à tort.
- **Vérifié** : quatre tests ajoutés (`api.test.js`, `FeatureGate.test.jsx`), qui échouent sur le
  code d'avant ; suite de l'interface au vert (471 tests).
- **Documentation** : `docs/reference/frontend.md`, `docs/reference/fonctionnalites-optionnelles.md`
- **Commit** : Interface, refus d'accès et fonctionnalité coupée dits en clair
