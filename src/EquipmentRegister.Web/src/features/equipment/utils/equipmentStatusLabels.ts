import type { EquipmentStatus } from '@/api/model'

export const equipmentStatusLabels: Record<EquipmentStatus, string> = {
  InStock: 'Skladem',
  Assigned: 'Přiděleno',
  InRepair: 'V opravě',
  Retired: 'Vyřazeno',
}
