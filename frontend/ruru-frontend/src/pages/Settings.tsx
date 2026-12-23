import { useEffect, useState } from 'react'
import { AppMenu, Logo, SteppedBand } from '../components'
import { EMPTY_ANSWERS, type IOnboardingStatus } from '../models/Onboarding'
import type { IPlanReadiness } from '../models/TrainingPlan'
import { SECTIONS, answerText } from '../onboarding/questions'
import { GetOnboardingStatus, WithdrawConsent } from '../services/Onboarding'
import { GetPlanReadiness, WithdrawAiConsent } from '../services/TrainingPlan'
import DeleteAccount from './DeleteAccount'

const questionLink = (key: string) => `#/welcome?edit=${key}&return=${encodeURIComponent('#/settings')}`

/* What ruru knows about you, with a link to change each answer, and both consents. */
export default function Settings() {
  const [status, setStatus] = useState<IOnboardingStatus | null>(null)
  const [plan, setPlan] = useState<IPlanReadiness | null>(null)
  const [confirming, setConfirming] = useState(false)
  const [deleted, setDeleted] = useState(false)
  const [busy, setBusy] = useState(false)
  const [message, setMessage] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    Promise.all([GetOnboardingStatus(), GetPlanReadiness()])
      .then(([onboarding, readiness]) => {
        setStatus(onboarding)
        setPlan(readiness)
      })
      .catch(() => setError('We couldn’t load your settings. Refresh to try again.'))
  }, [])

  async function run(task: () => Promise<string>) {
    setBusy(true)
    setError(null)
    setMessage(null)
    try {
      setMessage(await task())
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Something went wrong. Try again.')
    } finally {
      setBusy(false)
    }
  }

  const withdraw = () =>
    run(async () => {
      setStatus(await WithdrawConsent())
      setConfirming(false)
      return 'Your details have been deleted.'
    })

  const stopAi = () =>
    run(async () => {
      setPlan(await WithdrawAiConsent())
      return 'ruru won’t send your details to the AI again unless you agree.'
    })

  const answers = { ...EMPTY_ANSWERS, ...status?.answers }

  if (deleted) {
    return (
      <div className="page">
        <header className="topbar app-bar">
          <Logo href="#/" />
        </header>
        <SteppedBand />
        <main className="settings">
          <h1 role="status">Your account has been deleted</h1>
          <p>Thanks for training with ruru. You can sign up again whenever you like.</p>
          <a className="btn btn-primary settings-home" href="#/">Go to the home page</a>
        </main>
      </div>
    )
  }

  return (
    <div className="page">
      <header className="topbar app-bar">
        <Logo href="#/app" />
        <AppMenu current="settings" />
      </header>
      <SteppedBand />

      <main className="settings">
        <h1>Settings</h1>
        {message && <p role="status">{message}</p>}
        {error && <p className="field-error" role="alert">{error}</p>}
        {!status && !error && <p className="muted">Loading…</p>}

        {status && (
          <>
            {!status.hasConsent && (
              <p className="hint">You’ll be asked to agree to the health-information notice before your first answer is saved.</p>
            )}
            {SECTIONS.map((section) => (
              <section className="block" key={section.id} aria-labelledby={`settings-${section.id}`}>
                <h2 id={`settings-${section.id}`}>{section.title}</h2>
                <dl className="readiness-list">
                  {section.questions.map((q) => {
                    const text = answerText(q, answers)
                    return (
                      <div key={q.key}>
                        <dt>{q.title}</dt>
                        <dd>
                          {text}
                          <a className="link small" href={questionLink(q.key)} aria-label={`${text ? 'Change' : 'Answer'}: ${q.title}`}>
                            {text ? 'Change' : 'Answer'}
                          </a>
                        </dd>
                      </div>
                    )
                  })}
                </dl>
              </section>
            ))}

            <section className="block" aria-labelledby="settings-privacy">
              <h2 id="settings-privacy">Privacy</h2>
              {plan?.hasAiConsent && (
                <div className="settings-action">
                  <p>You’ve agreed to ruru sending your training details to an AI service to write plans.</p>
                  <button type="button" className="btn btn-outline btn-sm" disabled={busy} onClick={stopAi}>Stop using AI</button>
                </div>
              )}
              {!status.hasConsent && <p>ruru isn’t keeping any health details about you.</p>}
              {status.hasConsent && !confirming && (
                <div className="settings-action">
                  <p>You’ve agreed to ruru keeping the details above. You can take that back at any time.</p>
                  <button type="button" className="btn btn-outline btn-sm" onClick={() => setConfirming(true)}>Delete my details</button>
                </div>
              )}
              {status.hasConsent && confirming && (
                <div className="settings-action">
                  <p>Delete every answer above for good? Your saved workouts stay.</p>
                  <button type="button" className="btn btn-primary btn-sm" disabled={busy} onClick={withdraw}>Yes, delete them</button>
                  <button type="button" className="btn btn-ghost btn-sm" disabled={busy} onClick={() => setConfirming(false)}>Keep them</button>
                </div>
              )}
            </section>
          </>
        )}
        <DeleteAccount onDeleted={() => setDeleted(true)} />
      </main>
    </div>
  )
}
