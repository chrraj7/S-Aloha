import React, { useEffect, useMemo, useRef, useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { api } from '../../api'
import { hrefOf } from '../itemTypes'
import { REFERENCE, destinations, fold } from '../navigation'
import { useNavMemory } from '../navMemory'
import useFocusTrap from '../useFocusTrap'
import { confirmLeave } from '../unsavedGuard'
import { IconClock, IconConsole, IconPlus, IconSearch, NAV_ICONS } from './icons'

/** Options de la palette, dans l'ordre : fiche par sa référence, récents, pages, créations. */
function optionsFor(query, all, recent, creations, features) {
  const key = fold(query)
  const out = []
  if (REFERENCE.test(query)) out.push({ group: 'Fiche', kind: 'reference', label: 'Ouvrir ' + query.toUpperCase(), hint: 'par sa référence', icon: IconSearch })
  if (!key) recent.forEach((r) => out.push({ group: 'Récents', href: r.href, label: r.label, hint: r.reference, icon: IconClock }))
  all.filter((d) => !key || fold(d.label + ' ' + d.path).includes(key)).slice(0, key ? 8 : 6)
    .forEach((d) => out.push({ group: 'Aller à', href: d.href, label: d.label, hint: d.path, icon: NAV_ICONS[d.icon] ?? IconConsole,
      assisted: d.assisted && features.has(d.assisted) }))
  creations.filter((c) => !key || fold('nouveau creer ' + c.label).includes(key)).slice(0, key ? 5 : 3)
    .forEach((c) => out.push({ group: 'Créer', href: c.href, label: c.label, icon: IconPlus,
      assisted: c.assisted && features.has(c.assisted) }))
  return out
}

/**
 * NAV-03 : palette « Aller à » (Ctrl K). Elle trouve une page du menu (rôle et
 * fonctionnalités compris), une fiche récente, une création permise, et ouvre une
 * fiche par sa référence (`GET /api/links/resolve`, bornée aux périmètres de
 * l'utilisateur). Fenêtre modale : Échap ou un clic à côté la ferment.
 */
export default function CommandPalette({ tree, creations, features, onClose }) {
  const nav = useNavigate()
  const { recent } = useNavMemory()
  const [q, setQ] = useState('')
  const [active, setActive] = useState(0)
  const [error, setError] = useState('')
  const [busy, setBusy] = useState(false)
  const input = useRef(null)
  useEffect(() => { input.current?.focus() }, [])

  const all = useMemo(() => destinations(tree), [tree])
  const query = q.trim()
  const options = optionsFor(query, all, recent, creations, features)
  const current = Math.min(active, Math.max(options.length - 1, 0))

  const choose = (o) => {
    if (!o || busy) return
    // Saisie non enregistrée sur une fiche : confirmer avant de la quitter (F15, constat 39).
    if (!confirmLeave()) return
    if (o.kind === 'reference') {
      setBusy(true)
      setError('')
      api.links.resolve(query)
        .then((r) => { onClose(); nav(hrefOf(r.type, r.id)) })
        .catch(() => setError(`Aucune fiche « ${query.toUpperCase()} » dans vos périmètres.`))
        .finally(() => setBusy(false))
      return
    }
    onClose()
    nav(o.href)
  }

  const box = useRef(null)
  useFocusTrap(box)

  const onKey = (e) => {
    if (e.key === 'Escape') { e.preventDefault(); onClose() }
    else if (e.key === 'ArrowDown' && options.length) { e.preventDefault(); setActive((current + 1) % options.length) }
    else if (e.key === 'ArrowUp' && options.length) { e.preventDefault(); setActive((current - 1 + options.length) % options.length) }
    else if (e.key === 'Enter') { e.preventDefault(); choose(options[current]) }
  }

  let group = null
  return (
    <div className="palette-backdrop" onMouseDown={(e) => { if (e.target === e.currentTarget) onClose() }}>
      <div ref={box} className="palette" role="dialog" aria-modal="true" aria-label="Aller à">
        <div className="palette-input">
          <IconSearch />
          <input ref={input} type="text" role="combobox" aria-expanded="true" aria-controls="palette-list" aria-autocomplete="list"
            aria-activedescendant={options.length ? 'palette-option-' + current : undefined}
            aria-label="Aller à une page, une fiche ou une création" placeholder="Aller à une page, une fiche (INC-2026-0007)…"
            autoComplete="off" spellCheck="false" value={q}
            onChange={(e) => { setQ(e.target.value); setActive(0); setError('') }} onKeyDown={onKey} />
          <kbd>Échap</kbd>
        </div>
        {error && <p className="palette-error" role="alert">{error}</p>}
        <ul id="palette-list" className="palette-list" role="listbox" aria-label="Résultats">
          {options.map((o, i) => {
            const head = o.group !== group ? <li key={'g-' + o.group} role="presentation" className="palette-group"><span className="dot" />{o.group}</li> : null
            group = o.group
            const Icon = o.icon
            return [head,
              <li key={o.group + (o.href ?? o.label)} id={'palette-option-' + i} role="option" aria-selected={i === current}
                className={'palette-option' + (i === current ? ' active' : '')} onMouseMove={() => i !== current && setActive(i)} onClick={() => choose(o)}>
                <Icon size={16} />
                <span className="palette-label">{o.label}</span>
                {o.hint && <span className="palette-hint">{o.hint}</span>}
                {o.assisted && <span className="nav-pill">Assisté</span>}
              </li>]
          })}
          {options.length === 0 && <li role="presentation" className="palette-empty">Aucun résultat. Une référence (INC-2026-0007) ouvre directement sa fiche.</li>}
        </ul>
        <div className="palette-foot" aria-hidden="true"><span>↑ ↓ choisir</span><span>Entrée ouvrir</span><span>Ctrl K depuis n’importe quelle page</span></div>
      </div>
    </div>
  )
}
