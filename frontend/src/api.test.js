import { expect, it, vi } from 'vitest'
import { api } from './api'

// The page tests mock `api`: a key declared twice in the real
// module (the second overwrites the first) escapes them. On 2026-10-24, `me`
// (preferences) was overwritten by `me()` (session): "My preferences" stayed empty.
it('the real api module exposes the session and the preferences, without collision', () => {
  expect(typeof api.me).toBe('function')
  expect(typeof api.preferences.mail).toBe('function')
  expect(typeof api.preferences.saveMail).toBe('function')
})

// Review of 2026-12-11: a restricted page or an unknown address showed "An error occurred (403)".
it('an access refusal or an unknown address without an API message are stated plainly; an API message stays', async () => {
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
