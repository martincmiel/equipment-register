import { Container, Stack, Typography } from '@mui/material'

import { EquipmentList } from '@/features/equipment/components/EquipmentList'

export function EquipmentPage() {
  return (
    <Container maxWidth="lg">
      <Stack spacing={3} sx={{ py: 4 }}>
        <Typography variant="h4" component="h1">
          Evidence vybavení
        </Typography>
        <EquipmentList />
      </Stack>
    </Container>
  )
}
