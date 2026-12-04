import { Container, CssBaseline, Typography } from '@mui/material'
import { QueryClientProvider } from '@tanstack/react-query'

import { createQueryClient } from '@/app/createQueryClient'

const queryClient = createQueryClient()

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <CssBaseline />
      <Container sx={{ py: 3 }}>
        <Typography variant="h4" component="h1">
          Evidence vybavení
        </Typography>
      </Container>
    </QueryClientProvider>
  )
}
