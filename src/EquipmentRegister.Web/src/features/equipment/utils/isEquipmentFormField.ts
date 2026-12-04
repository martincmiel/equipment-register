import type { EquipmentFormValues } from '@/features/equipment/types/equipmentFormValues'
import { equipmentFormSchema } from '@/features/equipment/utils/equipmentFormSchema'

export function isEquipmentFormField(name: string): name is keyof EquipmentFormValues {
  return Object.hasOwn(equipmentFormSchema.shape, name)
}
