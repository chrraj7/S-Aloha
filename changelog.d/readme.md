# Notes du journal des versions en attente

Une note par fichier, `<identifiant>.md` (l'issue ou la règle traitée, en minuscules,
chiffres et tirets), écrite dans la PR du changement. La première ligne donne la rubrique
de « Non publié » (`### Ajouté`, `### Modifié`, `### Corrigé`, `### Sécurité`, `### Retiré`
ou `### Mise à jour`), la suite est la liste à puces de la note :

```markdown
### Corrigé

- **Exports CSV** : une cellule à retour chariot est mise entre guillemets (REP-08).
```

Une note peut porter plusieurs rubriques, chacune suivie de ses puces ; chaque morceau est
versé sous la sienne (depuis le 2026-12-05, #485) :

```markdown
### Modifié

- **Console** : cinq lignes par liste, avec leur total.

### Corrigé

- **Console** : un incident en risque n'est plus compté deux fois.
```

Une rubrique inconnue ou sans puces, ou une première ligne qui n'en est pas une, est refusée
par le contrôle « Documentation » de la CI.

`python3 scripts/changelog.py` vérifie les notes ; `--assembler` les verse dans
[`CHANGELOG.md`](../CHANGELOG.md) et supprime leurs fichiers, à la passe de publication du
lundi ([protocole](../docs/protocole-documentation.md#3-journaliser-les-sujets-traités)).
