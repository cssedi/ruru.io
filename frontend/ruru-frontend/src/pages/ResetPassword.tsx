import { useActionState } from 'react'
import { Logo, ThemeToggle, SteppedBand } from '../components'
import { ForgotPassword, ResetPassword as ResetPasswordRequest } from '../services/Auth'

interface ResetState {
  error: string | null
  /** Set once the request has worked; replaces the form. */
  done: string | null
  email: string
}

interface ResetPasswordProps {
  /** Both come from the emailed link. Without them, the page asks for an email address to send one to. */
  email?: string | null
  token?: string | null
}

async function askForLink(_prev: ResetState, data: FormData): Promise<ResetState> {
  const email = String(data.get('email') ?? '').trim()
  if (!/^\S+@\S+\.\S+$/.test(email)) return { error: 'Enter an email address like thandi@example.com.', done: null, email }
  try {
    return { error: null, done: (await ForgotPassword(email)).message, email }
  } catch (err) {
    return { error: err instanceof Error ? err.message : 'Something went wrong. Try again.', done: null, email }
  }
}

async function choosePassword(email: string, token: string, data: FormData): Promise<ResetState> {
  const password = String(data.get('password') ?? '')
  const confirmPassword = String(data.get('confirmPassword') ?? '')
  if (password.length < 8) return { error: 'Use at least 8 characters.', done: null, email }
  if (password !== confirmPassword) return { error: 'Passwords don’t match. Type the same password twice.', done: null, email }
  try {
    return { error: null, done: (await ResetPasswordRequest({ email, token, password, confirmPassword })).message, email }
  } catch (err) {
    return { error: err instanceof Error ? err.message : 'Something went wrong. Try again.', done: null, email }
  }
}

/* Two steps on one page: ask for a reset link (#/forgot), then choose a new password from that link (#/reset). */
export default function ResetPassword({ email = null, token = null }: ResetPasswordProps) {
  const fromLink = email !== null && token !== null
  const [state, formAction, busy] = useActionState(
    (prev: ResetState, data: FormData) => (fromLink ? choosePassword(email, token, data) : askForLink(prev, data)),
    { error: null, done: null, email: '' },
  )

  return (
    <div className="page auth">
      <aside className="auth-panel shweshwe">
        <Logo />
        <div className="auth-greet">
          <p className="greet">Eish, it happens.</p>
          <p>Your workouts are safe. Let’s get you back in.</p>
        </div>
        <SteppedBand />
      </aside>

      <main className="auth-main">
        <div className="auth-top">
          <a className="link" href="#/login">Back to log in</a>
          <ThemeToggle />
        </div>
        <form className="auth-form" action={formAction} noValidate>
          <h1>{fromLink ? 'Choose a new password' : 'Forgot your password?'}</h1>

          {state.done ? (
            <>
              <p role="status">{state.done}</p>
              {fromLink ? (
                <a className="btn btn-primary btn-block" href="#/login">Log in</a>
              ) : (
                <p className="hint">The link works for one hour. If it doesn’t arrive, check your spam folder.</p>
              )}
            </>
          ) : (
            <>
              {state.error && <p className="field-error" id="reset-err" role="alert">{state.error}</p>}
              {fromLink ? (
                <>
                  <div className="field">
                    <label htmlFor="password">New password</label>
                    <input id="password" name="password" type="password" autoComplete="new-password" aria-describedby="pw-hint" />
                    <p className="hint" id="pw-hint">At least 8 characters.</p>
                  </div>
                  <div className="field">
                    <label htmlFor="confirmPassword">Confirm new password</label>
                    <input id="confirmPassword" name="confirmPassword" type="password" autoComplete="new-password" />
                  </div>
                </>
              ) : (
                <div className="field">
                  <label htmlFor="email">Email</label>
                  <input id="email" name="email" type="email" defaultValue={state.email} autoComplete="email" spellCheck={false} inputMode="email" placeholder="thandi@example.com" aria-describedby={state.error ? 'reset-err' : undefined} />
                </div>
              )}
              <button className="btn btn-primary btn-block" type="submit" disabled={busy}>
                {busy ? 'One moment…' : fromLink ? 'Save new password' : 'Send me a link'}
              </button>
            </>
          )}
        </form>
      </main>
    </div>
  )
}
