import React, { useState } from 'react'
import { IconMoon, IconSun } from './icons'

// The initial theme is set by the script at the top of index.html, BEFORE the
// first render: decided here, it would cause a light flash when loading a
// dark session. This component only toggles the `dark` class.
const STORAGE_KEY = 's-aloha-theme'

/** `labelled`: menu line with its label (account menu, mobile drawer) instead of an icon alone. */
export default function ThemeToggle({ labelled = false }) {
  const [dark, setDark] = useState(() => document.documentElement.classList.contains('dark'))

  const toggle = () => {
    const next = !dark
    document.documentElement.classList.toggle('dark', next)
    try {
      localStorage.setItem(STORAGE_KEY, next ? 'dark' : 'light')
    } catch {
      /* storage unavailable (private browsing…) — the theme stays in memory */
    }
    setDark(next)
  }

  if (labelled) return (
    <button type="button" className="menu-item" onClick={toggle}>
      {dark ? <IconSun /> : <IconMoon />}<span>{dark ? 'Switch to light mode' : 'Switch to dark mode'}</span>
    </button>
  )
  return (
    <button type="button" className="icon-btn" onClick={toggle}
      aria-label={dark ? 'Switch to light mode' : 'Switch to dark mode'}
      title={dark ? 'Light mode' : 'Dark mode'}>
      {dark ? <IconSun /> : <IconMoon />}
    </button>
  )
}
