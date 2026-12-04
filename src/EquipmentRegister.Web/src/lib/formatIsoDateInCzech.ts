// "2026-12-15" → "15. 12. 2026". Not new Date(isoDate).toLocaleDateString(): that reads the text as
// UTC midnight, and west of Greenwich it showed the day before (14. 12. in New York).
export function formatIsoDateInCzech(isoDate: string): string {
  const [year, month, day] = isoDate.split('-')
  return `${Number(day)}. ${Number(month)}. ${year}`
}
