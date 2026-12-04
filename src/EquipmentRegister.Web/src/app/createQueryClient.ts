import { MutationCache, QueryClient } from '@tanstack/react-query'

export function createQueryClient() {
  const queryClient: QueryClient = new QueryClient({
    mutationCache: new MutationCache({
      onSuccess: () => queryClient.invalidateQueries(),
    }),
  })
  return queryClient
}
