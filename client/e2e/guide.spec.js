import { test, expect } from '@playwright/test';

test('Luna explains the current page and points to settings without publishing edits', async ({ page }) => {
  await page.goto('/#/providers');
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
  await page.locator('#companion').click();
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
