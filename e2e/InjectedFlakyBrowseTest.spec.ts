import { test, expect } from '@playwright/test';

// INJECTED FLAKINESS (Test Impact demo only, not part of upstream eShop).
// After the page loads, the hero heading is hidden and shown again after a random
// 0-1500 ms (simulating slow client rendering) while the assertion only waits 800 ms.
// It fails on slow draws and passes on a retry: a timing flake.
test('Browse Items under slow client render [injected-flaky]', async ({ page }) => {
  await page.goto('/');

  await page.evaluate(() => {
    const heading = Array.from(document.querySelectorAll('h1,h2,h3')).find((h) =>
      h.textContent?.includes('Ready for a new adventure?')
    ) as HTMLElement | undefined;
    if (heading) {
      heading.style.visibility = 'hidden';
      setTimeout(() => (heading.style.visibility = 'visible'), Math.random() * 1500);
    }
  });

  await expect(
    page.getByRole('heading', { name: 'Ready for a new adventure?' })
  ).toBeVisible({ timeout: 800 });
});
