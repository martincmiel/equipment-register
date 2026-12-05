import { isAxiosError } from 'axios'

import type { ValidationProblemDetails } from '@/api/model'

// The API names fields by their C# property ("InventoryNumber"); React Hook Form's setError takes
// the form's camelCase names ("inventoryNumber"). When the API couldn't read a value at all, the key
// is a JSON path ("$.purchaseDate") and the message is the framework's English with .NET type names,
// so that field gets a Czech message instead.
export function getValidationErrorsByField(error: unknown): Record<string, string> {
  if (!isAxiosError<ValidationProblemDetails>(error)) return {}
  const errors = error.response?.data?.errors ?? {}
  return Object.fromEntries(
    Object.entries(errors).map(([key, messages]) => {
      const isUnreadableValue = key.startsWith('$.')
      const name = isUnreadableValue ? key.slice(2) : key
      return [
        name.charAt(0).toLowerCase() + name.slice(1),
        isUnreadableValue ? 'Hodnotu se nepodařilo přečíst.' : messages.join(' '),
      ]
    }),
  )
}
