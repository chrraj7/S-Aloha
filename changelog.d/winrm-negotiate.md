### Corrigé

- **Inventaire WinRM** : il fonctionne sur un Windows Server réel, qui n'accepte que l'authentification Negotiate ; jusqu'ici tout compte y était refusé (CFG-57, #1022).
- **Inventaire WinRM** : une classe que le compte n'a pas le droit de lire ne fait plus perdre le reste de l'inventaire ; la tâche affiche « Inventaire partiel », ou échoue en disant quel droit donner si rien n'a pu être lu (CFG-57, #1022).

### Mise à jour

- **Inventaire WinRM** : le groupe « Remote Management Users » ne suffit pas ; donner aussi au compte le droit de lire WMI à distance sur chaque hôte (`docs/reference/exploitation.md` § Découverte du réseau).
