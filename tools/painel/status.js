// Atualiza tools/painel/status.json, lido pelo painel.
// node status.js init
// node status.js task <n> <status> [campo=valor ...]   (status: aguardando|implementando|revisao|correcao|concluida|bloqueada)
// node status.js event "<texto>"
// node status.js phase "<texto>"
const fs = require('fs');
const path = require('path');
const file = path.join(__dirname, 'status.json');
const TITLES = ['Projeto, script de testes e gerador aleatório', 'Modelo e carregamento de dados', 'Liga: geração, calendário e tabela',
  'Motor da partida, ordens e relatório', 'Traços e sinergias em campo', 'Progressão: XP, níveis, traços e treino', 'Eventos da semana',
  'Técnico: árvore de habilidades e PA', 'Temporada: sessão, times do computador e save', 'Balanceamento automático contra as metas'];
const now = () => new Date().toISOString();
let s = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : null;
const [cmd, ...a] = process.argv.slice(2);
if (cmd === 'init' || !s) {
  s = { branch: 'futebol-manager-rpg-nucleo', phase: 'Preparando', updated: now(), events: [], tasks: TITLES.map((title, i) => ({ n: i + 1, title, status: 'aguardando' })) };
}
if (cmd === 'task') {
  const t = s.tasks[Number(a[0]) - 1];
  t.status = a[1];
  for (const kv of a.slice(2)) { const i = kv.indexOf('='); const k = kv.slice(0, i), v = kv.slice(i + 1); if (v === '') delete t[k]; else t[k] = v; }
} else if (cmd === 'event') s.events.push({ t: now(), text: a.join(' ') });
else if (cmd === 'phase') s.phase = a.join(' ');
s.events = s.events.slice(-200);
s.updated = now();
fs.writeFileSync(file, JSON.stringify(s, null, 2));
console.log('ok');
