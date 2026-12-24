import { test, expect } from '@playwright/test';

test.beforeEach(async ({ page, request }) => {
  await request.put('/api/profiles/reset', { data: {} });
  const state = await (await request.get('/api/board')).json();
  const recipe = state.policies[0];
  const base = recipe.rules.at(-1);
  await request.put('/api/rules', { data: { ...recipe, rules: [{ ...base, strategy: 'Priority',
    minQuality: 0, minSources: 1, maxAgeMs: 2500, sources: state.feeds.map(f => ({id: f.id, weight: 10})) }] } });
  await page.goto('/#/output');
  await expect(page.locator('#reason')).toContainText('Atlas selected');
});

test('outages switch providers, suspend output and recover for all viewers', async ({ page, context }) => {
  const other = await context.newPage();
  await other.goto('/#/output');
  await expect(other.locator('#reason')).toContainText('Atlas selected');
  await page.getByRole('button', { name: 'Pause view' }).click();
  const frozen = await page.locator('#clock').textContent();
  await other.getByRole('button', { name: 'Pause Atlas' }).click();
  await expect(other.locator('#reason')).toContainText('Beacon selected');
  await expect(page.locator('#clock')).toHaveText(frozen);
  await expect(page.locator('#reason')).toContainText('Atlas selected');
  await page.getByRole('button', { name: 'Resume view' }).click();
  await expect(page.locator('#reason')).toContainText('Beacon selected');
  await page.getByRole('button', { name: 'Pause Beacon' }).click();
  await expect(page.locator('#reason')).toContainText('Cascade selected');
  await page.getByRole('button', { name: 'Pause Cascade' }).click();
  await expect(other.locator('#reason')).toContainText('Suspended');
  await expect(page.locator('#prices strong')).toHaveText(['—', '—', '—']);
  await page.getByRole('link', { name: 'Simulator' }).click();
  await page.getByRole('button', { name: 'Reset profiles' }).click();
  await expect(other.locator('#reason')).toContainText('Atlas selected');
});

test('draft rules preview suspensions, validate weights and apply without restarting', async ({ page }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  await page.getByLabel('Minimum quality').fill('100');
  await expect(page.locator('#preview-count')).toContainText('3 suspended');
  await page.getByRole('button', { name: 'Discard changes' }).click();
  await page.getByLabel('Weighted blend').check();
  for (const feed of ['Atlas', 'Beacon', 'Cascade']) await page.getByLabel(feed + ' weight').fill('0');
  await page.getByRole('button', { name: 'Apply rules' }).click();
  await expect(page.locator('#message')).toContainText('positive weight');
  await page.getByLabel('Beacon weight').fill('100');
  await expect(page.locator('#preview')).toContainText('Beacon');
  await page.getByRole('button', { name: 'Apply rules' }).click();
  await expect(page.locator('#reason')).toContainText('Beacon selected');
  await page.getByRole('link', { name: 'Synthetic builder' }).click();
  await page.getByLabel('Priority').check();
  await page.getByLabel('Atlas weight').fill('60');
  await page.getByLabel('Cascade weight').fill('10');
  await page.getByLabel('Beacon weight').fill('30');
  await page.getByRole('button', { name: 'Apply rules' }).click();
  await expect(page.locator('#reason')).toContainText('Atlas selected');
});

test('late inputs become stale, reset recovers, and filters follow the selected fixture', async ({ page }) => {
  await page.getByRole('link', { name: 'Simulator' }).click();
  const atlas = page.locator('form.profile').first();
  await atlas.getByLabel('Latency').fill('4000');
  await atlas.getByRole('button', { name: 'Apply' }).click();
  await expect(page.locator('#message')).toContainText('updated');
  await page.getByRole('link', { name: 'Synthetic output' }).click();
  await expect(page.locator('#rank')).toContainText('Stale', { timeout: 8000 });
  await expect(page.locator('#reason')).toContainText('Beacon selected');
  await page.getByRole('link', { name: 'Simulator' }).click();
  await page.getByRole('button', { name: 'Reset profiles' }).click();
  await expect(atlas.getByLabel('Latency')).toHaveValue('85');
  await page.getByRole('link', { name: 'Synthetic output' }).click();
  await page.getByLabel('Search fixtures').fill('Milano');
  await expect(page.locator('#overview tbody tr')).toHaveCount(1);
  await page.locator('#overview .match').click();
  await page.getByRole('button', { name: 'Total 2.5' }).click();
  await expect(page.locator('#prices strong')).toHaveCount(2);
  await page.getByRole('link', { name: 'Compare input odds' }).click();
  await expect(page.getByLabel('Input fixture')).toHaveValue('3');
  await expect(page.getByLabel('Input market')).toHaveValue('Total25');
  await expect(page.locator('#comparison tbody tr')).toHaveCount(4);
});

test('mobile workspace fits the viewport and all routes remain usable', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  for (const name of ['Synthetic output', 'Input feeds', 'Synthetic builder', 'Simulator']) {
    await page.getByRole('link', { name, exact: true }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(name);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(375);
  }
});
