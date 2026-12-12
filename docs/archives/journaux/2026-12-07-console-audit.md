# 2026-12-07 — Console : quatre défauts corrigés, le design actuel gardé

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : une revue de la console, faite le 2026-12-07 pour étudier un passage en onglets, a
  relevé des défauts qui ne tiennent pas au design. Le mainteneur a gardé le design actuel et fait
  corriger ceux-ci :
  - **C3** : une tuile n'écrivait pas son ancre dans l'adresse (`preventDefault` puis défilement) ;
    le retour depuis une fiche ramenait en haut de la console. La tuile inscrit maintenant
    `/#decisions` (sans nouvelle entrée d'historique) et la console rouvre sur le groupe de
    l'adresse une fois ses listes arrivées.
  - **C9** : `.sr-only` est en position absolue sans ancêtre positionné ; la légende du tableau des
    Relances, sous le pli, allongeait tout le document (2 345 px pour 768 à 1366 × 768, mesuré sur
    une réplique) et la barre latérale défilait avec la page. `.main` devient le cadre des éléments
    positionnés ; les autres éléments en position absolue avaient déjà un parent positionné.
  - **C10** : le compteur des listes (`.c-count`) tombait à 4,1:1 en thème clair ; teinte de fond
    ramenée de 16 % à 8 % en clair (4,6:1 au moins), inchangée en sombre.
  - **C12** : la tuile Décisions additionnait des vues du sas (une ou deux) et des propositions ;
    elle compte maintenant les actifs à traiter (à rapprocher ou en conflit), comme le compteur du
    menu (NAV-04), et l'en-tête de la liste du sas aussi.
- **Pourquoi** : le bouton Retour doit ramener où l'on était ; le chiffre d'une tuile ne dit
  qu'une chose ; WCAG 1.4.3.
- **Hors de ce lot** : les deux horloges de la console (date de l'en-tête au fuseau du
  navigateur, retards en UTC) relèvent du fuseau de l'organisation
  ([ORG-12](../../reference/organisation.md), étape 1a de F16).
- **Tests** : `frontend/src/core/pages/Console.constats.test.jsx` (quatre tests, en échec sur le
  code d'avant) ; suite de l'interface au vert (412 tests).
- **Documentation** : `docs/reference/frontend.md` (§ Console), `docs/reference/business-rules.md`
  (§ 2), note `changelog.d/console-audit.md`
- **Commit** : correctifs de la console (ancre, compteur du sas, cadre de `.main`, contraste)
