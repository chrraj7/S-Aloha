# 2027-01-01 — Notifications par courriel : affectations lues une fois, une connexion SMTP par relevé (#1016)

<sub>[← Archives](../readme.md)</sub>

- **Quoi** : `MailDispatch.RunAsync` (SOC-22) lit les affectations des périmètres non supprimés en une requête, s'il y a
  au moins un abonné qui n'est pas Admin, puis calcule le rôle de chaque abonné par
  `PerimeterAccess.RolesFromAssignments`, avec la même règle que `PerimeterAccess.RolesAsync` (affectations directes et
  par groupe, rôle AD sur « Organisation » sans affectation, PER-10). Les courriels du relevé partent par une
  `MailSession` (`MailSender.cs`, nouvelle) : la connexion s'ouvre au premier envoi et se ferme à la fin ; un envoi
  refusé la ferme, et le suivant en ouvre une neuve. `MailSender.SendAsync` (courriel d'essai de la console, ADM-60)
  passe par la même classe, pour un seul message.
- **Pourquoi** : #1016 — une lecture des affectations par abonné et une connexion SMTP par courriel.
- **Hors de portée** : la lecture des notifications de chaque abonné (`Notification.VisibleTo`) reste une requête par
  abonné : elle dépend de ses droits et de son dernier envoi (#1016, « Constat »).
- **Fichiers** : `MailDispatch.cs`, `MailSender.cs` ; tests : `MailNotificationsTests.cs`, le serveur SMTP factice
  (`PlatformSettingsTests.cs` : connexions comptées, destinataire refusé) et `ResilienceTests.SqlCounter` (filtre
  facultatif sur le texte de la commande).
- **Documentation** : cellule de statut de SOC-22 (`regles-metier.md`).
- **Vérifié** : `MailNotificationsTests.SOC_22_un_releve_lit_les_affectations_une_fois_et_ouvre_une_seule_connexion_SMTP`
  — rouge sur `main` c5791f8 (1 lecture des affectations avec un abonné, 20 avec vingt ; la partie SMTP seule : 3
  connexions pour 3 courriels au lieu d'une), vert avec le changement ; un destinataire refusé (550) n'empêche pas les
  deux autres courriels du relevé. Tests des notifications, des réglages de la plateforme et de résilience : 38 verts. Suite d'API complète : 752 verts, et les 10 échecs connus de `SshAgentTests` et `SnmpAgentTests` (conteneur de test sans réseau).
- **Commit** : correction de #1016.
