import { Container, Stack, Typography } from '@mui/material'

import { CreateEquipmentButton } from '@/features/equipment/components/CreateEquipmentButton'
import { EquipmentList } from '@/features/equipment/components/EquipmentList'

export function EquipmentPage() {
  return (
    <Container maxWidth="lg">
      <Stack spacing={3} sx={{ py: 4 }}>
        <Stack direction="row" spacing={2} sx={{ justifyContent: 'space-between', alignItems: 'center' }}>
          <Typography variant="h4" component="h1">
            Evidence vybavení
          </Typography>
          <CreateEquipmentButton />
        </Stack>
        <EquipmentList />
      </Stack>
    </Container>
  )
}
