### Ajouté

- **Agent d'inventaire** : un service léger pour les postes Windows x64 et Linux x64 que la
  découverte sans agent n'interroge pas. Enrôlé par un jeton de périmètre (effacé ensuite), il
  envoie l'inventaire du poste (système, constructeur, modèle, numéro de série, interfaces,
  logiciels, services) au sas de staging, au démarrage puis à l'intervalle du périmètre, en
  HTTPS seulement, sur le réseau de l'organisation ; aucune donnée d'utilisateur.
  `saloha-agent inventory` montre ce qui serait envoyé. Scripts d'installation fournis
  (service Windows sous `LocalService`, unité systemd durcie) ; documentation complète dans
  la référence, page « Agent d'inventaire » (CFG-63).
