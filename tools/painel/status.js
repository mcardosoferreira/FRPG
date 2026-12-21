// Atualiza tools/painel/status.json, lido pelo painel.
// node status.js init
// node status.js task <n> <status> [campo=valor ...]   (status: aguardando|implementando|revisao|correcao|concluida|bloqueada)
// node status.js event "<texto>"
// node status.js phase "<texto>"
const fs = require('fs');
const path = require('path');
const file = path.join(__dirname, 'status.json');
const TITLES = ['Zona da bola no relato', 'Assemblies, cena, tema e save em arquivo', 'Textos, fluxo de telas e view models de leitura',
  'Telas: início, hub, elenco, ficha e tabela', 'Semana: eventos, treino e técnico', 'Escalação e formação', 'MatchPlayer: andamento da partida',
  'Tela da partida: relato, campo 2D e PA', 'Pós-jogo, subida de nível e fim de temporada', 'Temporada pela interface e build do Windows'];
const now = () => new Date().toISOString();
let s = fs.existsSync(file) ? JSON.parse(fs.readFileSync(file, 'utf8')) : null;
const [cmd, ...a] = process.argv.slice(2);
if (cmd === 'init' || !s) {
  s = { branch: 'futebol-manager-rpg-telas', phase: 'Preparando', updated: now(), events: [], tasks: TITLES.map((title, i) => ({ n: i + 1, title, status: 'aguardando' })) };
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
