import { isAxiosError } from 'axios'

import type { ValidationProblemDetails } from '@/api/model'

// The API names fields by their C# property ("InventoryNumber"); React Hook Form's setError takes
// the form's camelCase names ("inventoryNumber").
export function getValidationErrorsByField(error: unknown): Record<string, string> {
  if (!isAxiosError<ValidationProblemDetails>(error)) return {}
  const errors = error.response?.data?.errors ?? {}
  return Object.fromEntries(
    Object.entries(errors).map(([key, messages]) => [
      key.charAt(0).toLowerCase() + key.slice(1),
      messages.join(' '),
    ]),
  )
}
