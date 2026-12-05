import { expect, test } from '@playwright/test'

test('create, find, edit, cancel and restore a record', async ({ page }) => {
  await page.goto('/')
  const row = page.getByRole('row', { name: /INV-9001/ })

  await test.step('create it; the server marks a duplicate number at its field', async () => {
    await page.getByRole('button', { name: 'Nový záznam' }).click()
    const dialog = page.getByRole('dialog', { name: 'Nový záznam' })
    const inventoryNumber = dialog.getByLabel('Inventární číslo')
    await inventoryNumber.fill('INV-0001')
    await dialog.getByLabel('Název').fill('Zkušební notebook')
    await dialog.getByLabel('Kategorie').click()
    await page.getByRole('option', { name: 'Notebook' }).click()
    await dialog.getByLabel('Stav').click()
    await page.getByRole('option', { name: 'Skladem' }).click()
    await dialog.getByLabel('Datum pořízení').fill('2024-01-15')
    await dialog.getByLabel('Pořizovací cena').fill('25 990,50')
    await dialog.getByRole('button', { name: 'Uložit' }).click()
    await expect(inventoryNumber).toHaveAccessibleDescription(
      'Inventární číslo už používá jiný záznam (počítají se i zrušené).',
    )

    await inventoryNumber.fill('INV-9001')
    await dialog.getByRole('button', { name: 'Uložit' }).click()
    await expect(dialog).toBeHidden()
  })

  await test.step('find it by search, typed without diacritics', async () => {
    await page.getByLabel('Hledat').fill('zkusebni')
    await expect(page.getByRole('row')).toHaveCount(2)
    await expect(row).toContainText('Zkušební notebook')
  })

  await test.step('assign it', async () => {
    await row.getByRole('button', { name: 'Detail / upravit INV-9001' }).click()
    const dialog = page.getByRole('dialog', { name: 'Upravit záznam' })
    await dialog.getByLabel('Stav').click()
    await page.getByRole('option', { name: 'Přiděleno' }).click()
    await dialog.getByLabel('Přiděleno (komu)').fill('Jana Nováková')
    await dialog.getByLabel('Datum přidělení').fill('2024-02-01')
    await dialog.getByRole('button', { name: 'Uložit' }).click()
    await expect(dialog).toBeHidden()
    await expect(row).toContainText('Jana Nováková')
  })

  await test.step('cancelling it is refused while it is assigned', async () => {
    await row.getByRole('button', { name: 'Zrušit INV-9001' }).click()
    const confirmation = page.getByRole('alertdialog', { name: 'Zrušit INV-9001?' })
    await confirmation.getByRole('button', { name: 'Zrušit záznam' }).click()
    await expect(confirmation.getByRole('alert')).toHaveText(
      'Vybavení je přidělené zaměstnanci. Nejdřív změňte jeho stav, například na Skladem.',
    )
    await confirmation.getByRole('button', { name: 'Zavřít' }).click()
  })

  await test.step('back in stock, it can be cancelled and leaves the list', async () => {
    await row.getByRole('button', { name: 'Detail / upravit INV-9001' }).click()
    const dialog = page.getByRole('dialog', { name: 'Upravit záznam' })
    await dialog.getByLabel('Stav').click()
    await page.getByRole('option', { name: 'Skladem' }).click()
    await dialog.getByRole('button', { name: 'Uložit' }).click()
    await expect(dialog).toBeHidden()

    await row.getByRole('button', { name: 'Zrušit INV-9001' }).click()
    const confirmation = page.getByRole('alertdialog', { name: 'Zrušit INV-9001?' })
    await confirmation.getByRole('button', { name: 'Zrušit záznam' }).click()
    await expect(row).toBeHidden()
    await expect(page.getByText('Hledání a filtrům neodpovídá žádné vybavení.')).toBeVisible()
  })

  await test.step('"Zobrazit zrušené" shows it struck through, and it can be restored', async () => {
    await page.getByLabel('Zobrazit zrušené').check()
    const firstCell = row.getByRole('cell').first()
    await expect(firstCell).toHaveCSS('text-decoration-line', 'line-through')

    await row.getByRole('button', { name: 'Obnovit INV-9001' }).click()
    const confirmation = page.getByRole('alertdialog', { name: 'Obnovit INV-9001?' })
    await confirmation.getByRole('button', { name: 'Obnovit záznam' }).click()
    await expect(firstCell).toHaveCSS('text-decoration-line', 'none')
    await expect(row.getByRole('button', { name: 'Zrušit INV-9001' })).toBeVisible()
  })
})
