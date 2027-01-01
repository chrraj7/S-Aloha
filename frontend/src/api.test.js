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
    await expect(api.admin.health()).rejects.toThrow('Accès réservé : votre rôle ne permet pas d’ouvrir cette page ou de faire cette action.')
    globalThis.fetch = reponse(404)
    await expect(api.admin.health()).rejects.toThrow('Introuvable : cette fiche ou cette page n’existe pas, ou plus.')
    globalThis.fetch = reponse(403, { message: 'Réservé aux gestionnaires du périmètre.' })
    await expect(api.admin.health()).rejects.toThrow('Réservé aux gestionnaires du périmètre.')
  } finally { globalThis.fetch = avant }
})

// #933 : la version lue (ETag) repart en If-Match avec la modification, et celle que rend la modification la remplace.
it('renvoie la version lue de la fiche avec sa modification', async () => {
  const sent = []
  const suite = ['"41"', '"42"', null]
  const avant = globalThis.fetch
  try {
    globalThis.fetch = vi.fn(async (url, options) => {
      sent.push([url, options.method ?? 'GET', options.headers['If-Match']])
      const etag = suite.shift()
      return { ok: true, status: 200, headers: new Headers(etag ? { ETag: etag } : {}), json: async () => ({ id: 7 }) }
    })
    await api.incidents.get(7)
    await api.incidents.update(7, { title: 'x' })
    await api.incidents.update(7, { title: 'y' })
    await api.incidents.update(7, { title: 'z' })
    expect(sent.slice(1)).toEqual([['/api/incidents/7', 'PUT', '"41"'], ['/api/incidents/7', 'PUT', '"42"'], ['/api/incidents/7', 'PUT', undefined]])
  } finally { globalThis.fetch = avant }
})

it('une action sur la fiche oublie sa version : la modification suivante part sans If-Match', async () => {
  const sent = []
  const avant = globalThis.fetch
  try {
    globalThis.fetch = vi.fn(async (url, options) => {
      sent.push([url, options.headers['If-Match']])
      return { ok: true, status: 200, headers: new Headers({ ETag: '"9"' }), json: async () => ({}) }
    })
    await api.requests.get(3)
    await api.requests.requalify(3, { target: 'change', reason: 'r' })
    await api.requests.update(3, { title: 'x' })
    expect(sent.at(-1)).toEqual(['/api/requests/3', undefined])
  } finally { globalThis.fetch = avant }
})

it('un refus 409 de l’API (fiche modifiée depuis la lecture) garde son message', async () => {
  const avant = globalThis.fetch
  try {
    globalThis.fetch = vi.fn().mockResolvedValue({ ok: false, status: 409, json: async () => ({ message: 'INC-2027-0001 a été modifié depuis votre lecture : rechargez la fiche, puis reprenez votre saisie.' }) })
    await expect(api.incidents.update(8, { title: 'x' })).rejects.toThrow('modifié depuis votre lecture')
  } finally { globalThis.fetch = avant }
})
