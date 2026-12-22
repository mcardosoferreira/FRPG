using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Escalação e formação. Mexe só no rascunho (formação + quem está em cada slot);
    // quem confirma é a tela, com g.SetLineup(FormationId, ToIds()) dentro de Act.
    public class LineupViewModel
    {
        // Um lugar do campo: a posição que o slot pede, quem está nele (null = vazio) e o ponto no campo.
        public class Slot
        {
            public int Index;
            public Position Position;
            public string PlayerId;
            public float X, Y;
        }

        // Um jogador para as listas (banco e escolha). Moral e fadiga são lidas da sessão na hora.
        public class PlayerRow
        {
            public string Id, Name, PositionShort;
            public Position Position;
            public int Morale, Fatigue;
            // Já está no slot que se está escolhendo (só vale em Candidates).
            public bool IsCurrent;
        }

        readonly GameSession g;
        string formationId;
        readonly List<Slot> slots = new List<Slot>();

        public string FormationId => formationId;
        public IReadOnlyList<Slot> Slots => slots;

        // Todas as formações dos dados, em ordem de id (a mesma ordem que o Core usa).
        public IReadOnlyList<FormationDef> Formations
            => g.Data.Formations.Values.OrderBy(f => f.Id, StringComparer.Ordinal).ToList();

        // O rascunho começa igual à escalação da sessão: o id de índice i joga no slot i.
        public LineupViewModel(GameSession g)
        {
            this.g = g;
            var team = g.UserTeam;
            formationId = g.Data.Formations.ContainsKey(team.FormationId)
                ? team.FormationId
                : Formations[0].Id;
            BuildSlots(formationId);
            for (int i = 0; i < slots.Count && i < team.LineupIds.Count; i++)
                slots[i].PlayerId = team.LineupIds[i];
        }

        void BuildSlots(string id)
        {
            slots.Clear();
            var positions = g.Data.Formations[id].Slots;
            var points = PitchLayout.Points(positions);
            for (int i = 0; i < positions.Length; i++)
                slots.Add(new Slot { Index = i, Position = positions[i], X = points[i].x, Y = points[i].y });
        }

        // Quem não está em nenhum slot, na ordem do elenco. Lido do elenco a cada chamada.
        public IReadOnlyList<string> Bench
        {
            get
            {
                var placed = new HashSet<string>(slots.Where(s => s.PlayerId != null).Select(s => s.PlayerId));
                return g.UserTeam.Squad.Where(p => !placed.Contains(p.Id)).Select(p => p.Id).ToList();
            }
        }

        // Troca a formação e mantém quem ainda cabe: cada titular vai para o primeiro slot livre da
        // mesma posição. Quem não cabe vai para o banco. Formação desconhecida não muda nada.
        public void SetFormation(string id)
        {
            if (id == null || !g.Data.Formations.ContainsKey(id)) return;
            var antigos = slots.Where(s => s.PlayerId != null).ToList();
            formationId = id;
            BuildSlots(id);
            foreach (var velho in antigos)
            {
                var player = g.UserTeam.Find(velho.PlayerId);
                if (player == null) continue;
                var livre = slots.FirstOrDefault(s => s.PlayerId == null && s.Position == player.Position);
                if (livre != null) livre.PlayerId = velho.PlayerId;
            }
        }

        // Põe o jogador no slot. Se ele já está em outro slot, os dois trocam de lugar;
        // se veio do banco, quem estava no slot vai para o banco. Pedido inválido não muda nada.
        public void Put(int slotIndex, string playerId)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count) return;
            if (playerId == null || g.UserTeam.Find(playerId) == null) return;
            var alvo = slots[slotIndex];
            var origem = slots.FirstOrDefault(s => s.PlayerId == playerId);
            if (origem == alvo) return;
            if (origem != null) origem.PlayerId = alvo.PlayerId; // null se o alvo estava vazio
            alvo.PlayerId = playerId;
        }

        public void Clear(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count) return;
            slots[slotIndex].PlayerId = null;
        }

        // Escalação automática: a mesma escolha da IA (formação e titulares).
        public void Auto()
        {
            var (id, ids) = AiManager.ChooseLineup(g.UserTeam, g.Data);
            formationId = id;
            BuildSlots(id);
            for (int i = 0; i < slots.Count && i < ids.Count; i++) slots[i].PlayerId = ids[i];
        }

        // Os ids na ordem dos slots, sem os vazios: o formato que o SetLineup pede.
        public List<string> ToIds() => slots.Where(s => s.PlayerId != null).Select(s => s.PlayerId).ToList();

        // null = pode confirmar. A regra final é a do Core (LineupError); aqui só acrescentamos
        // as mensagens que o rascunho conhece melhor (quantos faltam, repetido).
        public string Validate()
        {
            var ids = ToIds();
            if (ids.Distinct().Count() != ids.Count) return ScreenTexts.LineupDuplicate;
            int faltam = slots.Count - ids.Count;
            if (faltam > 0) return ScreenTexts.LineupMissing(faltam);
            return GameSession.LineupError(g.UserTeam, ids);
        }

        // Por que não dá para confirmar (null = dá). Com a temporada acabada nada mais muda.
        public string ConfirmBlockedReason => g.IsSeasonOver ? "A temporada acabou." : Validate();
        public bool CanConfirm => ConfirmBlockedReason == null;

        // Com a temporada acabada nada mexe: a tela desliga formação, slots e "Automático".
        public bool Frozen => g.IsSeasonOver;

        // Avisos de quem vai jogar: fora de posição (permitido) e cansado (fadiga >= limite do tuning).
        public List<string> Warnings()
        {
            var avisos = new List<string>();
            int limite = g.Data.Tuning.AiLineupMaxFatigue;
            foreach (var s in slots)
            {
                var p = s.PlayerId == null ? null : g.UserTeam.Find(s.PlayerId);
                if (p == null) continue;
                if (p.Position != s.Position)
                    avisos.Add(ScreenTexts.LineupOutOfPosition(p.Name, p.Position, s.Position));
                if (p.Fatigue >= limite)
                    avisos.Add(ScreenTexts.LineupTired(p.Name, p.Fatigue));
            }
            return avisos;
        }

        // A linha de um jogador, com moral e fadiga de AGORA.
        public PlayerRow RowOf(string playerId)
        {
            var p = g.UserTeam.Find(playerId);
            if (p == null) return null;
            return new PlayerRow
            {
                Id = p.Id,
                Name = p.Name,
                Position = p.Position,
                PositionShort = Texts.PositionShort(p.Position),
                Morale = p.Morale,
                Fatigue = p.Fatigue,
            };
        }

        public List<PlayerRow> BenchRows() => Bench.Select(RowOf).ToList();

        // Quem pode ir para este slot: todo o elenco que não está em outro slot (o atual inclusive,
        // marcado). Quem joga na posição do slot vem primeiro; fora isso vale a ordem do elenco.
        public List<PlayerRow> Candidates(int slotIndex)
        {
            if (slotIndex < 0 || slotIndex >= slots.Count) return new List<PlayerRow>();
            var slot = slots[slotIndex];
            var outros = new HashSet<string>(slots.Where(s => s != slot && s.PlayerId != null).Select(s => s.PlayerId));
            return g.UserTeam.Squad
                .Where(p => !outros.Contains(p.Id))
                .OrderBy(p => p.Position == slot.Position ? 0 : 1)
                .Select(p =>
                {
                    var row = RowOf(p.Id);
                    row.IsCurrent = p.Id == slot.PlayerId;
                    return row;
                })
                .ToList();
        }
    }
}
