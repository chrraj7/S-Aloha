import { readFileSync } from 'node:fs'
import { resolve } from 'node:path'
import { expect, it } from 'vitest'

// #958 : comment nginx sert les fichiers de l'interface. Lecture du fichier, bloc par bloc ;
// l'essai réel (nginx lancé sur ce fichier) est décrit dans le journal de la correction.
const conf = readFileSync(resolve(process.cwd(), 'nginx.conf'), 'utf8')
const block = (head) => {
  const start = conf.indexOf(head)
  expect(start, `bloc « ${head} » absent`).toBeGreaterThan(-1)
  return conf.slice(start, conf.indexOf('}', start))
}

it("un ancien fichier de l'interface répond 404, pas la page HTML, et se garde en cache", () => {
  const assets = block('location /assets/ {')
  expect(assets).toMatch(/try_files \$uri =404;/)
  expect(assets).toMatch(/expires 1y;/)
})

it("la page d'accueil se revalide à chaque chargement, pour prendre les fichiers d'une nouvelle version", () => {
  expect(block('location = /index.html {')).toMatch(/expires -1;/)
})

it("les fichiers de l'interface sont compressés, jamais les réponses de l'API ni du serveur MCP", () => {
  for (const head of ['location /assets/ {', 'location = /index.html {', 'location / {'])
    expect(block(head)).toMatch(/gzip on;/)
  for (const head of ['location /api/attachments {', 'location /api/ {', 'location = /mcp {'])
    expect(block(head)).not.toMatch(/gzip/)
  // Aucun « gzip on » hors des blocs : il vaudrait aussi pour l'API.
  expect(conf.split('location')[0]).not.toMatch(/gzip on/)
})

it("les en-têtes de sécurité restent hérités : aucun add_header dans les blocs de l'interface", () => {
  for (const head of ['location /assets/ {', 'location = /index.html {', 'location / {'])
    expect(block(head)).not.toMatch(/add_header/)
})
