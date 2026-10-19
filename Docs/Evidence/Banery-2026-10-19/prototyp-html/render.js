// node render.js page.html out.png [width] [height] [scale] [selector]
const { chromium } = require('playwright');
(async () => {
  const [,, page, out, w='1200', h='800', s='2', sel] = process.argv;
  const browser = await chromium.launch({ executablePath: '/opt/pw-browsers/chromium-1194/chrome-linux/chrome' }).catch(async () => chromium.launch());
  const ctx = await browser.newContext({ viewport: { width: +w, height: +h }, deviceScaleFactor: +s });
  const p = await ctx.newPage();
  await p.goto('file://' + require('path').resolve(page));
  await p.evaluate(() => document.fonts.ready);
  await p.waitForTimeout(300);
  if (sel) await (await p.$(sel)).screenshot({ path: out });
  else await p.screenshot({ path: out, fullPage: true });
  await browser.close();
})();
