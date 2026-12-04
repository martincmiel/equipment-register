import { createTheme } from '@mui/material'
import { csCZ } from '@mui/material/locale'

// Not dark mode: MUI lightens dark dialogs with a white overlay, and on it text, labels and error
// messages fell below 4.5:1 contrast. MUI's light colours pass on this background.
export const theme = createTheme(
  {
    palette: {
      background: { default: '#faf9f9' },
    },
  },
  csCZ,
)
