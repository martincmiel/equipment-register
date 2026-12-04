import { createTheme } from '@mui/material'
import { csCZ } from '@mui/material/locale'

// One Dark colours: background #282c34, text #abb2bf, lines #696c71.
const lineColor = '#696c71'

export const theme = createTheme(
  {
    palette: {
      mode: 'dark',
      background: { default: '#282c34', paper: '#282c34' },
      // MUI's dark default for secondary text is brighter than #abb2bf. This one is dimmer and still
      // has a 4.8:1 contrast on the background.
      text: { primary: '#abb2bf', secondary: '#9098a4' },
      divider: lineColor,
    },
    components: {
      // In dark mode MUI darkens the divider for table lines, which here made them darker than the
      // background.
      MuiTableCell: { styleOverrides: { root: { borderBottomColor: lineColor } } },
    },
  },
  csCZ,
)
