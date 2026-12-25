import { test, expect } from '@playwright/test';

test.beforeEach(async ({ page, request }) => {
  await request.put('/api/profiles/reset', { data: {} });
  const state = await (await request.get('/api/board')).json();
  const recipe = state.policies[0];
  const base = recipe.rules.at(-1);
  await request.put('/api/rules', { data: { ...recipe, rules: [{ ...base, strategy: 'Priority',
    minQuality: 0, minSources: 1, maxAgeMs: 2500, sources: state.feeds.map(f => ({id: f.id, weight: 10})) }] } });
  await page.goto('/#/output');
  await page.locator('#guide-close').click();
  await expect(page.locator('#reason')).toContainText('Atlas selected');
});

test('the demo badge shows the running server release on every page', async ({ page, request }) => {
  const { version } = await (await request.get('/api/board')).json();
  expect(version).toMatch(/^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$/);
  for (const width of [1440, 320]) {
    await page.setViewportSize({ width, height: 900 });
    for (const route of ['providers', 'inputs', 'builder', 'output']) {
      await page.locator('nav a[href="#/' + route + '"]').click();
      await expect(page.locator('#' + route)).toBeVisible();
      const badge = page.locator('#version');
      await expect(badge).toHaveText('v' + version);
      await expect(badge).toBeInViewport({ ratio: 1 });
    }
  }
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
  await page.getByRole('link', { name: 'Data Providers Setup' }).click();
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
  await page.getByRole('link', { name: 'Rule Builder' }).click();
  await page.getByLabel('Atlas weight').fill('60');
  await page.getByLabel('Cascade weight').fill('10');
  await page.getByLabel('Beacon weight').fill('30');
  await page.getByLabel('Priority').check();
  await page.getByRole('button', { name: 'Apply rules' }).click();
  await expect(page.locator('#reason')).toContainText('Atlas selected');
});

test('priority hides weights and a provider can move straight to the top', async ({ page }) => {
  await page.setViewportSize({ width: 1366, height: 768 });
  await page.getByRole('link', { name: 'Edit rules' }).click();
  await expect(page.getByLabel('Atlas weight')).toHaveCount(0);
  await expect(page.getByLabel('Target margin (%)')).toBeInViewport({ ratio: 1 });
  await expect(page.locator('#preview article').last()).toBeInViewport({ ratio: 1 });
  await page.getByRole('button', { name: 'Move Cascade to top' }).click();
  await expect(page.locator('#order .order-row').first()).toContainText('Cascade');
  await expect(page.locator('#preview article').last()).toContainText('Priority · Cascade');
  await page.getByLabel('Minimum quality').press('Control+Enter');
  await expect(page.locator('#output')).toBeVisible();
  await expect(page.locator('#reason')).toContainText('Cascade selected');
});

test('blend shares follow enabled weights and switching markets keeps the selected draft step', async ({ page }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  await page.locator('[data-preset="phase"]').click();
  const match = page.locator('#preview article').last();
  await match.getByRole('button', { name: 'Rule 2' }).click();
  await expect(page.locator('#editor h2')).toHaveText('Rule 2');
  const shares = page.locator('#order .share');
  await expect(shares).toHaveText(['60%', '30%', '10%']);
  const atlas = page.getByLabel('Enable Atlas');
  await atlas.uncheck();
  await expect(shares).toHaveText(['0%', '75%', '25%']);
  await atlas.check();
  await expect(page.getByLabel('Atlas weight')).toHaveValue('60');
  await page.getByText('Timing limits').click();
  await page.getByLabel('Pre-match max age (ms)').fill('35000');
  await page.getByRole('button', { name: 'Equal', exact: true }).click();
  await expect(page.getByLabel('Pre-match max age (ms)')).toBeVisible();
  await expect(shares).toHaveText(['33.3%', '33.3%', '33.3%']);
  await page.getByRole('button', { name: 'Total goals · 2.5' }).click();
  await expect(page.locator('#preview .predictions b')).toHaveCount(6);
  await page.getByRole('link', { name: 'Input Odds', exact: true }).click();
  await expect(page.getByLabel('Input market')).toHaveValue('Total25');
  await page.getByRole('link', { name: 'Rule Builder', exact: true }).click();
  await page.getByRole('button', { name: 'Match winner · 1X2' }).click();
  await expect(page.locator('#editor h2')).toHaveText('Rule 2');
  await expect(page.locator('#timing summary')).toContainText('35 s');
  await expect(shares).toHaveText(['33.3%', '33.3%', '33.3%']);
});

test('mobile actions jump between the preview and the matching rule', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.getByRole('link', { name: 'Edit rules' }).click();
  await page.getByRole('button', { name: 'Add rule' }).click();
  await expect(page.getByLabel('Match phase')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Apply rules' })).toBeInViewport({ ratio: 1 });
  await page.getByRole('button', { name: 'Preview', exact: true }).click();
  const match = page.locator('#preview article').first();
  await expect(match).toBeInViewport({ ratio: 1 });
  await page.locator('#preview article').last().getByRole('button', { name: 'Default' }).click();
  await expect(page.locator('#editor h2')).toHaveText('Default rule');
  await expect(page.locator('#editor h2')).toBeInViewport({ ratio: 1 });
  await expect(page.locator('#draft-status')).toContainText('Unpublished draft');
});

test('dragging a provider shows actual routes through quality checks, outages and suspension', async ({ page, request }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  const providers = page.locator('#order .order-row');
  await providers.last().locator('.grip').dragTo(providers.first().locator('.grip'));
  await expect(providers.first()).toContainText('Cascade');
  await expect(page.locator('#preview [data-route="3"]')).toHaveCount(3);
  await expect(page.locator('#connections .priced')).toHaveCount(3);
  await expect(page.locator('#preview .old-source')).toHaveText(['Atlas', 'Atlas', 'Atlas']);
  const board = await (await request.get('/api/board')).json();
  expect(board.policies[0].rules[0].sources[0].id).toBe(board.feeds[0].id);

  const quality = page.getByLabel('Minimum quality');
  await quality.fill('90');
  await expect(page.locator('#preview [data-route="1"]')).toHaveCount(3);
  await expect(page.locator('#order .contributing')).toContainText('Atlas');
  await request.put('/api/feeds', { data: { ...board.feeds[0], paused: true } });
  await expect(page.locator('#preview [data-route="2"]')).toHaveCount(3);
  await expect(page.locator('#order .contributing')).toContainText('Beacon');
  await quality.fill('100');
  await expect(page.locator('#connections .stopped')).toHaveCount(3);
  await expect(page.locator('#connections .priced, #order .contributing')).toHaveCount(0);
  await expect(page.locator('#preview-count')).toHaveText('3 suspended');
});

test('dragging overlapping rules changes the winner and traces fallbacks with the default pinned', async ({ page }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  await page.locator('#add').click();
  await page.getByLabel('Weighted blend').check();
  await page.locator('#add').click();
  const steps = page.locator('#steps button');
  const live = page.locator('#preview article').first();
  await expect(live.locator('.source-route')).toContainText('Weighted blend');
  await expect(steps.last()).not.toHaveAttribute('data-move');
  await steps.nth(1).locator('.grip').dragTo(steps.first().locator('.grip'));
  await expect(steps.first()).toHaveAttribute('aria-pressed', 'true');
  await expect(live.locator('.source-route')).toContainText('Priority');
  await expect(page.locator('#rule-coverage')).toHaveText('1 match');
  await page.getByLabel('Minimum quality').fill('100');
  await expect(live.locator('.prior-rules')).toHaveText('Fallback');
  await expect(live.locator('.rule-tag')).toContainText('Rule 2');
  await expect(page.locator('#rule-coverage')).toHaveText('0 matches');
  await live.locator('.rule-tag').click();
  await expect(live).toHaveAttribute('data-route', 'blend');
  await expect(page.locator('#connections .priced')).toHaveCount(1);

  await steps.nth(1).press('Alt+ArrowUp');
  await expect(steps.first()).toBeFocused();
  await expect(live.locator('.rule-tag')).toContainText('Rule 1');
  await steps.nth(1).press('Alt+ArrowDown');
  await expect(steps.last()).toContainText('Default rule');
  await expect(steps.first()).toContainText('Blend');
});

test('Escape cancels a drag and keyboard moves preserve focus and enabled providers', async ({ page }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  const providers = page.locator('#order .order-row');
  const start = await providers.first().locator('.grip').boundingBox();
  const end = await providers.last().locator('.grip').boundingBox();
  await page.mouse.move(start.x + 8, start.y + 12);
  await page.mouse.down();
  await page.mouse.move(end.x + 8, end.y + 12, { steps: 5 });
  await expect(providers.first()).toHaveClass(/lifted/);
  await page.keyboard.press('Escape');
  await page.mouse.up();
  await expect(page.locator('.sorting')).toHaveCount(0);
  await expect(providers.first()).toContainText('Atlas');
  await expect(page.locator('#draft-status')).toHaveText('Published rules');
  const atlas = page.getByLabel('Enable Atlas');
  await atlas.press('Alt+ArrowDown');
  await expect(providers.nth(1)).toContainText('Atlas');
  await expect(atlas).toBeFocused();
  await expect(atlas).toBeChecked();
  await expect(page.locator('#preview [data-route="2"]')).toHaveCount(3);
});

test('touch dragging uses the handle on a phone', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  await page.getByRole('link', { name: 'Edit rules' }).click();
  const handles = page.locator('#order .grip');
  await page.locator('#order').evaluate(el => el.scrollIntoView({ block: 'center' }));
  const start = await handles.last().boundingBox();
  const end = await handles.first().boundingBox();
  const session = await page.context().newCDPSession(page);
  const touch = (type, y) => session.send('Input.dispatchTouchEvent', {
    type, touchPoints: type === 'touchEnd' ? [] : [{ x: start.x + start.width / 2, y }]
  });
  await touch('touchStart', start.y + start.height / 2);
  await touch('touchMove', end.y + end.height / 2);
  await touch('touchEnd');
  await expect(page.locator('#order .order-row').first()).toContainText('Cascade');
  await expect(page.locator('#preview [data-route="3"]')).toHaveCount(3);
  await expect(page.locator('#connections')).toBeHidden();
});

test('the builder follows another viewer’s rules while protecting a local draft', async ({ page, context }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  const quality = page.getByLabel('Minimum quality');
  await expect(quality).toHaveValue('0');
  const other = await context.newPage();
  await other.goto('/#/builder');
  async function publish(value) {
    await other.getByLabel('Minimum quality').fill(value);
    await other.getByRole('button', { name: 'Apply rules' }).click();
    await expect(other.locator('#output')).toBeVisible();
  }
  await publish('25');
  await expect(quality).toHaveValue('25');
  await expect(page.locator('#draft-status')).toHaveText('Published rules');

  await quality.fill('42');
  await other.getByRole('link', { name: 'Edit rules' }).click();
  await publish('100');
  const preview = page.locator('#preview article').first();
  await preview.getByRole('button', { name: 'Compare inputs' }).click();
  await expect(preview.locator('.inspection')).toContainText('Suspended');
  await expect(quality).toHaveValue('42');
  await expect(page.locator('#draft-status')).toContainText('Unpublished draft');
  await page.getByRole('button', { name: 'Discard changes' }).click();
  await expect(quality).toHaveValue('100');
});

test('a late save response keeps edits made after clicking Apply', async ({ page }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  const quality = page.getByLabel('Minimum quality');
  await quality.fill('25');
  const pending = Promise.withResolvers();
  await page.route('**/api/rules', route => pending.resolve(route), { times: 1 });
  await page.getByRole('button', { name: 'Apply rules' }).click();
  const save = await pending.promise;
  await quality.fill('42');
  await save.continue();
  await expect(page.locator('#message')).toContainText('Market rules applied.');
  await expect(page.locator('#builder')).toBeVisible();
  await page.getByRole('link', { name: 'Input Odds', exact: true }).click();
  await page.getByRole('link', { name: 'Rule Builder' }).click();
  await expect(quality).toHaveValue('42');
  await expect(page.locator('#draft-status')).toContainText('Unpublished draft');
  await page.getByRole('button', { name: 'Discard changes' }).click();
  await expect(quality).toHaveValue('25');
});

test('provider quality updates leave the focused draft field intact', async ({ page, request }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  const quality = page.getByLabel('Minimum quality');
  await quality.fill('42');
  const board = await (await request.get('/api/board')).json();
  const response = await request.put('/api/feeds', { data: { ...board.feeds[0], quality: 81 } });
  expect(response.ok()).toBe(true);
  await expect(page.locator('#order .order-row').first()).toContainText('Quality 81');
  await expect(quality).toBeFocused();
  await expect(quality).toHaveValue('42');
});

test('a rejected save leaves the draft ready to retry', async ({ page }) => {
  await page.getByRole('link', { name: 'Edit rules' }).click();
  const quality = page.getByLabel('Minimum quality');
  await quality.fill('55');
  await page.route('**/api/rules', route =>
    route.fulfill({ status: 400, json: { detail: 'Rule rejected.' } }), { times: 1 });
  const apply = page.getByRole('button', { name: 'Apply rules' });
  await apply.click();
  await expect(page.locator('#message')).toHaveText('Rule rejected.');
  await expect(page.locator('#draft-status')).toContainText('Unpublished draft');
  await expect(quality).toHaveValue('55');
  await expect(apply).toBeEnabled();
  await apply.click();
  await expect(page.locator('#output')).toBeVisible();
  await page.getByRole('link', { name: 'Edit rules' }).click();
  await expect(quality).toHaveValue('55');
  await expect(page.locator('#draft-status')).toHaveText('Published rules');
});

test('late inputs become stale, reset recovers, and filters follow the selected fixture', async ({ page }) => {
  await page.getByRole('link', { name: 'Data Providers Setup' }).click();
  const atlas = page.locator('form.profile').first();
  await atlas.getByLabel('Latency').fill('4000');
  await atlas.getByRole('button', { name: 'Apply' }).click();
  await expect(page.locator('#message')).toContainText('updated');
  await page.getByRole('link', { name: 'Synthetic Odds' }).click();
  await expect(page.locator('#rank')).toContainText('Stale', { timeout: 8000 });
  await expect(page.locator('#reason')).toContainText('Beacon selected');
  await page.getByRole('link', { name: 'Data Providers Setup' }).click();
  await page.getByRole('button', { name: 'Reset profiles' }).click();
  await expect(atlas.getByLabel('Latency')).toHaveValue('85');
  await page.getByRole('link', { name: 'Synthetic Odds' }).click();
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

test('provider intervals follow the match phase across viewers and reset', async ({ page, context }) => {
  await page.getByRole('link', { name: 'Data Providers Setup' }).click();
  const atlas = page.getByRole('form', { name: 'Atlas settings' });
  const interval = atlas.getByLabel('Pre-match interval (s)');
  await expect(interval).toHaveValue('30');
  await expect(atlas.getByLabel('Live interval (ms)')).toHaveValue('750');
  const other = await context.newPage();
  await other.goto('/#/simulator');
  await expect(other.locator('#page-title')).toHaveText('Data Providers Setup');
  const second = other.getByRole('form', { name: 'Atlas settings' });
  await second.getByLabel('Quality').fill('96');
  await interval.fill('0');
  await atlas.getByRole('button', { name: 'Apply' }).click();
  await expect(interval).toBeFocused();
  await interval.fill('45');
  await atlas.getByRole('button', { name: 'Apply' }).click();
  await expect(second.getByLabel('Pre-match interval')).toHaveValue('45');
  await expect(second.getByLabel('Quality')).toHaveValue('96');
  await page.getByRole('link', { name: 'Input Odds', exact: true }).click();
  const first = page.locator('#comparison tbody tr').first();
  await expect(first).toContainText('750 ms');
  await page.getByLabel('Input fixture').selectOption({ index: 1 });
  await expect(first).toContainText('45 s');
  await expect(page.locator('#comparison tbody tr').nth(1)).toContainText('30 s');
  await page.getByRole('link', { name: 'Synthetic Odds' }).click();
  await expect(page.locator('#age')).toContainText('/ 47.5 s');
  await other.getByRole('button', { name: 'Reset profiles' }).click();
  await expect(page.locator('#age')).toContainText('/ 32.5 s');
});

test('mobile workspace fits the viewport and all routes remain usable', async ({ page }) => {
  await page.setViewportSize({ width: 375, height: 812 });
  for (const name of ['Synthetic Odds', 'Input Odds', 'Rule Builder', 'Data Providers Setup']) {
    await page.getByRole('link', { name, exact: true }).click();
    await expect(page.getByRole('heading', { level: 1 })).toHaveText(name);
    expect(await page.evaluate(() => document.documentElement.scrollWidth)).toBeLessThanOrEqual(375);
  }
});
