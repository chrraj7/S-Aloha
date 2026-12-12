import { expect, it, vi } from 'vitest'
import { api } from './api'

// Les tests des pages simulent `api` : une clé déclarée deux fois dans le vrai
// module (la seconde écrase la première) leur échappe. Le 2026-10-24, `me`
// (préférences) était écrasé par `me()` (session) : « Mes préférences » restait vide.
it('le vrai module api expose la session et les préférences, sans collision', () => {
  expect(typeof api.me).toBe('function')
  expect(typeof api.preferences.mail).toBe('function')
  expect(typeof api.preferences.saveMail).toBe('function')
})

// Revue du 2026-12-11 : une page réservée ou une adresse inconnue affichait « Une erreur est survenue (403) ».
it('un refus d’accès ou une adresse inconnue sans message de l’API se disent en clair ; un message de l’API reste', async () => {
  const reponse = (status, body = {}) => vi.fn().mockResolvedValue({ ok: false, status, json: async () => body })
  const avant = globalThis.fetch
  try {
    globalThis.fetch = reponse(403)
    await expect(api.admin.health()).rejects.toThrow('Restricted access: your role does not allow you to open this page or take this action.')
    globalThis.fetch = reponse(404)
    await expect(api.admin.health()).rejects.toThrow('Not found: this record or page does not exist, or no longer exists.')
    globalThis.fetch = reponse(403, { message: 'Réservé aux gestionnaires du périmètre.' })
    await expect(api.admin.health()).rejects.toThrow('Réservé aux gestionnaires du périmètre.')
  } finally { globalThis.fetch = avant }
})
