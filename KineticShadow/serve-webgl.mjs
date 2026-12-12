import http from "node:http";
import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const rootDir = path.join(__dirname, "Builds", "WebGL");
const port = Number(process.env.PORT || 5173);

const mimeTypes = {
  ".html": "text/html; charset=utf-8",
  ".js": "application/javascript; charset=utf-8",
  ".mjs": "application/javascript; charset=utf-8",
  ".css": "text/css; charset=utf-8",
  ".json": "application/json; charset=utf-8",
  ".wasm": "application/wasm",
  ".data": "application/octet-stream",
  ".symbols.json": "application/json; charset=utf-8",
  ".png": "image/png",
  ".jpg": "image/jpeg",
  ".jpeg": "image/jpeg",
  ".svg": "image/svg+xml",
  ".ico": "image/x-icon",
};

const server = http.createServer((req, res) => {
  const urlPath = decodeURIComponent((req.url || "/").split("?")[0]);
  let filePath = path.join(rootDir, urlPath === "/" ? "index.html" : urlPath);

  if (!filePath.startsWith(rootDir)) {
    res.writeHead(403);
    res.end("Forbidden");
    return;
  }

  if (!fs.existsSync(filePath) || fs.statSync(filePath).isDirectory()) {
    filePath = path.join(rootDir, "index.html");
  }

  const headers = {
    "Cache-Control": "no-cache",
    "Access-Control-Allow-Origin": "*",
  };

  let ext = path.extname(filePath).toLowerCase();
  if (ext === ".gz") {
    headers["Content-Encoding"] = "gzip";
    ext = path.extname(filePath.slice(0, -3)).toLowerCase();
  } else if (ext === ".br") {
    headers["Content-Encoding"] = "br";
    ext = path.extname(filePath.slice(0, -3)).toLowerCase();
  }

  headers["Content-Type"] = mimeTypes[ext] || "application/octet-stream";

  try {
    const stat = fs.statSync(filePath);
    headers["Content-Length"] = stat.size;
    res.writeHead(200, headers);
    fs.createReadStream(filePath).pipe(res);
  } catch (err) {
    res.writeHead(500);
    res.end("Server error: " + err.message);
  }
});

server.listen(port, "127.0.0.1", () => {
  console.log(`KINETIC SHADOW Unity WebGL server listening at http://localhost:${port}/`);
});
