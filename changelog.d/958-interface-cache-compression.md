### Modifié

- **Interface** : nginx compresse les fichiers de l'interface (le script principal passe d'environ 370 à 135 Ko), les garde un an en cache et fait revalider la page d'accueil à chaque chargement. Un fichier d'une version précédente répond 404 au lieu de la page d'accueil (#958).
