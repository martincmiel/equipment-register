// Not toISOString(): that gives the UTC date, which in Prague just after midnight is still
// yesterday.
export function getTodayAsLocalIsoDate(): string {
  const today = new Date()
  const month = String(today.getMonth() + 1).padStart(2, '0')
  const day = String(today.getDate()).padStart(2, '0')
  return `${today.getFullYear()}-${month}-${day}`
}
