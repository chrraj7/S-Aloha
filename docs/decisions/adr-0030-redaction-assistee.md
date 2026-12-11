# ADR-0030 — Rédaction assistée : des brouillons de texte rendus en propositions, aux faits vérifiés

<sub>[← Documentation](../readme.md) · [Toutes les décisions](readme.md)</sub>

- **Date** : 2026-12-07
- **Statut** : proposé
- **Décideur** : Leipa

## Contexte

Le tri assisté des tickets et la CMDB assistée
([ADR-0023](adr-0023-fonctionnalites-optionnelles-et-modele-de-langage.md)) demandent au
modèle de langage des **valeurs** : une catégorie, un type, une relation, prises dans une
liste fermée et validées par un schéma ([OPT-25](../reference/fonctionnalites-optionnelles.md#4-connecteur-de-modèle-de-langage)).
Une part du travail d'un centre de services est pourtant du **texte** : l'article de
connaissance qu'on n'écrit pas après avoir résolu un incident, la revue d'un incident majeur
qu'on reconstitue à la main depuis l'historique. Ce texte manque ensuite à la recherche
([RAG-01](../reference/recherche.md)) et au tri assisté, qui votent sur les incidents
résolus et les articles publiés.

Un assistant de discussion intégré à la console a été étudié le 2026-12-07 et écarté (voir
les alternatives) : texte libre impossible à valider, conversations à conserver, aucune
mesure possible. Le serveur MCP ([ADR-0024](adr-0024-serveur-mcp-conteneur-separe-lecture-seule.md))
reste la voie de la discussion libre, avec l'assistant que chacun emploie.

## Décision

1. **Une fonctionnalité optionnelle de plus**, « Rédaction assistée » (clé
   `assisted-drafting`), dans le conteneur commun `features`, par le connecteur unique de
   modèle de langage (OPT-21). Coupée par défaut ; dépendance obligatoire : le modèle de
   langage réglé (OPT-03).
2. **Des brouillons, jamais un envoi.** Le texte produit est une **proposition**
   ([OPT-14](../reference/fonctionnalites-optionnelles.md#3-contrat-entre-lapi-et-le-conteneur-des-fonctionnalités)) :
   l'utilisateur qui l'a demandée la relit, la modifie au besoin, puis l'accepte ou l'écarte
   (OPT-15). Rien n'est publié, envoyé ni enregistré sans ce geste. Le brouillon n'est visible
   que de son demandeur, dont les périmètres ont borné les sources ; il n'est jamais recalculé
   d'office, même si la fiche change entre-temps.
3. **Premier lot de deux tâches**, choisies parce que leur brouillon a une destination dans
   S-Aloha et une validation humaine déjà prévue par la pratique :
   - **Article de connaissance** tiré d'un incident résolu : il devient un article au statut
     Brouillon, qui suit la soumission ([KB-21](../reference/processus/gestion-des-connaissances.md))
     et les quatre yeux de la publication (KB-16) ;
   - **Revue d'incident majeur** : description et chronologie proposées pour le problème
     relié à l'incident majeur ([INC-15](../reference/processus/gestion-des-incidents.md)) ;
     elle remplit la description du problème si elle est vide, sinon s'y ajoute sous un
     intertitre.
   Les brouillons sont rédigés en français, comme l'interface.
4. **À la demande seulement.** Une demande naît d'un clic ; aucun brouillon n'est produit
   d'office. Une invite, calculée sans modèle, propose le geste (« Cet incident résolu n'a pas
   d'article : préparer un brouillon »).
5. **Des faits vérifiés par calcul.** La sortie reste du JSON validé par le schéma de la tâche
   (OPT-25) ; en plus, toute référence, date, heure, nombre ou jeton de pseudonymisation
   présent dans le brouillon doit figurer dans les sources envoyées. Sinon, le brouillon est
   écarté et compté. Pour que la comparaison se calcule, dates et heures s'écrivent dans un
   format imposé, à l'heure de l'organisation
   ([ADR-0029](adr-0029-identite-et-heure-de-l-organisation.md)). Ce contrôle n'établit pas qu'un texte est juste ; il empêche qu'un fait
   vérifiable soit inventé. Le reste revient à la relecture.
6. **Pas de flux partiel.** Une demande passe par la file de la fonctionnalité (OPT-28) ; le
   brouillon arrive entier, validé, sur la fiche. L'utilisateur peut quitter la page : le
   brouillon l'attend.
7. **L'assistance n'est pas un auteur.** Celui qui accepte devient le créateur ou l'auteur de
   la modification ; le journal d'audit porte l'origine « Rédaction assistée » (OPT-08) ; les
   quatre yeux de KB-16 ne changent pas.
8. **Mesurée et calibrée comme les autres** : brouillons acceptés tels quels, corrigés,
   rejetés, expirés, et articles publiés ensuite ; jeu d'essai fictif avant l'activation ;
   une tâche sous 70 % est coupée par défaut, comme pour la CMDB assistée (CMA-11).

## Conséquences

- La valeur d'une proposition dépasse 2 000 caractères (un article) : la colonne
  `Proposals.After` s'élargit (migration).
- Le contrat des propositions (OPT-14, OPT-15) gagne deux champs proposables en texte
  (`article` sur un incident, `description` sur un problème), une acceptation par création
  (l'article), sur le modèle de la fusion de la CMDB assistée, un **demandeur** (seul à voir
  et décider un brouillon) et une exception à la règle des propositions périmées : un
  brouillon n'est jamais recalculé, la relecture dit seulement que la fiche a changé.
- Le conteneur lit, pour un utilisateur, les commentaires et l'historique d'un
  enregistrement : deux lectures internes de plus, mêmes vues que l'API publique (OPT-13).
- Un article publié est visible de toute l'organisation ([PER-05](../reference/perimetres.md))
  quand l'incident ne l'est que de son périmètre : un brouillon d'article ne rétablit jamais
  les comptes ni les courriels, et signale les noms d'hôte et adresses qu'il cite, comme les
  notes de travail sur lesquelles il s'appuie (RED-08).
- Le modèle de langage sert désormais aussi des utilisateurs qui attendent : une demande de
  brouillon passe avant le lot suivant d'une analyse de fond dans la file du modèle.
- Une organisation qui emploie un modèle hébergé hors du SI y envoie davantage de texte
  (commentaires, descriptions) : toujours pseudonymisé (OPT-24), à inscrire à son registre.

## Alternatives envisagées

- **Assistant de discussion intégré à la console** (choix d'agents et de modèles,
  historique des conversations, comparaison de deux modèles) — écarté : texte libre impossible
  à valider par un schéma, conversations à conserver en clair contre OPT-27, mesure réduite à
  des appréciations, et un gros modèle nécessaire, donc le plus souvent hébergé. La discussion
  libre passe par le serveur MCP.
- **Intégrer un logiciel de discussion tiers** dans l'interface — écarté : son identité
  n'est pas celle de S-Aloha (un compte partagé ou un jeton de conteneur qui voit tous les
  périmètres, refusés par l'ADR-0024), sa licence et son cycle de mise à jour ne sont pas les
  nôtres. Un tel logiciel peut se brancher sur le serveur MCP, comme tout client.
- **Brouillon produit d'office** à chaque résolution d'incident — écarté : charge du modèle
  sans demande, brouillons jamais lus, mesure faussée par les expirations.
- **Texte libre sans contrôle des faits** — écarté : une date ou une référence inventée dans
  une revue d'incident majeur est le défaut le plus coûteux et le plus facile à contrôler.
- **Envoi direct** (relance, communication) — reporté : S-Aloha ne diffuse rien aujourd'hui,
  et un texte qui sort de l'application sort aussi de la mesure. La relance et la synthèse
  d'un fil, rendues en commentaire, forment un second lot.
