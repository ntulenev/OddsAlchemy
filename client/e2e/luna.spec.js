import { test, expect } from '@playwright/test';

function appearance(portrait) {
  return portrait.evaluate(element => {
    const pose = getComputedStyle(element, '::after');
    return [pose.visibility, pose.backgroundPosition, pose.animationName];
  });
}

test('Luna changes poses on hover, keyboard focus, Next, Back and topic jumps', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'no-preference' });
  await page.goto('/#/providers');
  const portrait = page.locator('#guide .luna');
  const companion = page.locator('#companion');
  const resting = companion.locator('.luna');
  await expect(page.locator('body')).toHaveClass(/luna-ready/);
  await expect.poll(() => appearance(portrait)).toEqual(['visible', '0% 0%', 'luna-wave']);
  await page.locator('#guide-next').click();
  await expect.poll(() => appearance(portrait)).toEqual(['visible', '100% 0%', 'luna-point']);
  await page.locator('#guide-next').click();
  await expect.poll(() => appearance(portrait)).toEqual(['visible', '0% 100%', 'luna-think']);
  await page.locator('#guide-back').click();
  await expect(portrait).toHaveAttribute('data-pose', 'point');
  await page.getByLabel('Guide topic').selectOption({ label: 'Reset profiles' });
  await expect.poll(() => appearance(portrait)).toEqual(['visible', '100% 100%', 'luna-cheer']);

  await page.locator('#guide-close').click();
  await expect(companion.locator('img')).toBeVisible();
  await companion.hover();
  await expect(page.getByRole('tooltip')).toBeVisible();
  await expect.poll(() => appearance(resting)).toEqual(['visible', '0% 0%', 'luna-wave']);
  await page.getByRole('heading', { level: 1 }).click();
  await expect(companion.locator('img')).toBeVisible();
  await page.getByRole('button', { name: 'Pause Cascade' }).focus();
  await page.keyboard.press('Tab');
  await expect(companion).toBeFocused();
  await expect.poll(() => appearance(resting)).toEqual(['visible', '0% 0%', 'luna-wave']);
});

test('Luna reacts to a suspension and a published price without motion', async ({ page }) => {
  await page.emulateMedia({ reducedMotion: 'reduce' });
  await page.goto('/#/builder');
  await page.locator('#guide-close').click();
  await page.getByLabel('Minimum quality').fill('100');
  await expect(page.locator('#preview-count')).toContainText('3 suspended');
  await page.locator('[data-explain]').first().click();
  await page.locator('#explain-help').click();
  await page.getByLabel('Guide topic').selectOption({ label: 'Verify the final odds' });
  const portrait = page.locator('#guide .luna');
  await expect.poll(() => appearance(portrait)).toEqual(['visible', '0% 100%', 'none']);
  await page.getByRole('button', { name: 'Published' }).click();
  await expect.poll(() => appearance(portrait)).toEqual(['visible', '100% 100%', 'none']);
});

test('the original portrait and guide still work without the reaction artwork', async ({ page }) => {
  await page.route('**/luna-reactions.png', route => route.abort());
  await page.goto('/#/providers');
  await page.locator('#guide-next').click();
  await expect(page.locator('#guide .luna img')).toBeVisible();
  await expect(page.locator('#guide-topic option:checked')).toHaveText('Live interval');
  await page.locator('#guide-close').click();
  await page.locator('#companion').hover();
  await expect(page.locator('#companion img')).toBeVisible();
  await expect(page.getByRole('tooltip')).toBeVisible();
});
