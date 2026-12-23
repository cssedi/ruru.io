import { useEffect, useState, type ReactElement } from 'react'
import { fmt } from './data'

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
          fill="var(--red)"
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

export function ThemeToggle() {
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
  return (
    <button
      type="button"
      className="theme-toggle"
      onClick={() => setTheme(next)}
      aria-label={`Switch to ${next} mode`}
      title={`Switch to ${next} mode`}
    >
      <svg width="20" height="20" viewBox="0 0 24 24" aria-hidden="true">
        {theme === 'dark' ? (
          <g fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round">
            <circle cx="12" cy="12" r="4.5" />
            <path d="M12 2v2.5M12 19.5V22M2 12h2.5M19.5 12H22M4.9 4.9l1.8 1.8M17.3 17.3l1.8 1.8M4.9 19.1l1.8-1.8M17.3 6.7l1.8-1.8" />
          </g>
        ) : (
          <path d="M20 14.5A8.5 8.5 0 0 1 9.5 4a8.5 8.5 0 1 0 10.5 10.5z" fill="none" stroke="currentColor" strokeWidth="2" strokeLinejoin="round" />
        )}
      </svg>
    </button>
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
