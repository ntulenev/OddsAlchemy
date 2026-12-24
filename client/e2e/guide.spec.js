import { test, expect } from '@playwright/test';

test('Luna explains the current page and points to settings without publishing edits', async ({ page }) => {
  await page.goto('/#/providers');
  await page.locator('#guide-close').click();
  const companion = page.getByRole('button', { name: 'Open portal guide' });
  await expect.poll(() => companion.locator('img').evaluate(img => img.naturalWidth)).toBeGreaterThan(0);
  await companion.hover();
  await expect(page.getByRole('tooltip')).toContainText('explain each setting');
  await companion.click();
  const panel = page.getByRole('complementary', { name: 'Portal guide' });
  const topic = panel.getByLabel('Guide topic');
  await expect(panel).toContainText('Data Providers Setup');
  await panel.getByRole('button', { name: 'Next', exact: true }).click();
  await expect(page.locator('.guide-target')).toContainText('Live interval');
  await topic.selectOption({ label: 'Pre-match interval' });
  await expect(panel).toContainText('default is 30');
  await expect(page.locator('.guide-target')).toContainText('Pre-match interval');
  await topic.selectOption({ label: 'Max deviation' });
  await expect(page.locator('#page-title')).toHaveText('Rule Builder');
  await expect(page.getByLabel('Max deviation (pp)')).toBeVisible();
  await page.getByLabel('Max deviation (pp)').fill('5');
  await topic.selectOption({ label: 'Output age' });
  await expect(page.locator('.age-meter')).toHaveClass(/guide-target/);
  await page.getByRole('link', { name: 'Rule Builder', exact: true }).click();
  await expect(page.locator('#draft-status')).toContainText('Unpublished draft');
  await expect(page.getByLabel('Max deviation (pp)')).toHaveValue('5');
  await page.keyboard.press('Escape');
  await expect(panel).toBeHidden();
  await expect(companion).toBeFocused();
  await expect(page.locator('.guide-target')).toHaveCount(0);
  await companion.hover();
  await expect(page.getByRole('tooltip')).toBeVisible();
});

test('each topic has a visible control and fits above the guide on mobile', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.goto('/#/providers');
  await expect(page.locator('#guide')).toBeVisible();
  const panel = page.locator('#guide');
  const count = await panel.locator('option').count();
  expect(count).toBeGreaterThan(20);
  for (let index = 0; index < count; index++) {
    await expect(page.locator('#guide-topic')).toHaveValue(String(index));
    const target = page.locator('.guide-target');
    await expect(target).toHaveCount(1);
    await expect(target).toBeInViewport();
    const bounds = await target.boundingBox();
    expect(bounds.y, 'topic ' + index).toBeLessThan((await panel.boundingBox()).y);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(375);
    await panel.locator('#guide-next').click();
  }
  await expect(panel).toBeHidden();
  await expect(page.locator('#companion')).toBeVisible();
});

test('Luna follows the captured outcome and keeps the selected draft intact', async ({ page }) => {
  await page.goto('/#/builder');
  await page.locator('#guide-close').click();
  await page.getByLabel('Weighted blend').check();
  await page.getByLabel('Target margin (%)').fill('4');
  await page.locator('#companion').click();
  const topic = page.getByLabel('Guide topic');
  await topic.selectOption({ label: 'Explain odds' });
  await expect(page.locator('.guide-target')).toHaveText('Explain odds');
  await page.locator('#guide-next').click();
  const dialog = page.getByRole('dialog');
  await expect(dialog.locator('#guide')).toBeVisible();
  await expect(dialog.locator('.explain-toolbar')).toHaveClass(/guide-target/);
  await page.locator('#guide-back').click();
  await expect(dialog).toBeHidden();
  await page.locator('[data-explain]').last().click();
  await expect(dialog.locator('#guide')).toBeVisible();
  await topic.selectOption({ label: 'Inspect a provider' });
  await expect(dialog.locator('.supplier-checks.guide-target')).toBeVisible();
  await page.locator('#guide-next').click();
  await expect(dialog.locator('.rule-path')).toHaveClass(/guide-target/);
  await page.locator('#guide-next').click();
  await expect(dialog.locator('#guide-text')).toContainText('4% margin');
  await topic.selectOption({ label: 'Verify the final odds' });
  await dialog.getByRole('button', { name: /Draw/ }).click();
  const draw = await dialog.locator('.explain-result strong').textContent();
  await expect(dialog.locator('#guide-text')).toContainText('draft Draw price is ' + draw);
  await page.locator('#guide-next').click();
  await expect(dialog).toBeHidden();
  await expect(page.locator('#guide-topic option:checked')).toHaveText('Apply or discard');
  await expect(page.getByLabel('Target margin (%)')).toHaveValue('4');
  await expect(page.locator('#draft-status')).toContainText('Unpublished draft');
});

test('the in-dialog tour can finish or close without dismissing the snapshot', async ({ page }) => {
  await page.goto('/#/builder');
  await page.locator('#guide-close').click();
  await page.locator('[data-explain]').first().click();
  const dialog = page.getByRole('dialog');
  await dialog.locator('#explain-help').click();
  await expect(dialog.locator('#guide-progress')).toHaveText('1 of 7');
  await page.keyboard.press('Escape');
  await expect(page.locator('#guide')).toBeHidden();
  await expect(dialog.locator('#explain-help')).toBeFocused();
  await dialog.locator('#explain-help').click();
  await page.getByLabel('Guide topic').selectOption({ label: 'Verify the final odds' });
  await dialog.getByRole('button', { name: 'Finish' }).click();
  await expect(dialog).toBeVisible();
  await expect(page.locator('#guide')).toBeHidden();
  await page.keyboard.press('Escape');
  await expect(dialog).toBeHidden();
});
