// A first accessibility check, as a start, not the whole job: every public
// page says what language it is in, its skip link lands somewhere, and every
// image has alt text (an empty alt is fine for a picture that is only there
// for decoration).
const { test, expect } = require('@playwright/test');

const pages = ['/', '/menu/', '/gallery/', '/about/', '/contact/', '/search/', '/log-in/', '/register/'];

test('every page has a language, a working skip link and alt text', async ({ page }) => {
  for (const path of pages) {
    await page.goto(path);
    await expect(page.locator('html'), path).toHaveAttribute('lang', /\w/);
    await expect(page.locator('.skip-link'), path).toHaveAttribute('href', '#main');
    await expect(page.locator('#main'), path).toHaveCount(1);
    await expect(page.locator('img:not([alt])'), path).toHaveCount(0);
  }
});
