import { isAxiosError } from 'axios'

import type { ProblemDetails } from '@/api/model'

const serverUnavailableMessage = 'Server je nedostupný nebo na něm nastala chyba. Zkuste to znovu.'

export function getErrorMessageForUser(error: unknown): string {
  if (isAxiosError<ProblemDetails>(error)) {
    const status = error.response?.status
    const problem = error.response?.data
    // Only a 4xx carries the API's own Czech text. A 500 has the framework's English title, and a
    // stopped API reaches the browser as Vite's 502 with an empty body.
    if (status !== undefined && status < 500) {
      return problem?.detail ?? problem?.title ?? serverUnavailableMessage
    }
  }
  return serverUnavailableMessage
}
