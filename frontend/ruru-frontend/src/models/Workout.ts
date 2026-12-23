/** One entry of the API's exercise catalogue. */
export interface IExercise {
  id: string
  name: string
  equipment: string
  primaryMuscleGroup: string[]
}

// The workout being logged. It lives in the browser until it's finished.

export interface WorkoutSet {
  key: string
  /** Kept as entered so the input can be cleared while typing. */
  kg: number | string
  reps: number | string
  done: boolean
}

export interface WorkoutExercise {
  key: string
  exerciseId: string
  name: string
  /** Shown under the name: the muscles and equipment, or the target from a plan. */
  detail: string
  sets: WorkoutSet[]
}

export interface Workout {
  name: string
  exercises: WorkoutExercise[]
}

// Finished workouts, as the API saves them.

export interface ISavedSet {
  /** In kg. 0 for bodyweight. */
  weight: number
  reps: number
}

export interface ICreateWorkoutRequestBody {
  name: string
  exercises: { exerciseId: string; sets: ISavedSet[] }[]
}

export interface ISavedWorkout {
  id: string
  name: string
  date: string
  exercises: { exerciseId: string; name: string; sets: ISavedSet[] }[]
}
