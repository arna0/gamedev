import { createServer } from 'node:http';
import { spawn } from 'node:child_process';
import { createReadStream, statSync } from 'node:fs';
import { extname } from 'node:path';
import { pipeline } from 'node:stream';

const root = new URL('./Builds/WebGL/', import.meta.url);
const address = 'http://127.0.0.1:8080/';
const openBrowser = process.argv.includes('--open');

function launch() {
  spawn('explorer.exe', [address], { stdio: 'ignore', windowsHide: true }).unref();
}

const types = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript',
  '.wasm': 'application/wasm',
  '.json': 'application/json',
};

const server = createServer((req, res) => {
  if (req.method !== 'GET' && req.method !== 'HEAD') {
    res.writeHead(405, { Allow: 'GET, HEAD' }).end();
    return;
  }

  const path = req.url.split('?')[0];
  const name = path === '/' ? 'index.html' : path.slice(1);
  if (name !== 'index.html' && !/^Build\/[\w-][\w.-]*$/.test(name)) {
    res.writeHead(404).end();
    return;
  }

  const file = new URL(name, root);
  const info = statSync(file, { throwIfNoEntry: false });
  if (!info?.isFile()) {
    res.writeHead(404).end('Missing Unity build. Run Kinetic Shadow > Build WebGL in Unity.');
    return;
  }

  // Unity ships precompressed files. The browser needs the original MIME type
  // for WebAssembly streaming and the encoding to decompress exactly once.
  const gz = name.endsWith('.gz');
  const extension = extname(gz ? name.slice(0, -3) : name);
  res.writeHead(200, {
    'Content-Type': types[extension] ?? 'application/octet-stream',
    'Content-Length': info.size,
    'Cache-Control': 'no-store',
    ...(gz && { 'Content-Encoding': 'gzip' }),
  });
  if (req.method === 'HEAD') res.end();
  else pipeline(createReadStream(file), res, error => {
    if (error && error.code !== 'ERR_STREAM_PREMATURE_CLOSE') console.error(error);
  });
});

server.on('error', async error => {
  if (openBrowser && error.code === 'EADDRINUSE') {
    const response = await fetch(address, { redirect: 'error' }).catch(() => null);
    if (response?.ok && (await response.text()).includes('<title>KINETIC SHADOW</title>')) {
      launch();
      return;
    }
  }
  console.error(error.message);
  process.exitCode = 1;
});

server.listen(8080, '127.0.0.1', () => {
  console.log('Kinetic Shadow (Unity) is running at ' + address);
  if (openBrowser) launch();
});
