import { CssBaseline, ThemeProvider, createTheme } from '@mui/material'
import { csCZ } from '@mui/material/locale'
import { QueryClientProvider } from '@tanstack/react-query'

import { createQueryClient } from '@/app/createQueryClient'
import { EquipmentPage } from '@/app/pages/EquipmentPage'

const queryClient = createQueryClient()
const theme = createTheme({}, csCZ)

export function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <ThemeProvider theme={theme}>
        <CssBaseline />
        <EquipmentPage />
      </ThemeProvider>
    </QueryClientProvider>
  )
}
