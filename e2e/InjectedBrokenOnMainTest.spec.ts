import { test, expect } from '@playwright/test';

// INJECTED BREAKAGE (Test Impact demo only, not part of upstream eShop; remove after the demo).
// This test is broken on main on purpose: it looks for a heading the site never shows.
// It shows the merge gate's point: a PR that doesn't touch it still has a failing
// test, so a plain "all tests pass" check goes red, but Test Impact sees the same
// failure on main at the PR's base and does not blame the PR.
test('Home page shows the seasonal banner [injected-broken-on-main]', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Winter sale: 50% off everything' })).toBeVisible({ timeout: 2000 });
});
