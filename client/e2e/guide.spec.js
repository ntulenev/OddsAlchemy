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

for (const [width, height] of [[1366, 768], [375, 812], [320, 568]]) {
  test('every Luna highlight and its explanation fit at ' + width + '×' + height, async ({ page }) => {
    await page.setViewportSize({ width, height });
    await page.emulateMedia({ reducedMotion: 'reduce' });
    await page.goto('/#/providers');
    const panel = page.locator('#guide');
    await expect(panel).toBeVisible();
    const topics = await panel.locator('option').allTextContents();
    expect(topics.length).toBeGreaterThan(40);
    for (const [index, title] of topics.entries()) {
      await expect(page.locator('#guide-topic')).toHaveValue(String(index));
      const target = page.locator('.guide-target');
      await expect(target, title).toHaveCount(1);
      await expect(target, title).toBeInViewport({ ratio: .99 });
      // Resolve the target in this frame, since fresh odds can replace a preview card.
      const bounds = await page.evaluate(() => {
        const element = document.querySelector('.guide-target');
        const guide = document.querySelector('#guide');
        const style = getComputedStyle(element);
        const box = element.getBoundingClientRect();
        const dialog = element.closest('dialog')?.querySelector('.explain-scroll');
        const top = dialog?.getBoundingClientRect().top ?? 0;
        const bottom = guide.getBoundingClientRect().top;
        const inset = parseFloat(style.outlineOffset) + parseFloat(style.outlineWidth);
        return {
          outline: [style.outlineColor, style.outlineStyle, style.outlineWidth],
          gap: Math.min(box.top - top, bottom - box.bottom, box.left, innerWidth - box.right) - inset,
          panelOverflow: guide.scrollHeight - guide.clientHeight,
          width: document.documentElement.scrollWidth
        };
      });
      expect(bounds.outline, title).toEqual(['rgb(248, 232, 152)', 'solid', '2px']);
      expect(bounds.gap, title).toBeGreaterThanOrEqual(-1);
      expect(bounds.panelOverflow, title).toBeLessThanOrEqual(1);
      expect(bounds.width, title).toBeLessThanOrEqual(width);
      await panel.locator('#guide-next').click();
    }
    await expect(panel).toBeHidden();
    await expect(page.locator('.guide-target')).toHaveCount(0);
    await expect(page.locator('#companion')).toBeVisible();
  });
}

test('the focused topic picker has space below Use in draft, including in landscape', async ({ page }) => {
  await page.goto('/#/builder');
  const topic = page.getByLabel('Guide topic');
  for (const [width, height] of [[1366, 768], [375, 667], [320, 568], [568, 320], [667, 375]]) {
    await page.setViewportSize({ width, height });
    for (const label of ['Priority · Provider order', 'Freshest · Tie order', 'Weighted blend']) {
      await topic.selectOption({ label });
      await topic.focus();
      const bounds = await topic.evaluate(picker => {
        const guide = picker.closest('#guide');
        const button = guide.querySelector('#guide-use').getBoundingClientRect();
        const style = getComputedStyle(picker);
        const ring = parseFloat(style.outlineOffset) + parseFloat(style.outlineWidth);
        return {
          gap: picker.getBoundingClientRect().top - ring - button.bottom,
          overflow: guide.scrollHeight - guide.clientHeight
        };
      });
      expect(bounds.gap, label).toBeGreaterThanOrEqual(10);
      expect(bounds.overflow, label).toBeLessThanOrEqual(1);
    }
  }
});

test('Luna opens each method and points at its own controls in both directions', async ({ page }) => {
  await page.goto('/#/builder');
  const topic = page.getByLabel('Guide topic');
  await topic.selectOption({ label: 'Selection method' });
  await page.getByLabel('Weighted blend', { exact: true }).check();
  await expect(page.locator('#guide-page')).toHaveText('Preview · Weighted blend');
  await topic.selectOption({ label: 'Selection method' });
  await expect(page.getByLabel('Priority', { exact: true })).toBeChecked();
  const targets = [
    ['Priority', ['#order', '#order label']],
    ['Freshest', ['#order', '#timing .criteria']],
    ['Weighted blend', ['[data-key="slider"]', '[data-key="weight"]', '.share', '#mix',
      '[data-action="equal"]', '[data-action="quality"]']]
  ];
  for (const [method, controls] of targets) {
    await page.locator('#guide-next').click();
    await expect(page.locator('.strategies .guide-target')).toHaveText(method);
    await expect(page.locator('#guide-page')).toContainText('Preview · ' + method);
    await expect(page.getByLabel(method, { exact: true })).toBeChecked();
    await expect(page.locator('#draft-status')).toHaveText('Luna preview');
    await expect(page.locator('#apply')).toBeDisabled();
    await expect(page.locator('#preview article').first().locator('.source-route')).toContainText(method);
    for (const selector of controls) {
      await page.locator('#guide-next').click();
      await expect(page.locator(selector + '.guide-target')).toBeVisible();
      await expect(page.getByLabel(method, { exact: true })).toBeChecked();
    }
  }
  await page.locator('#guide-next').click();
  await expect(page.locator('#draft-status')).toHaveText('Published rules');
  await expect(page.getByLabel('Priority', { exact: true })).toBeChecked();
  await page.locator('#guide-back').click();
  await expect(page.getByLabel('Weighted blend', { exact: true })).toBeChecked();
  await expect(page.locator('.guide-target')).toHaveText('By quality');

  await page.getByLabel('Freshest', { exact: true }).check();
  await expect(page.locator('#guide-topic option:checked')).toHaveText('Freshest');
  await expect(page.locator('.guide-target')).toHaveText('Freshest');
  await expect(page.locator('#order')).toHaveClass(/ordered/);
  await page.keyboard.press('Escape');
  await expect(page.getByLabel('Priority', { exact: true })).toBeChecked();
  await expect(page.locator('#timing')).not.toHaveAttribute('open');
});

test('method examples preserve unsaved edits and isolate order, weights and timing', async ({ page }) => {
  await page.goto('/#/builder');
  const topic = page.getByLabel('Guide topic');
  await page.getByLabel('Target margin (%)').fill('4');
  await topic.selectOption({ label: 'Priority · Provider order' });
  await expect(page.locator('#add')).toBeDisabled();
  await expect(page.locator('[data-preset="phase"]')).toBeDisabled();
  await page.getByRole('button', { name: 'Move Cascade to top' }).click();
  await expect(page.locator('#order .order-row').first()).toContainText('Cascade');
  await topic.selectOption({ label: 'Freshest · Age limits' });
  await page.getByLabel('Live max age (ms)').fill('650');
  await topic.selectOption({ label: 'Blend · Exact weights' });
  await page.getByLabel('Atlas weight').fill('73');
  await topic.selectOption({ label: 'Priority · Provider order' });
  await expect(page.locator('#order .order-row').first()).toContainText('Cascade');
  await topic.selectOption({ label: 'Weighted blend' });
  await expect(page.getByLabel('Atlas weight')).toHaveValue('73');
  await expect(page.locator('#order .order-row').first()).toContainText('Atlas');
  await page.getByLabel('Atlas weight').press('Control+Enter');
  await expect(page.locator('#draft-status')).toHaveText('Luna preview');
  await page.locator('#guide-close').click();
  await expect(page.locator('#draft-status')).toHaveText('Unpublished draft');
  await expect(page.getByLabel('Target margin (%)')).toHaveValue('4');
  await expect(page.locator('#add')).toBeEnabled();
  await expect(page.locator('[data-preset="phase"]')).toBeEnabled();
  await expect(page.getByLabel('Priority', { exact: true })).toBeChecked();
  await expect(page.locator('#order .order-row').first()).toContainText('Atlas');
  await expect(page.getByLabel('Live max age (ms)')).toHaveValue('2500');
  await page.getByLabel('Weighted blend', { exact: true }).check();
  await expect(page.getByLabel('Atlas weight')).not.toHaveValue('73');
});

test('Use in draft keeps only the chosen example without publishing it', async ({ page, request }) => {
  await page.goto('/#/builder');
  const topic = page.getByLabel('Guide topic');
  await topic.selectOption({ label: 'Blend · Equal' });
  await page.getByRole('button', { name: 'Equal', exact: true }).click();
  await expect(page.locator('#order .share')).toHaveText(Array(3).fill('33.3%'));
  await page.locator('#guide-next').click();
  await page.getByRole('button', { name: 'By quality' }).click();
  await expect(page.getByLabel('Atlas weight')).toHaveValue('98');
  await page.getByLabel('Beacon weight').fill('0');
  await page.getByRole('button', { name: 'Use in draft' }).click();
  await expect(page.locator('#guide-topic option:checked')).toHaveText('Feed order and weights');
  await expect(page.locator('#guide-text')).toContainText('slider');
  await expect(page.getByLabel('Weighted blend', { exact: true })).toBeChecked();
  await expect(page.getByLabel('Beacon weight')).toHaveValue('0');
  await expect(page.locator('#draft-status')).toHaveText('Unpublished draft');
  await expect(page.locator('#apply')).toBeEnabled();
  const board = await (await request.get('/api/board')).json();
  expect(board.policies[0].rules[0].strategy).toBe('Priority');

  await topic.selectOption({ label: 'Match conditions' });
  await expect(page.locator('#add')).toHaveClass(/guide-target/);
  await page.locator('#add').click();
  await expect(page.locator('.guide-target')).toContainText('Match phase');
  await topic.selectOption({ label: 'Insufficient feeds' });
  await expect(page.locator('.guide-target')).toContainText('Try next rule');
  await topic.selectOption({ label: 'Apply or discard' });
  await expect(page.locator('.guide-target #apply')).toBeVisible();
  await expect(page.locator('.guide-target #show-preview')).toHaveCount(0);
  await expect(page.locator('#draft-status')).toHaveText('Unpublished draft');
});

test('Luna keeps the right input columns in view as the live table changes', async ({ page }) => {
  await page.setViewportSize({ width: 320, height: 568 });
  await page.goto('/#/inputs');
  const topic = page.getByLabel('Guide topic');
  const headers = page.locator('#comparison th:visible');
  await topic.selectOption({ label: 'Interval, latency and age' });
  await expect(headers).toHaveText(['Feed', 'Interval', 'Latency', 'Age']);
  await page.getByLabel('Input market').selectOption('Total25');
  await expect(headers).toHaveText(['Feed', 'Interval', 'Latency', 'Age']);
  await page.locator('#guide-next').click();
  await expect(headers).toHaveText(['Feed', 'Coverage', 'Status']);
  await expect(page.locator('#comparison td.guide-column').first()).toHaveText('2 / 2');
  await page.setViewportSize({ width: 1366, height: 768 });
  await expect(headers).toHaveCount(9);
  // A tick replaces the header cells. Measure both edges in the same frame as the outline.
  await expect.poll(() => page.locator('.guide-columns.guide-target').evaluate(marker => {
    const headers = [...document.querySelectorAll('#comparison th')];
    const column = name => headers.find(cell => cell.textContent === name).getBoundingClientRect();
    const box = marker.getBoundingClientRect();
    return Math.max(Math.abs(box.left - column('Coverage').left), Math.abs(box.right - column('Status').right));
  })).toBeLessThan(2);
  await page.locator('#guide-close').click();
  await expect(page.locator('.guide-column, .guide-columns')).toHaveCount(0);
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
