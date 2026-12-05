import { expect, test } from '@playwright/test'

test('saving over a newer version gets a conflict, and "Načíst znovu" loads that version', async ({
  browser,
}) => {
  const janasContext = await browser.newContext()
  const petrsContext = await browser.newContext()
  const jana = await janasContext.newPage()
  const petr = await petrsContext.newPage()
  for (const page of [jana, petr]) {
    await page.goto('/')
    await page.getByRole('button', { name: 'Detail / upravit INV-0005' }).click()
  }
  const janasDialog = jana.getByRole('dialog', { name: 'Upravit záznam' })
  const petrsDialog = petr.getByRole('dialog', { name: 'Upravit záznam' })
  await expect(janasDialog).toContainText('verze 1')
  await expect(petrsDialog).toContainText('verze 1')

  await petrsDialog.getByLabel('Název').fill('Dell U2724D (Petr)')
  await petrsDialog.getByRole('button', { name: 'Uložit' }).click()
  await expect(petrsDialog).toBeHidden()

  await janasDialog.getByLabel('Název').fill('Dell U2724D (Jana)')
  await janasDialog.getByRole('button', { name: 'Uložit' }).click()
  await expect(janasDialog.getByRole('alert')).toContainText(
    'Záznam mezitím změnil někdo jiný. Načtěte aktuální verzi a zkuste to znovu.',
  )

  await janasDialog.getByRole('button', { name: 'Načíst znovu' }).click()
  await expect(janasDialog.getByLabel('Název')).toHaveValue('Dell U2724D (Petr)')
  await expect(janasDialog).toContainText('verze 2')

  await janasDialog.getByLabel('Název').fill('Dell U2724D (Jana)')
  await janasDialog.getByRole('button', { name: 'Uložit' }).click()
  await expect(janasDialog).toBeHidden()
  await expect(jana.getByRole('row', { name: /INV-0005/ })).toContainText('Dell U2724D (Jana)')

  await janasContext.close()
  await petrsContext.close()
})
