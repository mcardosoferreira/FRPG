// Servidor local do painel de acompanhamento dos agentes.
// Serve index.html, o status.json (atualizado pelo Claude a cada etapa) e o ledger em texto.
// Uso: node tools/painel/server.js   →   http://127.0.0.1:4317
const http = require('http');
const fs = require('fs');
const path = require('path');

const PORT = 4317;
const here = __dirname;
const root = path.resolve(here, '..', '..');
const ledger = path.join(root, '.superpowers', 'sdd', '2026-12-20-futebol-manager-rpg-nucleo', 'progress.md');

function send(res, code, type, body) {
  res.writeHead(code, { 'Content-Type': type, 'Cache-Control': 'no-store' });
  res.end(body);
}

http.createServer((req, res) => {
  const url = req.url.split('?')[0];
  try {
    if (url === '/' || url === '/index.html') return send(res, 200, 'text/html; charset=utf-8', fs.readFileSync(path.join(here, 'index.html')));
    if (url === '/status.json') {
      const f = path.join(here, 'status.json');
      return send(res, 200, 'application/json; charset=utf-8', fs.existsSync(f) ? fs.readFileSync(f) : '{"tasks":[],"events":[]}');
    }
    if (url === '/ledger') return send(res, 200, 'text/plain; charset=utf-8', fs.existsSync(ledger) ? fs.readFileSync(ledger) : '(ledger ainda não criado)');
    send(res, 404, 'text/plain', 'não encontrado');
  } catch (e) {
    send(res, 500, 'text/plain', String(e));
  }
}).listen(PORT, '127.0.0.1', () => console.log(`Painel em http://127.0.0.1:${PORT}`));
