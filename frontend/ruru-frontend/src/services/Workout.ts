import type { ICreateWorkoutRequestBody, IExercise, ISavedWorkout } from '../models/Workout'
import { deleteJson, getJson, postJson } from './http'

/** How many workouts the API returns at a time (WorkoutService.PageSize). */
export const WORKOUT_PAGE_SIZE = 20

export function GetExercises(): Promise<IExercise[]> {
  return getJson<IExercise[]>('/exercise')
}

/** Newest first. Pass the last workout's date to get the ones before it. */
export function GetWorkouts(before?: string): Promise<ISavedWorkout[]> {
  return getJson<ISavedWorkout[]>(before ? `/workout?before=${encodeURIComponent(before)}` : '/workout')
}

export function CreateWorkout(body: ICreateWorkoutRequestBody): Promise<ISavedWorkout> {
  return postJson<ISavedWorkout, ICreateWorkoutRequestBody>('/workout', body)
}

export function DeleteWorkout(id: string): Promise<null> {
  return deleteJson<null>(`/workout/${id}`)
}
