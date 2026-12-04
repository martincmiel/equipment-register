import { CssBaseline, ThemeProvider } from '@mui/material'
import { QueryClientProvider } from '@tanstack/react-query'

import { createQueryClient } from '@/app/createQueryClient'
import { EquipmentPage } from '@/app/pages/EquipmentPage'
import { theme } from '@/app/theme'

const queryClient = createQueryClient()

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider theme={theme}>
        <CssBaseline enableColorScheme />
        <EquipmentPage />
      </ThemeProvider>
    </QueryClientProvider>
  )
}
