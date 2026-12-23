// Reads jobs (one JSON per line) and answers each: {id, html, w, h, scale, png?}. Without png it measures, with png it lints and shoots.
const { chromium } = require('playwright');
const readline = require('readline');
const { pathToFileURL } = require('url');

(async () => {
  const browser = await chromium.launch({ args: ['--allow-file-access-from-files'] });
  const contexts = new Map(), idle = [], waiting = [];
  let open = 0;
  const context = job => {
    const key = `${job.w}x${job.h}@${job.scale}`;
    if (!contexts.has(key)) contexts.set(key, browser.newContext({ viewport: { width: job.w, height: job.h }, deviceScaleFactor: job.scale }));
    return contexts.get(key);
  };
  const take = async job => {
    if (idle.length) return idle.pop();
    if (open < 6) { open++; return (await context(job)).newPage(); }
    return new Promise(r => waiting.push(r));
  };
  const give = page => waiting.length ? waiting.shift()(page) : idle.push(page);
  const running = [];
  for await (const line of readline.createInterface({ input: process.stdin })) {
    const job = JSON.parse(line);
    running.push((async () => {
      const answer = { id: job.id };
      const page = await take(job);
      try {
        await page.goto(pathToFileURL(job.html).href);
        await page.evaluate(() => document.fonts.ready);
        if (job.png) { answer.lint = await page.evaluate(() => window.lint()); await page.screenshot({ path: job.png }); }
        else answer.rects = await page.evaluate(() => window.measure());
      } catch (e) { answer.error = String(e); }
      give(page);
      process.stdout.write(JSON.stringify(answer) + '\n');
    })());
  }
  await Promise.all(running);
  await browser.close();
})();
