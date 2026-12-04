import { EquipmentStatus, type EquipmentRequest, type EquipmentResponse } from '@/api/model'
import type { EquipmentFormValues } from '@/features/equipment/types/equipmentFormValues'
import type { ValidatedEquipmentFormValues } from '@/features/equipment/types/validatedEquipmentFormValues'
import { parsePriceText } from '@/features/equipment/utils/parsePriceText'

export function mapEquipmentToFormValues(equipment: EquipmentResponse | null): EquipmentFormValues {
  return {
    inventoryNumber: equipment?.inventoryNumber ?? '',
    name: equipment?.name ?? '',
    categoryId: equipment?.categoryId ?? '',
    status: equipment?.status ?? '',
    assignedTo: equipment?.assignedTo ?? '',
    assignedDate: equipment?.assignedDate ?? '',
    purchaseDate: equipment?.purchaseDate ?? '',
    purchasePrice: equipment ? String(equipment.purchasePrice).replace('.', ',') : '',
    warrantyUntil: equipment?.warrantyUntil ?? '',
    note: equipment?.note ?? '',
  }
}

export function mapFormValuesToEquipmentRequest(values: ValidatedEquipmentFormValues): EquipmentRequest {
  // The two fields are hidden for other statuses but keep what was typed; the server requires them
  // empty.
  const isAssigned = values.status === EquipmentStatus.Assigned
  return {
    inventoryNumber: values.inventoryNumber,
    name: values.name,
    categoryId: values.categoryId,
    status: values.status,
    assignedTo: isAssigned ? values.assignedTo : null,
    assignedDate: isAssigned ? values.assignedDate : null,
    purchaseDate: values.purchaseDate,
    purchasePrice: parsePriceText(values.purchasePrice)?.value ?? null,
    warrantyUntil: values.warrantyUntil === '' ? null : values.warrantyUntil,
    note: values.note === '' ? null : values.note,
  }
}
