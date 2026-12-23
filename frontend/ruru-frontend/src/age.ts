/** Must match Age.Minimum in the API (src/common/Age.cs). */
const MINIMUM_AGE = 18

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
  if (age === null || age < 0 || age > 120) return 'Check the date.'
  if (age < MINIMUM_AGE) return `ruru isn’t open to under-${MINIMUM_AGE}s yet, but we’re working on it.`
  return null
}
