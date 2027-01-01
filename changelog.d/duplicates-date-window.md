### Modifié

- Doublons : `Duplicates.FindAsync()` parcourt désormais chaque registre par tranches décroissantes de 30 jours avec chevauchement de 7 jours et arrêt anticipé, au lieu de charger l'intégralité des six tables en mémoire (#997).
