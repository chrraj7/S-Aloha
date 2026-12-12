# 2026-12-12 — Fiches : en-tête sur toute la largeur, onglet dans l'adresse

<sub>[← Archives](../readme.md)</sub>

- **Quoi** :
  1. l'en-tête d'une fiche n'est plus plafonné à 70 caractères de large ; ses éléments sont
     séparés par un espace régulier, plus par un « · » ; « Règles de la pratique » ne touche plus
     les boutons d'action ; la mention « seul un gestionnaire le modifie » n'est plus collée aux
     onglets ;
  2. une mention de l'en-tête peut porter un ton (`{ text, tone }`) : une échéance de prise en
     charge ou de résolution dépassée d'un incident et une demande en retard deviennent des
     badges rouges ;
  3. l'onglet ouvert vit dans l'adresse (`?tab=…`), comme ceux de l'inventaire et de la
     résilience.
- **Pourquoi** : audit de design du 2026-12-11 (A14, A24). À 1 440 px, l'en-tête passait à la
  ligne vers 560 px alors que 1 160 px étaient libres ; « Résolution attendue avant le
  25/11/2026 », dépassée de seize jours, était en gris au rang de « Créé par » ; un lien vers
  l'historique d'une fiche n'existait pas, et le retour d'une fiche liée retombait sur
  Informations.
- **Vérifié** sur le laboratoire : en-tête d'un incident et d'une demande en retard sur une
  ligne de 1 080 px, échéances en rouge, 12 px entre les boutons et « Règles de la pratique » ;
  `?tab=historique` ouvre l'historique, un clic sur Liens écrit `?tab=liens`, Informations
  efface le paramètre ; pas de débordement à 390 px.
