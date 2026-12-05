// "2026-10-24T08:00:00+00:00" → "24. 10. 2026 10:00" in the viewer's time zone (here Prague, summer time).
export function formatIsoDateTimeInCzech(isoDateTime: string): string {
  return new Date(isoDateTime).toLocaleString('cs-CZ', {
    day: 'numeric',
    month: 'numeric',
    year: 'numeric',
    hour: 'numeric',
    minute: '2-digit',
  })
}
