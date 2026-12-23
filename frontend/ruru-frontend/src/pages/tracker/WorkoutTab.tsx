import { useEffect, useState } from 'react'
import { fmt, uid } from '../../data'
import type { ICreateWorkoutRequestBody, IExercise, ISavedWorkout, Workout, WorkoutExercise, WorkoutSet } from '../../models/Workout'
import type { IPlanDay } from '../../models/TrainingPlan'
import { CreateWorkout, GetExercises } from '../../services/Workout'
import { loadDraft, saveDraft } from '../../services/workoutDraft'
import { AiPlan } from './AiPlan'
import { Picker } from './Picker'
import { WorkoutHistory } from './WorkoutHistory'
import type { TabProps } from './shared'

const EMPTY_WORKOUT: Workout = { name: 'My workout', exercises: [] }

interface WorkoutTabProps extends TabProps {
  /** Opens the AI plan on its readiness check (after answering a missing question). */
  planOpen?: boolean
}

const describe = (e: IExercise) => `${e.primaryMuscleGroup.join(', ')} · ${e.equipment}`

/** First number in a rep range like "8–10" or "30 s"; empty when there isn't one. */
const firstNumber = (reps: string) => reps.match(/\d+/)?.[0] ?? ''

/** What gets saved: only the sets that are ticked off. Throws a message for the user if one isn't filled in. */
function toRequest(workout: Workout): ICreateWorkoutRequestBody {
  const exercises = workout.exercises
    .map((ex) => ({
      exerciseId: ex.exerciseId,
      sets: ex.sets.flatMap((s, i) => {
        if (!s.done) return []
        const reps = Number(s.reps)
        if (!Number.isInteger(reps) || reps < 1) throw new Error(`Enter the reps for set ${i + 1} of ${ex.name}.`)
        return [{ weight: Number(s.kg) || 0, reps }]
      }),
    }))
    .filter((ex) => ex.sets.length > 0)
  return { name: workout.name.trim() || EMPTY_WORKOUT.name, exercises }
}

/** The Workout tab: the optional AI plan, the log for one training session, then past workouts. */
export function WorkoutTab({ active, notify, planOpen = false }: WorkoutTabProps) {
  const [workout, setWorkout] = useState<Workout>(() => loadDraft() ?? EMPTY_WORKOUT)
  const [catalogue, setCatalogue] = useState<IExercise[] | null>(null)
  const [picking, setPicking] = useState(false)
  const [saving, setSaving] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [lastSaved, setLastSaved] = useState<ISavedWorkout | null>(null)
  const done = workout.exercises.flatMap((e) => e.sets).filter((s) => s.done)
  const volume = done.reduce((a, s) => a + (Number(s.kg) || 0) * (Number(s.reps) || 0), 0)

  useEffect(() => saveDraft(workout), [workout])

  async function openPicker() {
    setError(null)
    setPicking(true)
    if (catalogue) return
    try {
      setCatalogue(await GetExercises())
    } catch {
      setPicking(false)
      setError('We couldn’t load the exercises. Check your connection and try again.')
    }
  }

  async function finish() {
    setSaving(true)
    setError(null)
    try {
      const saved = await CreateWorkout(toRequest(workout))
      setLastSaved(saved)
      setWorkout(EMPTY_WORKOUT)
      notify(`${saved.name} saved: ${done.length} ${done.length === 1 ? 'set' : 'sets'}, ${fmt(volume)} kg. Sharp sharp!`)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'We couldn’t save your workout. Try again.')
    } finally {
      setSaving(false)
    }
  }

  const updateEx = (key: string, fn: (e: WorkoutExercise) => WorkoutExercise) =>
    setWorkout((w) => ({ ...w, exercises: w.exercises.map((e) => (e.key === key ? fn(e) : e)) }))
  const updateSet = (exKey: string, setKey: string, patch: Partial<WorkoutSet>) =>
    updateEx(exKey, (e) => ({ ...e, sets: e.sets.map((s) => (s.key === setKey ? { ...s, ...patch } : s)) }))

  function removeExercise(ex: WorkoutExercise) {
    const prev = workout
    setWorkout((w) => ({ ...w, exercises: w.exercises.filter((e) => e.key !== ex.key) }))
    notify(`Removed ${ex.name}.`, () => setWorkout(prev))
  }

  function startFromPlan(day: IPlanDay) {
    const prev = workout
    setWorkout({
      name: `${day.day}: ${day.name}`,
      exercises: day.exercises.map((e) => ({
        key: uid(),
        exerciseId: e.exerciseId,
        name: e.name,
        detail: `Target ${e.reps}${e.intensity ? ` · ${e.intensity}` : ''}`,
        sets: Array.from({ length: Math.max(1, e.sets) }, () => ({ key: uid(), kg: '', reps: firstNumber(e.reps), done: false })),
      })),
    })
    notify(`Loaded ${day.name}. Fill in your weights as you go.`, () => setWorkout(prev))
    document.getElementById('wname')?.scrollIntoView({ behavior: 'smooth', block: 'start' })
  }

  return (
    <section className="panel workout-panel" aria-labelledby="workout-h" hidden={!active}>
      <AiPlan open={planOpen} notify={notify} onStart={startFromPlan} />

      <div className="panel-head">
        <h2 id="workout-h" className="panel-title">Workout</h2>
        <label className="sr-only" htmlFor="wname">Workout name</label>
        <input
          id="wname"
          className="title-input"
          value={workout.name}
          onChange={(e) => setWorkout((w) => ({ ...w, name: e.target.value }))}
          autoComplete="off"
        />
        <dl className="stats">
          <div><dt>Volume</dt><dd>{fmt(volume)} kg</dd></div>
          <div><dt>Sets done</dt><dd>{done.length}</dd></div>
          <div><dt>Lifts</dt><dd>{workout.exercises.length}</dd></div>
        </dl>
      </div>

      {workout.exercises.length === 0 && !picking && (
        <p className="empty">No lifts yet. Add your first one to start logging sets.</p>
      )}

      {workout.exercises.map((ex) => (
        <article className="block" key={ex.key}>
          <header className="block-head">
            <div>
              <h3>{ex.name}</h3>
              <p className="muted">{ex.detail}</p>
            </div>
            <button type="button" className="icon-btn" onClick={() => removeExercise(ex)} aria-label={`Remove ${ex.name}`}>
              <svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true"><path d="M6 6l12 12M18 6L6 18" stroke="currentColor" strokeWidth="2" strokeLinecap="round" /></svg>
            </button>
          </header>
          <table className="sets">
            <thead>
              <tr>
                <th scope="col">Set</th>
                <th scope="col">kg</th>
                <th scope="col">Reps</th>
                <th scope="col"><span className="sr-only">Done</span></th>
              </tr>
            </thead>
            <tbody>
              {ex.sets.map((s, i) => (
                <tr key={s.key} className={s.done ? 'done' : ''}>
                  <td>{i + 1}</td>
                  <td>
                    <input type="number" inputMode="decimal" min="0" step="2.5" value={s.kg} aria-label={`Set ${i + 1} weight in kg`} onChange={(e) => updateSet(ex.key, s.key, { kg: e.target.value })} />
                  </td>
                  <td>
                    <input type="number" inputMode="numeric" min="0" value={s.reps} aria-label={`Set ${i + 1} reps`} onChange={(e) => updateSet(ex.key, s.key, { reps: e.target.value })} />
                  </td>
                  <td>
                    <label className="check">
                      <input type="checkbox" checked={s.done} onChange={(e) => updateSet(ex.key, s.key, { done: e.target.checked })} />
                      <span className="tick" aria-hidden="true" />
                      <span className="sr-only">Mark set {i + 1} done</span>
                    </label>
                  </td>
                </tr>
              ))}
              </tbody>
            </table>
            <button
              type="button"
              className="btn btn-ghost btn-sm"
              onClick={() =>
                updateEx(ex.key, (e) => {
                  const last: Pick<WorkoutSet, 'kg' | 'reps'> = e.sets[e.sets.length - 1] ?? { kg: '', reps: 8 }
                  return { ...e, sets: [...e.sets, { key: uid(), kg: last.kg, reps: last.reps, done: false }] }
                })
              }
            >
              Add set
            </button>
          </article>
      ))}

      {picking && !catalogue && <p className="empty" role="status">Loading exercises…</p>}
      {picking && catalogue && (
        <Picker
          label="Search lifts"
          options={catalogue}
          describe={describe}
          onClose={() => setPicking(false)}
          onPick={(id) => {
            const picked = catalogue.find((e) => e.id === id)
            if (picked) {
              const added = { key: uid(), exerciseId: id, name: picked.name, detail: describe(picked), sets: [{ key: uid(), kg: '', reps: 8, done: false }] }
              setWorkout((w) => ({ ...w, exercises: [...w.exercises, added] }))
            }
            setPicking(false)
          }}
        />
      )}
      {!picking && <button type="button" className="btn btn-outline btn-block" onClick={openPicker}>Add lift</button>}

      {error && <p className="field-error" role="alert">{error}</p>}

      <button
        type="button"
        className="btn btn-primary btn-block"
        disabled={done.length === 0 || saving}
        onClick={finish}
      >
        {saving ? 'Saving…' : 'Finish workout'}
      </button>
      {done.length === 0 && <p className="hint center">Tick off at least one set to finish.</p>}

      <WorkoutHistory added={lastSaved} notify={notify} />
    </section>
  )
}
