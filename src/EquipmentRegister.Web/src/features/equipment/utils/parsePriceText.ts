// Accepts a Czech decimal comma or a dot, and spaces between thousands: "4 567,89", "4567.89".
// The decimal places are counted in the text, because 4567.1 * 100 isn't a whole number in
// floating point.
export function parsePriceText(text: string): { value: number; decimalPlaces: number } | null {
  const normalized = text.replace(/\s/g, '').replace(',', '.')
  if (!/^-?[0-9]+(\.[0-9]+)?$/.test(normalized)) return null
  return {
    value: Number(normalized),
    decimalPlaces: normalized.split('.')[1]?.length ?? 0,
  }
}
