import type { z } from 'zod'

import type { equipmentFormSchema } from '@/features/equipment/utils/equipmentFormSchema'

/** What the form holds while the user types: every field as text, the status possibly empty. */
export type EquipmentFormValues = z.input<typeof equipmentFormSchema>
