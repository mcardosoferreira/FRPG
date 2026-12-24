using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;

namespace Game.Presentation
{
    // Onde um jogador está na escalação.
    public enum PlaceKind { Slot, Bench, Out }

    // Um lugar da escalação: vaga do campo (índice na formação), cadeira do banco ou fora da lista.
    public struct Place
    {
        public PlaceKind Kind;
        public int Index;

        public static Place Slot(int index) => new Place { Kind = PlaceKind.Slot, Index = index };
        public static Place Bench(int index) => new Place { Kind = PlaceKind.Bench, Index = index };
        public static readonly Place Out = new Place { Kind = PlaceKind.Out };
    }

    // Escalação, banco e formação. Mexe só no rascunho; quem confirma é a tela,
    // com g.SetLineup(FormationId, ToIds(), ToBenchIds()) dentro de Act.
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

        // Uma linha da lista do elenco. Tudo é lido da sessão na hora.
        public class PlayerRow
        {
            public string Id, Name, PositionShort;
            public Position Position;
            public Place Place;
            public string PlaceText;
            public int Age, Level, Fatigue, FaceId;
            public bool IsTired;
            // Quanto perde na vaga em que está (0 = joga na posição dele ou não é titular).
            public float Penalty;
            // Os 8 atributos, na ordem de AllAttrs.
            public List<int> Values = new List<int>();
        }

        // Uma opção do menu de posição de um jogador.
        public class PlaceOption
        {
            public Place Place;
            public string Text;
            public float Penalty;
            public bool IsCurrent;
            public bool Enabled = true;
        }

        // Todos os atributos, na ordem das colunas da lista (qualquer um pode jogar em qualquer vaga).
        public static readonly IReadOnlyList<Attr> AllAttrs = (Attr[])Enum.GetValues(typeof(Attr));

        readonly GameSession g;
        string formationId;
        readonly List<Slot> slots = new List<Slot>();
        // Uma cadeira por vaga do banco (null = livre).
        readonly string[] bench;

        public string FormationId => formationId;
        public IReadOnlyList<Slot> Slots => slots;
        public IReadOnlyList<string> BenchSeats => bench;
        // Quem está no banco, sem as cadeiras livres.
        public IReadOnlyList<string> Bench => bench.Where(id => id != null).ToList();
        public int OpenBenchSeats => bench.Count(id => id == null);

        // Todas as formações dos dados, em ordem de id (a mesma ordem que o Core usa).
        public IReadOnlyList<FormationDef> Formations
            => g.Data.Formations.Values.OrderBy(f => f.Id, StringComparer.Ordinal).ToList();

        // O rascunho começa igual à escalação da sessão: o id de índice i joga no slot i.
        public LineupViewModel(GameSession g)
        {
            this.g = g;
            var team = g.UserTeam;
            bench = new string[g.Data.Tuning.BenchSize];
            formationId = g.Data.Formations.ContainsKey(team.FormationId)
                ? team.FormationId
                : Formations[0].Id;
            BuildSlots(formationId);
            for (int i = 0; i < slots.Count && i < team.LineupIds.Count; i++)
                slots[i].PlayerId = team.LineupIds[i];
            FillBench(team.BenchIds);
        }

        void BuildSlots(string id)
        {
            slots.Clear();
            var positions = g.Data.Formations[id].Slots;
            var points = PitchLayout.Points(positions);
            for (int i = 0; i < positions.Length; i++)
                slots.Add(new Slot { Index = i, Position = positions[i], X = points[i].x, Y = points[i].y });
        }

        void FillBench(IList<string> ids)
        {
            for (int i = 0; i < bench.Length; i++) bench[i] = i < ids.Count ? ids[i] : null;
        }

        // ---------- Onde cada um está ----------

        public Place PlaceOf(string playerId)
        {
            var slot = slots.FirstOrDefault(s => s.PlayerId == playerId);
            if (slot != null) return Place.Slot(slot.Index);
            int seat = Array.IndexOf(bench, playerId);
            return seat >= 0 ? Place.Bench(seat) : Place.Out;
        }

        // Quem está no lugar (null = livre, lugar inexistente ou fora da lista).
        public string PlayerAt(Place p)
        {
            if (!Exists(p) || p.Kind == PlaceKind.Out) return null;
            return p.Kind == PlaceKind.Slot ? slots[p.Index].PlayerId : bench[p.Index];
        }

        bool Exists(Place p) => p.Kind == PlaceKind.Out
            || (p.Index >= 0 && p.Index < (p.Kind == PlaceKind.Slot ? slots.Count : bench.Length));

        void SetAt(Place p, string playerId)
        {
            if (p.Kind == PlaceKind.Slot) slots[p.Index].PlayerId = playerId;
            else if (p.Kind == PlaceKind.Bench) bench[p.Index] = playerId;
        }

        // ---------- Mudanças ----------

        // Leva o jogador ao lugar. Se estiver ocupado, os dois trocam: quem estava lá vai para onde ele estava
        // (inclusive fora da lista). Pedido inválido não muda nada.
        public void Move(string playerId, Place target)
        {
            if (playerId == null || g.UserTeam.Find(playerId) == null || !Exists(target)) return;
            var origin = PlaceOf(playerId);
            string other = PlayerAt(target);
            if (other == playerId) return;
            SetAt(origin, other); // null se o destino estava livre
            SetAt(target, playerId);
        }

        // Os dois jogadores trocam de lugar, estejam onde estiverem (campo, banco ou fora da lista).
        public void Swap(string a, string b)
        {
            if (a == null || b == null || a == b || g.UserTeam.Find(a) == null || g.UserTeam.Find(b) == null) return;
            // "Fora" não é um lugar que se ocupa: nesse caso, quem está fora é que vai para o lugar do outro.
            if (PlaceOf(b).Kind == PlaceKind.Out) Move(b, PlaceOf(a));
            else Move(a, PlaceOf(b));
        }

        // Tira o jogador da vaga: vai para o banco ou, com o banco cheio, para fora da lista.
        public void Clear(int slotIndex)
        {
            string id = PlayerAt(Place.Slot(slotIndex));
            if (id != null) Move(id, FreeSeatOrOut());
        }

        Place FreeSeatOrOut()
        {
            int seat = Array.IndexOf(bench, null);
            return seat >= 0 ? Place.Bench(seat) : Place.Out;
        }

        // Troca a formação e mantém quem ainda cabe: cada titular vai para o primeiro slot livre da
        // posição em que estava jogando. Quem não cabe vai para o banco (ou para fora, com o banco cheio).
        public void SetFormation(string id)
        {
            if (id == null || !g.Data.Formations.ContainsKey(id)) return;
            var antigos = slots.Where(s => s.PlayerId != null).ToList();
            formationId = id;
            BuildSlots(id);
            foreach (var velho in antigos)
            {
                var livre = slots.FirstOrDefault(s => s.PlayerId == null && s.Position == velho.Position);
                SetAt(livre != null ? Place.Slot(livre.Index) : FreeSeatOrOut(), velho.PlayerId);
            }
        }

        // Escalação automática: a mesma escolha da IA (formação, titulares e banco).
        public void Auto()
        {
            var (id, ids) = AiManager.ChooseLineup(g.UserTeam, g.Data);
            formationId = id;
            BuildSlots(id);
            for (int i = 0; i < slots.Count && i < ids.Count; i++) slots[i].PlayerId = ids[i];
            FillBench(AiManager.ChooseBench(g.UserTeam, ids, g.Data.Tuning));
        }

        // Os ids na ordem dos slots, sem os vazios: o formato que o SetLineup pede.
        public List<string> ToIds() => slots.Where(s => s.PlayerId != null).Select(s => s.PlayerId).ToList();
        public List<string> ToBenchIds() => bench.Where(id => id != null).ToList();

        // O rascunho está diferente da escalação confirmada: sair da tela perderia a mudança.
        public bool HasChanges => !Frozen
            && (formationId != g.UserTeam.FormationId
                || !ToIds().SequenceEqual(g.UserTeam.LineupIds)
                || !ToBenchIds().SequenceEqual(g.UserTeam.BenchIds));

        // ---------- Validação e avisos ----------

        // null = pode confirmar. A regra final é a do Core; aqui só acrescentamos
        // as mensagens que o rascunho conhece melhor (quantos faltam, repetido).
        public string Validate()
        {
            var ids = ToIds();
            if (ids.Distinct().Count() != ids.Count) return ScreenTexts.LineupDuplicate;
            int faltam = slots.Count - ids.Count;
            if (faltam > 0) return ScreenTexts.LineupMissing(faltam);
            return GameSession.LineupError(g.UserTeam, ids)
                   ?? GameSession.BenchError(g.UserTeam, ids, ToBenchIds(), bench.Length);
        }

        // Por que não dá para confirmar (null = dá). Com a temporada acabada nada mais muda.
        public string ConfirmBlockedReason => g.IsSeasonOver ? "A temporada acabou." : Validate();
        public bool CanConfirm => ConfirmBlockedReason == null;

        // Com a temporada acabada nada mexe: a tela desliga tudo.
        public bool Frozen => g.IsSeasonOver;

        // Quanto o titular deste slot perde por jogar fora de posição (0 = nada, ou slot vazio).
        public float PenaltyAt(Slot s)
        {
            var p = s.PlayerId == null ? null : g.UserTeam.Find(s.PlayerId);
            return p == null ? 0 : PositionRules.Penalty(p.Position, s.Position, g.Data.Tuning);
        }

        bool IsTired(Player p) => p.Fatigue >= g.Data.Tuning.AiLineupMaxFatigue;

        // Avisos de quem vai jogar: fora de posição (com a perda) e cansado (fadiga >= limite do tuning).
        public List<string> Warnings()
        {
            var avisos = new List<string>();
            foreach (var s in slots)
            {
                var p = s.PlayerId == null ? null : g.UserTeam.Find(s.PlayerId);
                if (p == null) continue;
                if (p.Position != s.Position)
                    avisos.Add(ScreenTexts.LineupOutOfPosition(p.Name, p.Position, s.Position, PenaltyAt(s)));
                if (IsTired(p)) avisos.Add(ScreenTexts.LineupTired(p.Name, p.Fatigue));
            }
            return avisos;
        }

        // ---------- Linhas e menu ----------

        // A linha de um jogador, com os valores de AGORA.
        public PlayerRow RowOf(string playerId)
        {
            var p = playerId == null ? null : g.UserTeam.Find(playerId);
            if (p == null) return null;
            var place = PlaceOf(p.Id);
            bool starter = place.Kind == PlaceKind.Slot;
            return new PlayerRow
            {
                Id = p.Id,
                Name = p.Name,
                Position = p.Position,
                PositionShort = Texts.PositionShort(p.Position),
                Place = place,
                PlaceText = starter ? Texts.PositionShort(slots[place.Index].Position)
                          : place.Kind == PlaceKind.Bench ? ScreenTexts.PlaceBench : ScreenTexts.PlaceOut,
                Age = p.Age,
                Level = p.Level,
                FaceId = p.FaceId,
                Fatigue = p.Fatigue,
                IsTired = IsTired(p),
                Penalty = starter ? PenaltyAt(slots[place.Index]) : 0,
                Values = AllAttrs.Select(p.GetAttr).ToList(),
            };
        }

        // Os 6 atributos do cartão na tática e no banco. Titular: os que a vaga usa (quem improvisa no gol
        // mostra Reflexo e Posicionamento); reserva: os da posição dele.
        public List<(Attr attr, int value)> CardAttrs(PlayerRow row)
        {
            var p = g.UserTeam.Find(row.Id);
            var role = row.Place.Kind == PlaceKind.Slot ? slots[row.Place.Index].Position : p.Position;
            return PlayerSheetViewModel.AttrsOf(role).Select(a => (a, p.GetAttr(a))).ToList();
        }

        // O elenco todo: titulares pela posição em que jogam (GOL, ZAG, LAT, VOL, MEI, ATA), depois o banco,
        // depois quem está fora (na ordem do elenco). OrderBy mantém a ordem do elenco nos empates.
        public List<PlayerRow> SquadRows()
            => g.UserTeam.Squad.Select(p => RowOf(p.Id))
                .OrderBy(r => (int)r.Place.Kind)
                .ThenBy(r => r.Place.Kind == PlaceKind.Slot ? (int)slots[r.Place.Index].Position : 0)
                .ThenBy(r => r.Place.Index).ToList();

        // Para onde o jogador pode ir: as vagas da formação (com quem ocupa e a perda dele em cada uma),
        // o banco (desligado se estiver cheio) e fora da lista.
        public List<PlaceOption> PlaceOptions(string playerId)
        {
            var options = new List<PlaceOption>();
            var p = playerId == null ? null : g.UserTeam.Find(playerId);
            if (p == null) return options;
            var current = PlaceOf(playerId);
            foreach (var s in slots)
            {
                float penalty = PositionRules.Penalty(p.Position, s.Position, g.Data.Tuning);
                options.Add(new PlaceOption
                {
                    Place = Place.Slot(s.Index),
                    Penalty = penalty,
                    IsCurrent = s.PlayerId == playerId,
                    Text = ScreenTexts.SlotOption(s.Position, s.PlayerId == null ? null : g.UserTeam.Find(s.PlayerId)?.Name, penalty),
                });
            }
            bool onBench = current.Kind == PlaceKind.Bench;
            var seat = onBench ? current : FreeSeatOrOut();
            options.Add(new PlaceOption
            {
                Place = seat,
                IsCurrent = onBench,
                Enabled = seat.Kind == PlaceKind.Bench,
                Text = ScreenTexts.BenchOption(bench.Length - OpenBenchSeats, bench.Length),
            });
            options.Add(new PlaceOption { Place = Place.Out, IsCurrent = current.Kind == PlaceKind.Out, Text = ScreenTexts.OutOption });
            return options;
        }
    }
}
