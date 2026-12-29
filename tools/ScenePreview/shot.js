// Renders preview.html to a PNG with headless Chromium (Playwright). Usage: node shot.js <url> <out.png>
const { chromium } = require('playwright');
(async () => {
  const [,, url, out] = process.argv;
  const b = await chromium.launch({ args: ['--use-angle=swiftshader', '--enable-unsafe-swiftshader', '--ignore-gpu-blocklist'] });
  const p = await b.newPage({ viewport: { width: 1600, height: 1000 } });
  p.on('console', m => { if (m.type() === 'error') console.log('console:', m.text()); });
  p.on('pageerror', e => console.log('pageerror:', e.message));
  await p.goto(url);
  await p.waitForFunction('window.__done===true', null, { timeout: 240000 });
  await p.locator('canvas').screenshot({ path: out });
  await b.close();
})();
