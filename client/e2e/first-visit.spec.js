import { test, expect } from '@playwright/test';

test('first opening starts at the pipeline entrance and is remembered across tabs', async ({ page, context }) => {
  await page.goto('/');
  const guide = page.locator('#guide');
  await expect(guide).toBeVisible();
  await expect(page.locator('#guide-page')).toHaveText('Data Providers Setup');
  await expect(page.locator('.guide-target')).toContainText('Atlas');
  await expect(page.locator('#guide-topic option:checked')).toHaveText('Provider profiles');
  expect(await page.evaluate(() => localStorage.getItem('oddsAlchemy.luna.seen'))).toBe('1');
  await page.locator('#guide-close').click();
  await page.reload();
  await expect(page.locator('#companion')).toBeVisible();
  await expect(guide).toBeHidden();
  const second = await context.newPage();
  await second.goto('/');
  await expect(second.locator('#companion')).toBeVisible();
  await expect(second.locator('#guide')).toBeHidden();
  await second.locator('#companion').click();
  await expect(second.locator('#guide-page')).toHaveText('Rule Builder');
});

test('direct links stay on the selected page and reloading an open tour does not restart it', async ({ page }) => {
  await page.goto('/#/inputs');
  await expect(page.locator('#guide-page')).toHaveText('Input Odds');
  await expect(page.locator('#guide')).toBeVisible();
  await page.reload();
  await expect(page.locator('#companion')).toBeVisible();
  await expect(page.locator('#guide')).toBeHidden();
  await page.evaluate(() => localStorage.removeItem('oddsAlchemy.luna.seen'));
  await page.reload();
  await expect(page.locator('#guide')).toBeVisible();
  await expect(page.locator('#guide-page')).toHaveText('Input Odds');
});

test('denied browser storage keeps the manual guide and the preview available', async ({ page }) => {
  await page.addInitScript(() => {
    Object.defineProperty(window, 'localStorage', {
      get() { throw new DOMException('Storage denied', 'SecurityError'); }
    });
  });
  await page.goto('/#/builder');
  await expect(page.locator('#preview article')).toHaveCount(3);
  await page.locator('#companion').click();
  await expect(page.locator('#guide')).toBeVisible();
});
