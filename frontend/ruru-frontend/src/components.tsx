import { useEffect, useRef, useState, type ReactElement } from 'react'
import { fmt } from './data'
import { clearToken } from './services/session'
import { clearDraft } from './services/workoutDraft'

export type Theme = 'light' | 'dark'
export type Tone = 'k' | 'p' | 'c' | 'f'

/* The potjie-bell: a kettlebell that is also a three-legged potjie, next to the name.
   The colours are CSS variables so the logo works on light, dark and indigo backgrounds. */
export function Logo({ href = '#/' }: { href?: string }) {
  return (
    <a className="logo" href={href} aria-label="ruru home">
      <svg viewBox="36 0 662 256" aria-hidden="true">
        <g fill="var(--logo-pot)">
          <path d="M66 184H98L90 238H70ZM112 200H144L138 244H118ZM158 184H190L186 238H166Z" />
          <path d="M43.6 126H212.4A85 85 0 1 1 43.6 126Z" />
        </g>
        <path
          fill="var(--logo-lid)"
          fillRule="evenodd"
          d="M53.8 112A80 80 0 0 1 74 82.5V50A38 38 0 0 1 112 12H144A38 38 0 0 1 182 50V82.5A80 80 0 0 1 202.2 112ZM100 70H156V52A14 14 0 0 0 142 38H114A14 14 0 0 0 100 52Z"
        />
        <path
          fill="currentColor"
          transform="translate(256 0)"
          d="M0 128 A56 56 0 0 1 56 72 H62 A21 21 0 0 1 62 114 H56 A14 14 0 0 0 42 128 V178 A21 21 0 0 1 0 178Z M97 91 A21 21 0 0 1 139 91 V143 A15 15 0 0 0 169 143 V91 A21 21 0 0 1 211 91 V143 A57 57 0 0 1 97 143Z M227 128 A56 56 0 0 1 283 72 H289 A21 21 0 0 1 289 114 H283 A14 14 0 0 0 269 128 V178 A21 21 0 0 1 227 178Z M324 91 A21 21 0 0 1 366 91 V143 A15 15 0 0 0 396 143 V91 A21 21 0 0 1 438 91 V143 A57 57 0 0 1 324 143Z"
        />
      </svg>
    </a>
  )
}

function readTheme(): Theme {
  try {
    const saved = localStorage.getItem('ruru-theme')
    if (saved === 'light' || saved === 'dark') return saved
  } catch {
    /* storage unavailable */
  }
  return window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light'
}

/** The current theme, applied to the page and remembered on this device. */
function useTheme(): [next: Theme, toggle: () => void] {
  const [theme, setTheme] = useState<Theme>(readTheme)

  useEffect(() => {
    const root = document.documentElement
    root.dataset.theme = theme
    root.style.colorScheme = theme
    const bg = getComputedStyle(root).getPropertyValue('--bg').trim()
    document.querySelector('meta[name="theme-color"]')?.setAttribute('content', bg)
    try {
      localStorage.setItem('ruru-theme', theme)
    } catch {
      /* storage unavailable */
    }
  }, [theme])

  const next: Theme = theme === 'dark' ? 'light' : 'dark'
  return [next, () => setTheme(next)]
}

export function ThemeToggle() {
  const [next, toggle] = useTheme()
  return (
    <button
      type="button"
      className="theme-toggle"
      onClick={toggle}
      aria-label={`Switch to ${next} mode`}
      title={`Switch to ${next} mode`}
    >
      <ThemeIcon next={next} />
    </button>
  )
}

/** The theme you'd switch to: a sun for light, a moon for dark. */
function ThemeIcon({ next }: { next: Theme }) {
  return (
    <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true">
      {next === 'light' ? (
        <g fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round">
          <circle cx="12" cy="12" r="4.5" />
          <path d="M12 2v2.5M12 19.5V22M2 12h2.5M19.5 12H22M4.9 4.9l1.8 1.8M17.3 17.3l1.8 1.8M4.9 19.1l1.8-1.8M17.3 6.7l1.8-1.8" />
        </g>
      ) : (
        <path d="M20 14.5A8.5 8.5 0 0 1 9.5 4a8.5 8.5 0 1 0 10.5 10.5z" fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round" />
      )}
    </svg>
  )
}

/** Also drops the unfinished workout, so the next person on this device doesn't see it. */
function logOut() {
  clearToken()
  clearDraft()
}

const ICONS = {
  workouts: 'M6 7v10M3 9.5v5M18 7v10M21 9.5v5M6 12h12',
  settings: 'M4 7h9M19 7h1M4 17h1M11 17h9M16 4.5v5M8 14.5v5',
  logOut: 'M10 4H5v16h5M14 8l4 4-4 4M18 12H9',
}

function MenuIcon({ d }: { d: string }) {
  return (
    <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true">
      <path d={d} fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" />
    </svg>
  )
}

/** The signed-in menu: everything that isn't logging a workout. Closes on a choice, Escape or a tap outside. */
export function AppMenu({ current }: { current: 'workouts' | 'settings' }) {
  const [open, setOpen] = useState(false)
  const [next, toggleTheme] = useTheme()
  const root = useRef<HTMLElement>(null)
  const button = useRef<HTMLButtonElement>(null)

  useEffect(() => {
    if (!open) return
    const onPointer = (e: PointerEvent) => {
      if (!root.current?.contains(e.target as Node)) setOpen(false)
    }
    const onKey = (e: KeyboardEvent) => {
      if (e.key !== 'Escape') return
      setOpen(false)
      button.current?.focus()
    }
    document.addEventListener('pointerdown', onPointer)
    document.addEventListener('keydown', onKey)
    return () => {
      document.removeEventListener('pointerdown', onPointer)
      document.removeEventListener('keydown', onKey)
    }
  }, [open])

  const close = () => setOpen(false)

  return (
    <nav className="menu" aria-label="Main" ref={root}>
      <button
        ref={button}
        type="button"
        className="theme-toggle"
        aria-expanded={open}
        aria-controls="app-menu"
        aria-label="Menu"
        onClick={() => setOpen((o) => !o)}
      >
        <MenuIcon d={open ? 'M6 6l12 12M18 6L6 18' : 'M4 7h16M4 12h16M4 17h16'} />
      </button>
      {open && (
        <ul id="app-menu" className="menu-list">
          <li>
            <a href="#/app" onClick={close} aria-current={current === 'workouts' ? 'page' : undefined}><MenuIcon d={ICONS.workouts} />Workouts</a>
          </li>
          <li>
            <a href="#/settings" onClick={close} aria-current={current === 'settings' ? 'page' : undefined}><MenuIcon d={ICONS.settings} />Settings</a>
          </li>
          <li>
            <button type="button" onClick={toggleTheme}><ThemeIcon next={next} />{next === 'dark' ? 'Dark mode' : 'Light mode'}</button>
          </li>
          <li>
            <a href="#/" onClick={logOut}><MenuIcon d={ICONS.logOut} />Log out</a>
          </li>
        </ul>
      )}
    </nav>
  )
}

/* A strand of beads as a progress meter. 20 beads, grouped in fives by a
   small white spacer bead, so each group is a quarter of the target. */
interface BeadStringProps {
  label: string
  value: number
  target: number
  unit?: string
  tone: Tone
  beads?: number
}

export function BeadString({ label, value, target, unit = 'g', tone, beads = 20 }: BeadStringProps) {
  const ratio = target ? value / target : 0
  const filled = Math.min(beads, Math.round(ratio * beads))
  const over = value > target
  const items: ReactElement[] = []
  for (let i = 0; i < beads; i++) {
    if (i > 0 && i % 5 === 0) items.push(<span key={`s${i}`} className="bead spacer" />)
    items.push(<span key={i} className={i < filled ? 'bead on' : 'bead'} />)
  }
  return (
    <div className={`strand tone-${tone}`}>
      <div className="strand-head">
        <span className="strand-label">{label}</span>
        <span className="strand-value">
          <b>{fmt(value)}</b> / {fmt(target)}
          {unit && ` ${unit}`}
          {over && <span className="over">, {fmt(value - target)} over</span>}
        </span>
      </div>
      <div
        className="beads"
        role="meter"
        aria-label={label}
        aria-valuemin={0}
        aria-valuemax={target}
        aria-valuenow={Math.round(value)}
        aria-valuetext={`${fmt(value)} of ${fmt(target)} ${unit}`}
      >
        {items}
      </div>
    </div>
  )
}

/* Thin stepped band in Ndebele-style colour blocks, used as a border. */
export function SteppedBand() {
  return <div className="stepped-band" aria-hidden="true" />
}
