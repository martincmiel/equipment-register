import { z } from 'zod'

import { EquipmentStatus } from '@/api/model'
import { isEquipmentStatus } from '@/features/equipment/utils/isEquipmentStatus'
import { parsePriceText } from '@/features/equipment/utils/parsePriceText'
import { getTodayAsLocalIsoDate } from '@/lib/getTodayAsLocalIsoDate'

// The date input accepts years past 9999 ("10000-01-01"), which the API can't read. As text such a
// date also sorts before "2026-…", so the not-in-the-future check let it through.
function hasFourDigitYear(date: string): boolean {
  return /^[0-9]{4}-/.test(date)
}

// The same rules and messages as EquipmentRequestValidator on the server; change both together.
// Every field is a plain string with checks. A type error, such as z.enum on an empty status, makes
// Zod skip the superRefine below, so its errors would appear only on the second save.
export const equipmentFormSchema = z
  .object({
    inventoryNumber: z
      .string()
      .trim()
      .toUpperCase()
      .min(1, 'Zadejte inventární číslo.')
      .regex(/^INV-[0-9]{4}$/, 'Inventární číslo musí mít tvar INV-0000, například INV-0042.'),
    name: z.string().trim().min(1, 'Zadejte název.').max(100, 'Název může mít nejvýše 100 znaků.'),
    categoryId: z.string().min(1, 'Vyberte kategorii.'),
    status: z.string().refine(isEquipmentStatus, 'Vyberte stav.'),
    assignedTo: z.string().trim(),
    assignedDate: z.string(),
    purchaseDate: z
      .string()
      .min(1, 'Zadejte datum pořízení.')
      .refine(hasFourDigitYear, 'Zadejte platné datum.')
      // Inside the function, so "today" is read on every validation, not once when this file loads.
      .refine((date) => date <= getTodayAsLocalIsoDate(), 'Datum pořízení nemůže být v budoucnosti.'),
    purchasePrice: z
      .string()
      .trim()
      .min(1, 'Zadejte pořizovací cenu.')
      .refine((text) => parsePriceText(text) !== null, 'Zadejte cenu jako číslo, například 4567,89.')
      .refine((text) => (parsePriceText(text)?.value ?? 0) >= 0, 'Cena nemůže být záporná.')
      .refine(
        (text) => (parsePriceText(text)?.value ?? 0) <= 999_999_999.99,
        'Cena může být nejvýše 999 999 999,99 Kč.',
      )
      .refine(
        (text) => (parsePriceText(text)?.decimalPlaces ?? 0) <= 2,
        'Cena může mít nejvýše 2 desetinná místa.',
      ),
    warrantyUntil: z.string().refine((date) => date === '' || hasFourDigitYear(date), 'Zadejte platné datum.'),
    note: z.string().trim().max(1000, 'Poznámka může mít nejvýše 1000 znaků.'),
  })
  .superRefine((values, context) => {
    const addError = (field: 'assignedTo' | 'assignedDate' | 'warrantyUntil', message: string) =>
      context.addIssue({ code: 'custom', path: [field], message })

    // Dates are YYYY-MM-DD text, which compares in date order.
    if (values.status === EquipmentStatus.Assigned) {
      if (values.assignedTo === '') addError('assignedTo', 'Zadejte, komu je vybavení přiděleno.')
      else if (values.assignedTo.length > 100) addError('assignedTo', 'Jméno může mít nejvýše 100 znaků.')

      if (values.assignedDate === '') addError('assignedDate', 'Zadejte datum přidělení.')
      else if (!hasFourDigitYear(values.assignedDate)) addError('assignedDate', 'Zadejte platné datum.')
      else if (values.purchaseDate !== '' && values.assignedDate < values.purchaseDate)
        addError('assignedDate', 'Datum přidělení nemůže být před datem pořízení.')
    }

    if (values.warrantyUntil !== '' && values.purchaseDate !== '' && values.warrantyUntil < values.purchaseDate)
      addError('warrantyUntil', 'Záruka nemůže končit před datem pořízení.')
  })
