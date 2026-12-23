import { useActionState, useState } from 'react'
import { DeleteAccount as sendDelete } from '../services/Auth'
import { clearToken } from '../services/session'
import { clearDraft } from '../services/workoutDraft'

/* The last block in Settings. Asks for the password again before anything is deleted. */
export default function DeleteAccount({ onDeleted }: { onDeleted: () => void }) {
  const [open, setOpen] = useState(false)
  const [error, submit, busy] = useActionState(async (_: string | null, form: FormData) => {
    const password = String(form.get('password') ?? '')
    if (!password) return 'Enter your password.'
    try {
      await sendDelete(password)
    } catch (err) {
      return err instanceof Error ? err.message : 'Something went wrong. Try again.'
    }
    clearToken()
    clearDraft()
    onDeleted()
    return null
  }, null)

  return (
    <section className="block" aria-labelledby="settings-delete">
      <h2 id="settings-delete">Delete your account</h2>
      {!open && (
        <div className="settings-action">
          <p>This deletes your login, your workouts and everything else ruru keeps about you.</p>
          <button type="button" className="btn btn-outline btn-sm" onClick={() => setOpen(true)}>Delete my account</button>
        </div>
      )}
      {open && (
        <form className="delete-account" action={submit} noValidate>
          <p>
            This can’t be undone. Your account goes straight away, and copies in our backups are gone within 30 days.
          </p>
          <div className="field">
            <label htmlFor="delete-password">Your password</label>
            <input
              id="delete-password"
              name="password"
              type="password"
              autoComplete="current-password"
              autoFocus
              aria-invalid={!!error}
              aria-describedby={error ? 'delete-error' : undefined}
            />
            {error && <p className="field-error" id="delete-error" role="alert">{error}</p>}
          </div>
          <div className="settings-action">
            <button type="submit" className="btn btn-danger btn-sm" disabled={busy}>
              {busy ? 'Deleting…' : 'Delete it for good'}
            </button>
            <button type="button" className="btn btn-ghost btn-sm" disabled={busy} onClick={() => setOpen(false)}>Keep my account</button>
          </div>
        </form>
      )}
    </section>
  )
}
