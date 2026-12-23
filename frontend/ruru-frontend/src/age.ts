/** Must match Age.Minimum in the API (src/common/Age.cs). */
export const MINIMUM_AGE = 18

/** Age in whole years on today's date, or null for an invalid date. */
export function ageFrom(isoDate: string, today = new Date()): number | null {
  const dob = new Date(`${isoDate}T00:00:00`)
  if (Number.isNaN(dob.getTime())) return null
  let age = today.getFullYear() - dob.getFullYear()
  const beforeBirthday =
    today.getMonth() < dob.getMonth() || (today.getMonth() === dob.getMonth() && today.getDate() < dob.getDate())
  if (beforeBirthday) age--
  return age
}

/** Why a date of birth can't be accepted, or null when it's fine. */
export function dateOfBirthError(isoDate: string): string | null {
  const age = ageFrom(isoDate)
  if (age === null || age > 120) return 'Check the date.'
  if (age < MINIMUM_AGE) return `You need to be ${MINIMUM_AGE} or older to use ruru.`
  return null
}

/** The latest date of birth that makes someone old enough today, for a date input's `max`. */
export function latestDateOfBirth(): string {
  const now = new Date()
  const pad = (n: number) => String(n).padStart(2, '0')
  return `${now.getFullYear() - MINIMUM_AGE}-${pad(now.getMonth() + 1)}-${pad(now.getDate())}`
}
