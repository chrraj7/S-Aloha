### Modifié

- Notifications : `POST /api/notifications/{id}/read` et `POST /api/notifications/read-all` filtrent désormais côté SQL les notifications non lues sans charger 30 jours complets d'entités en mémoire (#994).
