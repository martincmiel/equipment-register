import type { z } from 'zod'

import type { equipmentFormSchema } from '@/features/equipment/utils/equipmentFormSchema'

/** What the save handler gets once the schema passes: text trimmed, the status an EquipmentStatus. */
export type ValidatedEquipmentFormValues = z.output<typeof equipmentFormSchema>
