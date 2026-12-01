const http = require('node:http');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');

const PORT = Number(process.env.PORT || 4200);
const API_HOST = process.env.API_HOST || '127.0.0.1';
const API_PORT = Number(process.env.API_PORT || 5000);
const STATIC_ROOT = path.resolve(__dirname, 'dist', 'isp-frontend', 'browser');

const MIME_TYPES = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'application/javascript; charset=utf-8',
  '.css': 'text/css; charset=utf-8',
  '.json': 'application/json; charset=utf-8',
  '.ico': 'image/x-icon',
  '.svg': 'image/svg+xml',
  '.png': 'image/png',
  '.jpg': 'image/jpeg',
  '.woff2': 'font/woff2'
};

const keepAliveAgent = new http.Agent({ keepAlive: true, maxSockets: 64 });

function proxyToBackend(req, res) {
  const headers = { ...req.headers, host: `${API_HOST}:${API_PORT}` };
  const proxyReq = http.request(
    {
      hostname: API_HOST,
      port: API_PORT,
      path: req.url,
      method: req.method,
      headers,
      agent: keepAliveAgent,
      timeout: 30000
    },
    (proxyRes) => {
      res.writeHead(proxyRes.statusCode || 502, proxyRes.headers);
      proxyRes.pipe(res, { end: true });
    }
  );

  proxyReq.on('timeout', () => {
    proxyReq.destroy(new Error('Upstream timeout'));
  });

  proxyReq.on('error', () => {
    if (!res.headersSent) {
      res.writeHead(502, { 'Content-Type': 'application/problem+json; charset=utf-8' });
    }
    res.end(
      JSON.stringify({
        title: 'Servicio temporalmente no disponible',
        detail: 'El servidor de aplicaciones se está iniciando o no responde. Intente nuevamente en unos segundos.',
        status: 502
      })
    );
  });

  req.pipe(proxyReq, { end: true });
}

function serveFile(req, res, filePath, isHashedAsset) {
  const ext = path.extname(filePath).toLowerCase();
  const contentType = MIME_TYPES[ext] || 'application/octet-stream';
  const cacheControl = isHashedAsset
    ? 'public, max-age=31536000, immutable'
    : 'no-cache, no-store, must-revalidate';

  const acceptEncoding = req.headers['accept-encoding'] || '';
  const compressible = ext === '.html' || ext === '.js' || ext === '.css' || ext === '.json' || ext === '.svg';

  const headers = {
    'Content-Type': contentType,
    'Cache-Control': cacheControl,
    'X-Content-Type-Options': 'nosniff'
  };

  const stream = fs.createReadStream(filePath);
  stream.on('error', () => {
    if (!res.headersSent) {
      res.writeHead(500);
    }
    res.end();
  });

  if (compressible && acceptEncoding.includes('gzip')) {
    headers['Content-Encoding'] = 'gzip';
    res.writeHead(200, headers);
    stream.pipe(zlib.createGzip({ level: zlib.constants.Z_BEST_SPEED })).pipe(res);
  } else {
    res.writeHead(200, headers);
    stream.pipe(res);
  }
}

const server = http.createServer((req, res) => {
  const rawUrl = req.url || '/';
  const urlPath = rawUrl.split('?')[0];

  if (urlPath.startsWith('/api/') || urlPath === '/api' || urlPath.startsWith('/swagger') || urlPath === '/health') {
    proxyToBackend(req, res);
    return;
  }

  let decodedPath = '/';
  try {
    decodedPath = decodeURIComponent(urlPath);
  } catch {
    res.writeHead(400);
    res.end();
    return;
  }

  const safeSuffix = path.normalize(decodedPath).replace(/^(\.\.[/\\])+/, '');
  const candidate = path.join(STATIC_ROOT, safeSuffix);

  if (!candidate.startsWith(STATIC_ROOT)) {
    res.writeHead(403);
    res.end();
    return;
  }

  if (fs.existsSync(candidate) && fs.statSync(candidate).isFile()) {
    const base = path.basename(candidate);
    const isHashed = /-[A-Z0-9]{8,}\.(js|css)$/i.test(base);
    serveFile(req, res, candidate, isHashed);
    return;
  }

  serveFile(req, res, path.join(STATIC_ROOT, 'index.html'), false);
});

server.keepAliveTimeout = 65000;
server.headersTimeout = 66000;
server.listen(PORT, '0.0.0.0');
