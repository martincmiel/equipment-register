import { EquipmentStatus } from '@/api/model'

export function isEquipmentStatus(value: string): value is EquipmentStatus {
  return Object.values<string>(EquipmentStatus).includes(value)
}
