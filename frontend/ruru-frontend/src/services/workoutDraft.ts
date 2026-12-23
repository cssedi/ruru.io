import type { Workout } from '../models/Workout'

// The unfinished workout, kept in this browser so a refresh or a closed tab at the gym doesn't lose it.
// Storage can be blocked or hold an older shape; then the workout just starts empty.
const KEY = 'ruru-workout-draft'

export function loadDraft(): Workout | null {
  try {
    const draft = JSON.parse(localStorage.getItem(KEY) ?? 'null') as Workout | null
    return draft && Array.isArray(draft.exercises) ? draft : null
  } catch {
    return null
  }
}

export function saveDraft(workout: Workout): void {
  try {
    localStorage.setItem(KEY, JSON.stringify(workout))
  } catch {
    /* storage unavailable: the workout lasts until the page is closed */
  }
}

export function clearDraft(): void {
  try {
    localStorage.removeItem(KEY)
  } catch {
    /* storage unavailable */
  }
}
