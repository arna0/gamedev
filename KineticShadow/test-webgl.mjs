import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { gunzipSync } from 'node:zlib';
import { test } from 'node:test';

const base = 'http://127.0.0.1:8080/';
const local = new URL('./Builds/WebGL/', import.meta.url);

test('the served player matches the current Unity build', async () => {
  const page = await fetch(base);
  assert.equal(page.status, 200);
  const html = await page.text();
  assert.equal(html, readFileSync(new URL('index.html', local), 'utf8'));
  assert.match(html, /createUnityInstance/);
  assert.doesNotMatch(html, /\{\{\{/);
  const assets = Array.from(html.matchAll(/"(Build\/[^"]+)"/g), m => m[1]);
  assert.equal(assets.length, 4);
  let wasm = false;
  for (const asset of assets) {
    const res = await fetch(base + asset);
    assert.equal(res.status, 200, asset);
    const data = Buffer.from(await res.arrayBuffer());
    let raw = readFileSync(new URL(asset, local));
    if (asset.endsWith('.gz')) {
      assert.equal(res.headers.get('content-encoding'), 'gzip');
      raw = gunzipSync(raw);
    }
    assert.ok(raw.equals(data), asset);
    if (asset.includes('.wasm')) {
      assert.equal(res.headers.get('content-type'), 'application/wasm');
      assert.ok(WebAssembly.validate(data));
      wasm = true;
    } else if (asset.includes('.js')) {
      assert.equal(res.headers.get('content-type'), 'application/javascript');
    }
  }
  assert.ok(wasm);
});

test('only the local player is exposed', async () => {
  assert.equal((await fetch(base + 'serve.mjs')).status, 404);
  assert.equal((await fetch(base, { method: 'POST' })).status, 405);
  const head = await fetch(base, { method: 'HEAD' });
  assert.equal(head.status, 200);
  assert.equal(await head.text(), '');
});
