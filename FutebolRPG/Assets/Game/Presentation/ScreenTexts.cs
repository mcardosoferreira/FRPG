using System.Collections.Generic;

namespace Game.Presentation
{
    // Frases montadas a partir dos view models das telas de leitura (hub e ficha).
    // Ficam aqui, com teste, para os scripts de tela só copiarem o texto para o Label.
    public static class ScreenTexts
    {
        // ---- Tela inicial, slots e configurações ----

        // Só um texto na tela inicial: o jogo não tem controle de versões.
        public const string Version = "Versão 0.1";

        public const string NoCareer = "Nenhuma carreira salva.";
        public const string NoCareerOpens = "As carreiras salvas não puderam ser abertas. Veja em Carregar Jogo.";
        public const string SlotEmpty = "Vazio";
        public const string SlotBroken = "Arquivo com problema";

        public static string SlotName(int slot) => "Slot " + (slot + 1);

        // "Temporada 2026, rodada 5 de 14": a rodada é a próxima a ser jogada.
        public static string CareerMoment(Game.Core.GameSession g)
            => g.IsSeasonOver ? $"Temporada {g.State.Year} encerrada"
                              : $"Temporada {g.State.Year}, rodada {g.State.CurrentRound + 1} de {g.State.Schedule.Count}";

        public const string LoadGameTitle = "Carregar jogo";
        public const string NewGameSlotTitle = "Escolha o slot";
        public static string NewGameSlotHint(string team) => "Novo jogo com " + team + ". Onde guardar esta carreira?";
        public const string LoadGameHint = "Escolha a carreira para continuar.";
        public const string LoadSlot = "Carregar";
        public const string UseSlot = "Usar este slot";
        public const string DeleteSlot = "Apagar";

        public static string DeleteSlotConfirm(SlotViewModel s)
            => $"Apagar a carreira do {SlotName(s.Slot)} ({s.Title})? Não dá para desfazer.";

        public static string ReplaceSlotConfirm(SlotViewModel s)
            => s.CanLoad
                ? $"O {SlotName(s.Slot)} já tem a carreira {s.Title} ({s.Details}). Ela será substituída quando você salvar o novo jogo."
                : $"O arquivo do {SlotName(s.Slot)} não abre. Ele será guardado à parte quando você salvar o novo jogo.";

        public const string ReplaceSlot = "Usar mesmo assim";

        public static string Strength(int tier)
        {
            switch (tier)
            {
                case 4: return "Muito forte";
                case 3: return "Forte";
                case 2: return "Médio";
                default: return "Fraco";
            }
        }

        public const string Settings = "Configurações";
        public const string SaveGame = "Salvar";
        public const string BackToStart = "Voltar à tela inicial";
        public const string Close = "Fechar";
        public const string Saved = "Jogo salvo.";
        public const string SavedWithoutDraft = "Jogo salvo, sem as mudanças que você ainda não confirmou nesta tela.";

        public const string UnsavedLeave = "Você tem progresso não salvo. O que fazer antes de sair?";
        public const string UnsavedQuitInMatch = "A partida em andamento não pode ser salva. Se fechar agora, você volta para o último jogo salvo.";
        public const string SaveAndLeave = "Salvar e sair";
        public const string LeaveWithoutSaving = "Sair sem salvar";

        public static string SlotsFailed(string detail) => "Não foi possível ler as carreiras salvas: " + detail;
        public static string DeleteFailed(string detail) => "Não foi possível apagar a carreira: " + detail;

        // ---- Hub da semana ----

        public static string Round(WeekHubViewModel vm) => $"Rodada {vm.Round} de {vm.TotalRounds}";

        // No topo: "Rodada 3 de 14, contra Tubarões em casa". No fim da temporada não há adversário (posição 0).
        public static string NextMatch(WeekHubViewModel vm)
        {
            if (vm.OpponentPosition == 0) return Round(vm) + ", sem próxima partida";
            return $"{Round(vm)}, contra {vm.OpponentName} {(vm.IsHome ? "em casa" : "fora")}";
        }

        public const string PlayMatch = "Jogar partida";

        public static string LineupTitle(WeekHubViewModel vm) => "Escalação, " + vm.FormationName;

        // A lista "Esta semana": a situação de cada tarefa.
        public static string EventsTask(WeekHubViewModel vm)
            => vm.PendingEvents == 0 ? "Nada pendente" : vm.PendingEvents == 1 ? "1 pendente" : $"{vm.PendingEvents} pendentes";

        public static string TrainingTask(WeekHubViewModel vm) => vm.TrainingDone ? "Feito" : "A fazer";

        public static string LineupTask(WeekHubViewModel vm) => vm.LineupReady ? vm.FormationName + " definido" : "Incompleta";

        public static string CoachTask(WeekHubViewModel vm)
            => vm.SkillPoints == 0 ? "Nenhum ponto" : vm.SkillPoints == 1 ? "1 ponto para usar" : $"{vm.SkillPoints} pontos para usar";

        // "" quando não há ofertas (a tela esconde a linha).
        public static string TraitOffers(WeekHubViewModel vm)
        {
            if (vm.PendingTraitOffers == 0) return "";
            if (vm.PendingTraitOffers == 1) return "1 oferta pendente";
            return $"{vm.PendingTraitOffers} ofertas pendentes";
        }

        // Sair do treino ou da escalação sem confirmar.
        public const string LeaveDraft = "Você fez mudanças que ainda não confirmou. Se sair agora, elas se perdem.";
        public const string LeaveDraftConfirm = "Sair sem confirmar";
        public const string LeaveDraftCancel = "Ficar na tela";

        // "" quando o técnico ainda não revela a escalação do adversário.
        public static string OpponentLineup(WeekHubViewModel vm)
            => vm.OpponentLineup.Count == 0 ? "" : "Escalação deles: " + string.Join(", ", vm.OpponentLineup);

        // ---- Ficha do jogador ----

        public static string SheetHeader(PlayerSheetViewModel s)
            => $"{s.PositionName} · {s.Age} anos" + (s.IsYouth ? " · base" : "");

        public static string LevelXp(PlayerSheetViewModel s)
            => s.XpForNext == 0
                ? $"Nível {s.Level} · no potencial máximo"
                : $"Nível {s.Level} · XP {s.Xp} / {s.XpForNext} para o próximo";

        // Quanto da barra de XP fica cheia (0 a 1). No potencial máximo, cheia.
        public static float XpProgress(PlayerSheetViewModel s) => XpProgress(s.Xp, s.XpForNext);

        // xpForNext 0 = já está no potencial (barra cheia).
        public static float XpProgress(int xp, int xpForNext)
        {
            if (xpForNext == 0) return 1f;
            float p = (float)xp / xpForNext;
            return p < 0f ? 0f : p > 1f ? 1f : p;
        }

        public static string SeasonGains(PlayerSheetViewModel s)
        {
            var partes = new List<string>();
            if (s.LevelsThisSeason == 1) partes.Add("+1 nível");
            if (s.LevelsThisSeason > 1) partes.Add($"+{s.LevelsThisSeason} níveis");
            partes.AddRange(s.TraitsThisSeason);
            return partes.Count == 0 ? "Nesta temporada: nada novo ainda." : "Nesta temporada: " + string.Join(" · ", partes);
        }

        // ---- Elenco ----

        // Marcadores ao lado do nome: "TITULAR", "BASE", os dois ou "" (nenhum).
        public static string SquadTags(SquadViewModel.Row r)
        {
            var partes = new List<string>();
            if (r.IsStarter) partes.Add("TITULAR");
            if (r.IsYouth) partes.Add("BASE");
            return string.Join(" · ", partes);
        }

        // ---- Ficha: casos vazios ----

        public const string PlayerNotFound = "Jogador não encontrado.";

        // "" quando o jogador tem traços (a tela então lista os traços).
        public static string TraitsEmpty(PlayerSheetViewModel s) => s.Traits.Count == 0 ? "Nenhum traço ainda." : "";

        // ---- Eventos, treino e técnico ----

        public const string NoEvents = "Nenhum evento pendente esta semana.";

        public static string EventsLeft(int pending)
            => pending == 1 ? "1 evento pendente" : $"{pending} eventos pendentes";

        public static string EventSubject(string name) => "Jogador do evento: " + name;

        public static string TrainingSlots(TrainingViewModel vm) => $"{vm.Assignments.Count} de {vm.Slots} vagas";

        // Pergunta antes de confirmar o treino com vaga livre.
        public static string TrainingOpenSlots(TrainingViewModel vm)
        {
            string livres = vm.OpenSlots == 1 ? "Ainda há 1 vaga livre" : $"Ainda há {vm.OpenSlots} vagas livres";
            return $"{livres} no treino desta semana ({vm.Assignments.Count} de {vm.Slots} ocupadas). Quer confirmar mesmo assim?";
        }

        public static string TrainingHint(TrainingViewModel vm)
            => $"Quem treina ganha XP e soma {vm.FatigueGain} de fadiga; quem fica de fora recupera";

        public static string LevelShort(int level) => "Nv " + level;

        // "12 → 22" para quem está no treino; só "12" para os outros.
        public static string FatigueForecast(TrainingViewModel.Row r)
            => r.FatigueForecast > r.Fatigue ? $"{r.Fatigue} → {r.FatigueForecast}" : r.Fatigue.ToString();

        public const string TrainingConfirmed = "Treino feito.";

        // Uma linha por subida de nível ("Caio subiu para o nível 4"), separadas por quebra de linha.
        // "" se ninguém subiu (a tela não mostra aviso).
        public static string LevelUps(Game.Core.GameSession g, IEnumerable<Game.Core.LevelUp> ups)
        {
            var lines = new List<string>();
            foreach (var up in ups)
            {
                string name = g.UserTeam.Find(up.PlayerId)?.Name ?? "Jogador";
                string line = $"{name} subiu para o nível {up.NewLevel}";
                if (up.TraitOffer != null && up.TraitOffer.Count > 0) line += " · nova oferta de traço";
                lines.Add(line);
            }
            return string.Join("\n", lines);
        }

        public static string CoachAttributes(CoachViewModel vm)
            => $"Tática {vm.Tatica} · Carisma {vm.Carisma} · Leitura de jogo {vm.LeituraDeJogo}";

        public static string CoachPerks(CoachViewModel vm)
            => $"{vm.ActionPointsPerMatch} PA por partida · {vm.TrainingSlots} vagas de treino";

        public static string SkillPoints(CoachViewModel vm)
            => vm.SkillPoints == 1 ? "1 ponto de habilidade" : $"{vm.SkillPoints} pontos de habilidade";

        public static string SkillCost(CoachViewModel.Node n) => n.Cost == 1 ? "custa 1 ponto" : $"custa {n.Cost} pontos";

        public static string SkillRequires(CoachViewModel.Node n) => n.RequiresName == null ? "" : "Requer: " + n.RequiresName;

        public static string SkillBought(string name) => "Habilidade comprada: " + name;

        // ---- Escalação e formação ----

        public static string LineupMissing(int n) => n == 1 ? "Falta 1 jogador." : $"Faltam {n} jogadores.";
        public const string LineupDuplicate = "Mesmo jogador em dois lugares.";
        public const string LineupConfirmed = "Escalação confirmada.";

        // Lugares fora do campo, na lista do elenco.
        public const string PlaceBench = "Banco";
        public const string PlaceOut = "Fora";
        public const string OutOption = "Fora da lista";
        public const string FreeSeat = "livre";

        // Quanto o jogador perde fora de posição: "−20%".
        public static string Penalty(float fraction) => $"−{System.Math.Round(fraction * 100)}%";

        // "Lucas (MEI) jogando de ZAG: −20%": a posição dele, a do slot e a perda nos atributos.
        public static string LineupOutOfPosition(string name, Game.Core.Position own, Game.Core.Position slot, float penalty)
            => $"{name} ({Texts.PositionShort(own)}) jogando de {Texts.PositionShort(slot)}: {Penalty(penalty)}";

        // Menu de posição: "ZAG · Caio Lima · −5%" (sem ocupante: "livre"; sem perda: nada no fim).
        public static string SlotOption(Game.Core.Position slot, string occupant, float penalty)
            => $"{Texts.PositionShort(slot)} · {occupant ?? FreeSeat}" + (penalty > 0 ? " · " + Penalty(penalty) : "");

        public static string BenchOption(int used, int size)
            => used >= size ? $"Banco cheio ({used} de {size})" : $"Banco ({used} de {size})";

        // "Caio Lima (MEI): escolha a posição"
        public static string ChoosePlace(LineupViewModel.PlayerRow r) => $"{r.Name} ({r.PositionShort}): escolha a posição";

        public static string BenchTitle(LineupViewModel vm) => $"Banco de reservas {vm.Bench.Count}/{vm.BenchSeats.Count}";

        // Dica embaixo da tática: o que fazer agora.
        public static string LineupHint(LineupViewModel.PlayerRow selected)
            => selected == null ? "Clique num jogador e depois no lugar dele, ou arraste"
                                : $"{selected.Name}: clique no lugar de destino";

        // Pergunta antes de confirmar com cadeira livre no banco.
        public static string LineupOpenBench(LineupViewModel vm)
        {
            string livres = vm.OpenBenchSeats == 1 ? "Ainda há 1 vaga livre" : $"Ainda há {vm.OpenBenchSeats} vagas livres";
            return $"{livres} no banco de reservas ({vm.Bench.Count} de {vm.BenchSeats.Count} ocupadas). Quer confirmar mesmo assim?";
        }

        public static string LineupTired(string name, int fatigue) => $"{name} está cansado: {fatigue}";

        // O que o botão do slot mostra no campo: a posição do slot e o sobrenome de quem joga ("—" se vazio).
        public static string PitchSlot(LineupViewModel vm, LineupViewModel.Slot slot)
        {
            var row = vm.RowOf(slot.PlayerId);
            return Texts.PositionShort(slot.Position) + "\n" + (row == null ? "—" : ShortName(row.Name));
        }

        // Cartão da tática e do banco: o sobrenome e o nível ("Ovr 3").
        public static string CardName(LineupViewModel.PlayerRow r) => ShortName(r.Name);
        public static string CardLevel(LineupViewModel.PlayerRow r) => "Ovr " + r.Level;

        // Cadeira do banco: a posição de origem e o sobrenome, ou "livre".
        public static string BenchSeat(LineupViewModel.PlayerRow r)
            => r == null ? FreeSeat : r.PositionShort + " " + ShortName(r.Name);

        static string ShortName(string name) => name.Substring(name.LastIndexOf(' ') + 1);

        // ---- Partida: motivos de ordem desligada (além de Texts.Order) ----

        public const string OrderNoSubstitutionsLeft = "Sem substituições restantes.";
        public const string OrderBenchEmpty = "Ninguém no banco pode entrar.";
        public const string OrderTacticActive = "Essa ordem tática já está ativa.";

        // ---- Partida: tela ----

        // Título do painel de PA, pelo tipo da pausa.
        public static string DecisionTitle(Game.Core.DecisionKind kind)
        {
            switch (kind)
            {
                case Game.Core.DecisionKind.Inicio: return "Início";
                case Game.Core.DecisionKind.AposSofrerGol: return "Depois do gol sofrido";
                case Game.Core.DecisionKind.Intervalo: return "Intervalo";
                case Game.Core.DecisionKind.RetaFinal: return "Reta final";
                default: return kind.ToString();
            }
        }

        // "Leões 2 × 1 Tubarões": mandante sempre à esquerda.
        public static string Scoreboard(string home, int homeGoals, int awayGoals, string away)
            => $"{home} {homeGoals} × {awayGoals} {away}";

        public static string MatchMinute(int minute) => $"{minute}'";

        public static string ActionPointsLeft(int pa) => pa == 1 ? "1 PA restante" : $"{pa} PA restantes";

        // Texto do botão da ordem: nome e custo.
        public static string OrderButton(OrderOption o) => $"{o.Name} · {o.Cost} PA";

        // Resultado da ordem no painel: null = deu certo; senão, a mensagem de erro.
        public const string OrderGiven = "Ordem dada.";
        public static string OrderFeedback(string error) => error ?? OrderGiven;
        // Ordem dada em estratégia; recusa em tensão (erro).
        public static string OrderFeedbackClass(string error) => error == null ? "acento-estrategia" : "acento-tensao";

        // O botão "Rápido" vira "Velocidade normal" enquanto o modo rápido está ligado.
        public static string SpeedButton(bool fast) => fast ? "Velocidade normal" : "Rápido";

        // A tela da partida aberta sem uma partida em andamento nem um pedido novo do hub.
        public const string NoMatchInProgress = "Nenhuma partida em andamento.";

        // Uma linha das listas da substituição: "Caio Lima (MEI)".
        public static string SubstitutionRow(Game.Core.Player p) => $"{p.Name} ({Texts.PositionShort(p.Position)})";

        // ---- Pós-jogo ----

        // O pós-jogo aberto sem o relatório da rodada (não deveria acontecer).
        public const string NoPostMatch = "Não há pós-jogo para mostrar.";
        public const string LevelUpTitle = "Subiu de nível!";
        public const string PostMatchContinue = "Continuar";
        public const string ChooseTraitButton = "Escolher traço";
        public const string TraitAlreadyChosen = "Traço já escolhido";
        public const string NoOfferToOpen = "Sem oferta de traço";

        // "↑ Subiu de 5º para 3º na tabela", "↓ Caiu ...", "= Continua em 2º na tabela".
        public static string PositionChange(int before, int now)
        {
            if (now < before) return $"↑ Subiu de {before}º para {now}º na tabela";
            if (now > before) return $"↓ Caiu de {before}º para {now}º na tabela";
            return $"= Continua em {now}º na tabela";
        }

        // Nota com uma casa decimal e vírgula: 7,3.
        public static string RatingText(float rating)
            => rating.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');

        public static string XpGained(int xp) => $"+{xp} XP";

        public static string LevelUpCard(string name, int newLevel, string attributeText)
            => $"{name} subiu para o nível {newLevel} · {attributeText}";

        // Linha da lista de notas: "7,3 · 90 min · 1 gol" (gols só quando houve).
        public static string RatingRowDetail(int minutes, int goals)
        {
            string gols = goals == 0 ? "" : goals == 1 ? " · 1 gol" : $" · {goals} gols";
            return $"{minutes} min{gols}";
        }

        // ---- Escolha de traço ----

        public static string TraitChoiceTitle(string playerName) => "Novo traço para " + playerName;
        public static string TraitCardPositions(string positions) => "Posições: " + positions;
        public const string NoTraitAvailable = "Nenhum traço disponível para ele agora";
        public const string TraitOfferNotFound = "Oferta de traço não encontrada.";
        public const string TraitCardPick = "Escolher";
        public const string TraitCardUnavailable = "Não vale mais para ele";
        // Sem opção válida o botão vira "Continuar" (a oferta fica pendente); com opção, "Escolher depois".
        public static string TraitLaterButton(bool noneAvailable) => noneAvailable ? "Continuar" : "Escolher depois";
        public const string TraitNowHas = "Traço escolhido: ";

        // ---- Fim de temporada ----

        public static string Champion(string teamName) => "Campeão: " + teamName;
        public static string FinalPosition(int position) => $"Você terminou em {position}º";

        public static string BoardObjective(int topN, bool met)
            => met ? $"Objetivo cumprido: terminar entre os {topN} primeiros."
                   : $"Objetivo não cumprido: a diretoria queria o time entre os {topN} primeiros.";

        // "" sem ofertas; senão quantas escolhas de traço ainda estão pendentes.
        public static string SeasonPendingOffers(int n)
            => n == 0 ? "" : n == 1 ? "1 escolha de traço ainda pendente" : $"{n} escolhas de traço ainda pendentes";

        public const string SeasonHistoryTitle = "A história do seu elenco";

        // "Caio · +2 níveis · Faro de Gol, Líder".
        public static string SeasonPlayer(string name, int levels, IList<string> traitNames)
        {
            var partes = new List<string> { name };
            if (levels == 1) partes.Add("+1 nível");
            else if (levels > 1) partes.Add($"+{levels} níveis");
            if (traitNames.Count > 0) partes.Add(string.Join(", ", traitNames));
            if (partes.Count == 1) partes.Add("sem novidades");
            return string.Join(" · ", partes);
        }


        // ---- Avisos do GameApp ----

        public const string ScreenNotReady = "Esta tela chega numa próxima versão.";
        public static string ScreenFailed(string detail) => "Não foi possível abrir a tela: " + detail;
        public static string SaveFailed(string detail) => "Não foi possível salvar: " + detail;
        public const string ActionFailed = "Algo deu errado e a ação não foi feita.";
        public const string Confirm = "Confirmar";
        public const string Cancel = "Cancelar";
        public const string Buy = "Comprar";
        public const string CloseList = "Fechar";
        public static string NewSeasonFailed(string detail) => "Não foi possível começar a temporada: " + detail;
    }
}
