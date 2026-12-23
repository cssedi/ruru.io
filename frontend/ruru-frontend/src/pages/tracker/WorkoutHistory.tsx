import { useEffect, useState } from 'react'
import { fmt } from '../../data'
import type { ISavedSet, ISavedWorkout } from '../../models/Workout'
import { DeleteWorkout, GetWorkouts, WORKOUT_PAGE_SIZE } from '../../services/Workout'
import type { Notify } from './shared'

interface WorkoutHistoryProps {
  /** A workout that was just saved; the list reloads to include it. */
  added: ISavedWorkout | null
  notify: Notify
}

const day = new Intl.DateTimeFormat('en-ZA', { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' })
const setText = (s: ISavedSet) => (s.weight > 0 ? `${s.weight} kg × ${s.reps}` : `${s.reps} reps`)

/** Past workouts, newest first. Owns the list; each entry opens to show its sets. */
export function WorkoutHistory({ added, notify }: WorkoutHistoryProps) {
  const [workouts, setWorkouts] = useState<ISavedWorkout[] | null>(null)
  const [hasMore, setHasMore] = useState(false)
  const [confirming, setConfirming] = useState<string | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let cancelled = false
    GetWorkouts()
      .then((page) => {
        if (cancelled) return
        setWorkouts(page)
        setHasMore(page.length === WORKOUT_PAGE_SIZE)
        setError(null)
      })
      .catch(() => !cancelled && setError('We couldn’t load your past workouts. Refresh to try again.'))
    return () => {
      cancelled = true
    }
  }, [added])

  async function run(task: () => Promise<void>) {
    setBusy(true)
    setError(null)
    try {
      await task()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Something went wrong. Try again.')
    } finally {
      setBusy(false)
    }
  }

  const showOlder = () =>
    run(async () => {
      const page = await GetWorkouts(workouts?.at(-1)?.date)
      setWorkouts((ws) => [...(ws ?? []), ...page])
      setHasMore(page.length === WORKOUT_PAGE_SIZE)
    })

  const remove = (workout: ISavedWorkout) =>
    run(async () => {
      await DeleteWorkout(workout.id)
      setWorkouts((ws) => ws?.filter((w) => w.id !== workout.id) ?? null)
      notify(`Deleted ${workout.name}.`)
    })

  return (
    <section className="history" aria-labelledby="history-h">
      <h2 id="history-h">Past workouts</h2>
      {error && <p className="field-error" role="alert">{error}</p>}
      {workouts?.length === 0 && <p className="empty">Nothing here yet. Your first finished workout will show up here.</p>}

      {workouts?.map((w) => {
        const sets = w.exercises.flatMap((e) => e.sets)
        const volume = sets.reduce((total, s) => total + s.weight * s.reps, 0)
        return (
          <details className="block" key={w.id}>
            <summary>
              <span className="history-name">{w.name}</span>
              <span className="muted">
                {day.format(new Date(w.date))} · {sets.length} {sets.length === 1 ? 'set' : 'sets'} · {fmt(volume)} kg
              </span>
            </summary>
            <dl>
              {w.exercises.map((e, i) => (
                <div key={i}>
                  <dt>{e.name}</dt>
                  <dd>{e.sets.map(setText).join(', ')}</dd>
                </div>
              ))}
            </dl>
            {confirming === w.id ? (
              <p className="history-actions">
                Delete this workout for good?
                <button type="button" className="btn btn-outline btn-sm" disabled={busy} onClick={() => remove(w)}>Delete</button>
                <button type="button" className="btn btn-ghost btn-sm" disabled={busy} onClick={() => setConfirming(null)}>Keep it</button>
              </p>
            ) : (
              <button type="button" className="link small" onClick={() => setConfirming(w.id)}>Delete workout</button>
            )}
          </details>
        )
      })}

      {hasMore && (
        <button type="button" className="btn btn-ghost btn-block" disabled={busy} onClick={showOlder}>Show older workouts</button>
      )}
    </section>
  )
}
