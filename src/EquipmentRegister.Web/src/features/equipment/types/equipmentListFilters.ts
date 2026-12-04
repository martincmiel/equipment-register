import type { EquipmentStatus } from '@/api/model'

export type EquipmentListFilters = {
  search: string
  categoryId: string
  status: EquipmentStatus | ''
  includeCancelled: boolean
}
