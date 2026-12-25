import { test, expect } from '@playwright/test';

test.beforeEach(async ({ page }) => {
  await page.goto('/#/builder');
  await page.locator('#guide-close').click();
  await expect(page.locator('#preview article')).toHaveCount(3);
});

test('explain the exact preview tick and switch to the published calculation', async ({ page }) => {
  await page.getByRole('button', { name: /Live \+ pre-match/ }).click();
  const match = page.locator('#preview article').last();
  await expect(match).toContainText('Rule 2');
  await match.getByRole('button', { name: 'Explain odds' }).click();
  const panel = page.getByRole('dialog', { name: 'Odds explained' });
  await expect(panel).toBeVisible();
  const snapshot = await panel.locator('#snapshot-time').textContent();
  const odds = await match.locator('.predictions b').allTextContents();
  await expect(panel.locator('.outcome-choices strong')).toHaveText(odds);
  await expect(panel.locator('.supplier')).toHaveCount(3);
  await expect(panel.locator('.rule-path b')).toHaveText(['Conditions not met', 'Applied']);
  await expect(panel).toContainText('Requires a live match.');
  await expect(panel).toContainText('Weighted probability');
  await expect(panel).toContainText('Target margin · 3%');
  await panel.getByRole('button', { name: /Draw/ }).click();
  await expect(panel.locator('.explain-result strong')).toHaveText(odds[1]);
  await panel.locator('summary').first().click();
  await expect(panel.getByText(/Slowest delivery/).first()).toBeVisible();
  await expect(panel.locator('.supplier').first()).toContainText('2.5 s delivery');
  await panel.getByRole('button', { name: 'Published' }).click();
  await expect(panel).toContainText('No target set');
  await expect(panel.locator('.rule-path b')).toHaveText(['Applied']);
  await expect(page.locator('#clock')).not.toHaveText(snapshot.replace('Snapshot · ', ''));
  await expect(panel.locator('#snapshot-time')).toHaveText(snapshot);
  await panel.getByRole('button', { name: 'Refresh snapshot' }).click();
  await expect(panel.locator('#snapshot-time')).toHaveText(/^Snapshot · /);
  await expect(panel.locator('#snapshot-time')).not.toHaveText(snapshot);
  await page.keyboard.press('Escape');
  await expect(panel).not.toBeVisible();
  await expect(match.getByRole('button', { name: 'Explain odds' })).toBeFocused();
  await expect(page.locator('#draft-status')).toContainText('Unpublished draft');
});

test('explain a suspended draft and a two-outcome market on mobile', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.getByLabel('Minimum quality').fill('100');
  await expect(page.locator('#preview-count')).toContainText('3 suspended');
  const explain = page.getByRole('button', { name: 'Explain odds' }).first();
  await explain.click();
  const panel = page.getByRole('dialog');
  await expect(panel.locator('.explain-result')).toContainText('Suspended');
  await expect(panel.locator('.verdict')).toHaveText(Array(3).fill('Low quality'));
  await panel.getByRole('button', { name: 'Close explanation' }).click();
  await page.getByRole('button', { name: 'Total goals · 2.5' }).click();
  await expect(page.locator('#preview .predictions b')).toHaveCount(6);
  await explain.click();
  await panel.getByRole('button', { name: /Under/ }).click();
  await expect(panel.getByRole('heading', { name: /Under calculation/ })).toBeVisible();
  expect(await panel.evaluate(d => d.scrollWidth <= d.clientWidth)).toBe(true);
});
