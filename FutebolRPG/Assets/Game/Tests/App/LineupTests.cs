using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Presentation;
using Game.Unity;
using NUnit.Framework;

namespace Game.App.Tests
{
    // Escalação e formação: só a parte de regra (view model + textos), sem UI Toolkit.
    public class LineupTests
    {
        static GameSession Nova(ulong seed) => GameSession.NewSeason(GameDataProvider.Load(), seed);

        // Monta um 4-4-2 completo e na posição certa, escolhendo do elenco quem joga em cada slot.
        static LineupViewModel Com442(GameSession g)
        {
            var vm = new LineupViewModel(g);
            vm.SetFormation("4-4-2");
            var usados = new HashSet<string>();
            foreach (var slot in vm.Slots)
            {
                var p = g.UserTeam.Squad.First(x => x.Position == slot.Position && !usados.Contains(x.Id));
                usados.Add(p.Id);
                vm.Move(p.Id, Place.Slot(slot.Index));
            }
            // Banco conhecido: os 8 primeiros que sobraram e a última cadeira livre.
            foreach (var id in vm.Bench) vm.Move(id, Place.Out);
            var resto = g.UserTeam.Squad.Where(p => !usados.Contains(p.Id)).Take(8).ToList();
            for (int i = 0; i < resto.Count; i++) vm.Move(resto[i].Id, Place.Bench(i));
            Assert.IsNull(vm.Validate(), "o ponto de partida dos testes precisa estar válido");
            return vm;
        }

        static IEnumerable<string> Escalados(LineupViewModel vm) => vm.Slots.Where(s => s.PlayerId != null).Select(s => s.PlayerId);

        // ---- Formação ----

        [Test] public void TrocarFormacao_MantemQuemCabe()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var antes = vm.Slots.ToDictionary(s => s.Index, s => s.PlayerId);
            var goleiro = antes[0];

            vm.SetFormation("4-3-3");

            Assert.AreEqual("4-3-3", vm.FormationId);
            Assert.AreEqual(11, vm.Slots.Count);
            Assert.AreEqual(goleiro, vm.Slots[0].PlayerId, "o goleiro continua no gol");
            // Os titulares do 4-4-2 estavam na posição certa: todo mundo que ficou num slot joga na posição do slot (a troca só mantém quem cabe).
            foreach (var s in vm.Slots.Where(s => s.PlayerId != null))
                Assert.AreEqual(s.Position, g.UserTeam.Find(s.PlayerId).Position);
            // 4-4-2 tem 2 VOL e 2 MEI; 4-3-3 tem 1 VOL, 2 MEI e 3 ATA: sobra 1 VOL e falta 1 ATA.
            Assert.AreEqual(1, vm.Slots.Count(s => s.PlayerId == null));
            Assert.AreEqual(Position.ATA, vm.Slots.Single(s => s.PlayerId == null).Position);
            // Quem saiu foi para a cadeira livre do banco: ninguém se perde, ninguém se repete.
            var todos = Escalados(vm).Concat(vm.Bench).ToList();
            Assert.AreEqual(todos.Count, todos.Distinct().Count());
            Assert.AreEqual(Position.VOL, g.UserTeam.Find(vm.Bench.Single(id => antes.ContainsValue(id))).Position);
        }

        [Test] public void TrocarFormacao_Inexistente_NaoMudaNada()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var antes = vm.Slots.Select(s => s.PlayerId).ToList();
            vm.SetFormation("9-9-9");
            Assert.AreEqual("4-4-2", vm.FormationId);
            CollectionAssert.AreEqual(antes, vm.Slots.Select(s => s.PlayerId).ToList());
        }

        [Test] public void Formacoes_VemDosDados()
        {
            var g = Nova(1);
            var vm = new LineupViewModel(g);
            CollectionAssert.AreEquivalent(g.Data.Formations.Keys, vm.Formations.Select(f => f.Id));
        }

        // ---- Colocar e tirar ----

        [Test] public void Mover_JogadorJaEscalado_TrocaDeLugar()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string a = vm.Slots[1].PlayerId, b = vm.Slots[4].PlayerId; // os dois laterais

            vm.Move(b, Place.Slot(1));

            Assert.AreEqual(b, vm.Slots[1].PlayerId);
            Assert.AreEqual(a, vm.Slots[4].PlayerId, "quem estava no slot vai para o lugar do outro");
            Assert.AreEqual(11, Escalados(vm).Distinct().Count());
        }

        [Test] public void Mover_DoBancoParaVagaOcupada_TrocaOsDois()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string saiu = vm.Slots[9].PlayerId;
            string entrou = vm.BenchSeats[3];

            vm.Move(entrou, Place.Slot(9));

            Assert.AreEqual(entrou, vm.Slots[9].PlayerId);
            Assert.AreEqual(saiu, vm.BenchSeats[3], "o titular fica na cadeira de quem entrou");
        }

        [Test] public void Mover_DeForaParaLugarOcupado_QuemEstavaLaSaiDaLista()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var fora = vm.SquadRows().Where(r => r.Place.Kind == PlaceKind.Out).ToList();
            Assert.AreEqual(4, fora.Count, "23 - 11 - 8");
            string titular = vm.Slots[5].PlayerId, reserva = vm.BenchSeats[0];
            vm.Move(fora[0].Id, Place.Slot(5));
            vm.Move(fora[1].Id, Place.Bench(0));
            Assert.AreEqual(PlaceKind.Out, vm.PlaceOf(titular).Kind);
            Assert.AreEqual(PlaceKind.Out, vm.PlaceOf(reserva).Kind);
            Assert.AreEqual(fora[0].Id, vm.Slots[5].PlayerId);
            Assert.AreEqual(fora[1].Id, vm.BenchSeats[0]);
        }

        [Test] public void Trocar_DoisJogadores_EmQualquerLugar()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var fora = vm.SquadRows().Where(r => r.Place.Kind == PlaceKind.Out).Select(r => r.Id).ToList();
            string a = vm.Slots[2].PlayerId, b = vm.Slots[10].PlayerId, reserva = vm.BenchSeats[3];

            vm.Swap(a, b); // titular com titular
            Assert.AreEqual(a, vm.Slots[10].PlayerId);
            Assert.AreEqual(b, vm.Slots[2].PlayerId);
            vm.Swap(a, reserva); // titular com reserva
            Assert.AreEqual(a, vm.BenchSeats[3]);
            Assert.AreEqual(reserva, vm.Slots[10].PlayerId);
            vm.Swap(b, fora[0]); // titular solto em quem está fora: a vaga não fica vazia
            Assert.AreEqual(fora[0], vm.Slots[2].PlayerId);
            Assert.AreEqual(PlaceKind.Out, vm.PlaceOf(b).Kind);
            vm.Swap(fora[1], a); // de fora para o banco
            Assert.AreEqual(fora[1], vm.BenchSeats[3]);
            Assert.AreEqual(PlaceKind.Out, vm.PlaceOf(a).Kind);

            var ids = vm.ToIds(); var banco = vm.ToBenchIds();
            vm.Swap(a, b); vm.Swap(ids[0], ids[0]); vm.Swap(ids[0], "ninguem"); vm.Swap(null, ids[0]); // nada muda
            CollectionAssert.AreEqual(ids, vm.ToIds());
            CollectionAssert.AreEqual(banco, vm.ToBenchIds());
        }

        [Test] public void Mover_TitularParaCadeiraLivreOuFora_DeixaAVagaVazia()
        {
            var vm = Com442(Nova(1));
            string a = vm.Slots[2].PlayerId, b = vm.Slots[3].PlayerId;
            vm.Move(a, Place.Bench(8));
            vm.Move(b, Place.Out);
            Assert.AreEqual(a, vm.BenchSeats[8]);
            Assert.AreEqual(0, vm.OpenBenchSeats);
            Assert.AreEqual("Faltam 2 jogadores.", vm.Validate());
        }

        [Test] public void Elenco_TitularesPrimeiro_DepoisBanco_DepoisFora_ComTodosOsDados()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var linhas = vm.SquadRows();
            CollectionAssert.AreEquivalent(g.UserTeam.Squad.Select(p => p.Id), linhas.Select(r => r.Id));
            CollectionAssert.AreEquivalent(vm.Slots.Select(s => s.PlayerId), linhas.Take(11).Select(r => r.Id));
            CollectionAssert.AreEqual(vm.Bench, linhas.Skip(11).Take(8).Select(r => r.Id));
            CollectionAssert.AreEqual(new[] { "GOL", "ZAG", "ZAG", "LAT", "LAT", "VOL", "VOL", "MEI", "MEI", "ATA", "ATA" },
                                      linhas.Take(11).Select(r => r.PlaceText));
            Assert.AreEqual("Banco", linhas[11].PlaceText);
            Assert.AreEqual("Fora", linhas[22].PlaceText);
            foreach (var r in linhas)
            {
                var p = g.UserTeam.Find(r.Id);
                Assert.AreEqual(p.Age, r.Age);
                Assert.AreEqual(p.Level, r.Level);
                CollectionAssert.AreEqual(LineupViewModel.AllAttrs.Select(p.GetAttr), r.Values);
            }
            Assert.AreEqual(8, LineupViewModel.AllAttrs.Count);
        }

        [Test] public void MenuDePosicao_TodasAsVagasComQuemOcupa_BancoEFora()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string zagueiro = vm.Slots[2].PlayerId;
            var opcoes = vm.PlaceOptions(zagueiro);
            Assert.AreEqual(13, opcoes.Count, "11 vagas, banco e fora da lista");
            Assert.IsTrue(opcoes[2].IsCurrent);
            Assert.AreEqual(1, opcoes.Count(o => o.IsCurrent));
            // ZAG no gol −50%, na lateral −5%, no meio −20%, na própria posição nada.
            string goleiro = g.UserTeam.Find(vm.Slots[0].PlayerId).Name;
            Assert.AreEqual($"GOL · {goleiro} · −50%", opcoes[0].Text);
            StringAssert.EndsWith(" · −5%", opcoes[1].Text);
            StringAssert.EndsWith(" · −20%", opcoes[5].Text);
            Assert.AreEqual("ZAG · " + g.UserTeam.Find(vm.Slots[3].PlayerId).Name, opcoes[3].Text);
            Assert.AreEqual("Banco (8 de 9)", opcoes[11].Text);
            Assert.IsTrue(opcoes[11].Enabled);
            Assert.AreEqual("Fora da lista", opcoes[12].Text);

            // Com o banco cheio, só quem já está nele continua com a opção ligada.
            vm.Move(vm.SquadRows().Last().Id, Place.Bench(8));
            var cheio = vm.PlaceOptions(zagueiro)[11];
            Assert.IsFalse(cheio.Enabled);
            Assert.AreEqual("Banco cheio (9 de 9)", cheio.Text);
            Assert.IsTrue(vm.PlaceOptions(vm.BenchSeats[0])[11].IsCurrent);
            Assert.IsEmpty(vm.PlaceOptions("ninguem"));
        }

        [Test] public void BancoComVagaLivre_PodeConfirmar_ETemPergunta()
        {
            var g = Nova(1);
            var vm = Com442(g);
            Assert.AreEqual(1, vm.OpenBenchSeats);
            Assert.IsTrue(vm.CanConfirm);
            StringAssert.Contains("1 vaga livre no", ScreenTexts.LineupOpenBench(vm));
            vm.Move(vm.BenchSeats[0], Place.Out);
            StringAssert.Contains("2 vagas livres", ScreenTexts.LineupOpenBench(vm));
            g.SetLineup(vm.FormationId, vm.ToIds(), vm.ToBenchIds());
            CollectionAssert.AreEqual(vm.Bench, g.UserTeam.BenchIds);
        }

        [Test] public void Mover_Invalido_Ignorado()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var antes = vm.Slots.Select(s => s.PlayerId).ToList();
            vm.Move(vm.Bench[0], Place.Slot(-1));
            vm.Move(vm.Bench[0], Place.Slot(11));
            vm.Move(vm.Bench[0], Place.Bench(9));
            vm.Move("ninguem", Place.Slot(3));
            vm.Move(null, Place.Slot(3));
            CollectionAssert.AreEqual(antes, vm.Slots.Select(s => s.PlayerId).ToList());
        }

        [Test] public void Clear_VaiParaOBanco()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string id = vm.Slots[7].PlayerId;
            vm.Clear(7);
            Assert.IsNull(vm.Slots[7].PlayerId);
            CollectionAssert.Contains(vm.Bench, id);
        }

        [Test] public void Rascunho_NaoMexeNaSessaoAteConfirmar()
        {
            var g = Nova(1);
            string formacao = g.UserTeam.FormationId;
            var ids = g.UserTeam.LineupIds.ToList();
            var vm = Com442(g);
            vm.Clear(3);
            vm.SetFormation("3-5-2");
            Assert.AreEqual(formacao, g.UserTeam.FormationId);
            CollectionAssert.AreEqual(ids, g.UserTeam.LineupIds);
        }

        // ---- Validação ----

        [Test] public void Validate_Incompleta_MensagemComQuantos()
        {
            var g = Nova(1);
            var vm = Com442(g);
            vm.Clear(2);
            Assert.AreEqual("Falta 1 jogador.", vm.Validate());
            vm.Clear(8);
            Assert.AreEqual("Faltam 2 jogadores.", vm.Validate());
            Assert.IsFalse(vm.CanConfirm);
            Assert.AreEqual("Faltam 2 jogadores.", vm.ConfirmBlockedReason);
        }

        [Test] public void Validate_MesmoJogadorEmDoisLugares()
        {
            // Uma escalação já quebrada na sessão (ex.: save editado) chega ao rascunho como está.
            var g = Nova(1);
            var ids = g.UserTeam.LineupIds.ToList();
            ids[5] = ids[4];
            g.UserTeam.LineupIds = ids;
            var vm = new LineupViewModel(g);
            Assert.AreEqual("Mesmo jogador em dois lugares.", vm.Validate());
        }

        [Test] public void Validate_RegraDoCore_UsaAMensagemDele()
        {
            // Banco quebrado na sessão (ex.: save editado): o Core recusa, e a mensagem dele é a que aparece.
            var g = Nova(1);
            g.UserTeam.BenchIds[0] = "ninguem";
            var vm = new LineupViewModel(g);
            string esperado = GameSession.BenchError(g.UserTeam, vm.ToIds(), vm.ToBenchIds(), g.Data.Tuning.BenchSize);
            Assert.IsNotNull(esperado);
            Assert.AreEqual(esperado, vm.Validate());
        }

        [Test] public void Goleiro_NaLinha_EDoisGoleiros_Permitidos_ComPerda()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var segundo = g.UserTeam.Squad.First(p => p.Position == Position.GOL && p.Id != vm.Slots[0].PlayerId);
            vm.Move(segundo.Id, Place.Slot(9));
            Assert.IsNull(vm.Validate());
            Assert.AreEqual(0.5f, vm.PenaltyAt(vm.Slots[9]));
            Assert.AreEqual(0.5f, vm.RowOf(segundo.Id).Penalty);
        }

        [Test] public void Validate_Completa_Null()
        {
            var vm = Com442(Nova(1));
            Assert.IsNull(vm.Validate());
            Assert.IsTrue(vm.CanConfirm);
            Assert.IsNull(vm.ConfirmBlockedReason);
        }

        [Test] public void FimDaTemporada_NaoConfirma()
        {
            var g = Nova(7);
            while (!g.IsSeasonOver) SeasonAutoPilot.PlayWeek(g);
            var vm = new LineupViewModel(g);
            Assert.IsFalse(vm.CanConfirm);
            Assert.AreEqual("A temporada acabou.", vm.ConfirmBlockedReason);
        }

        // ---- Avisos ----

        [Test] public void Avisos_ForaDePosicao_E_Cansado()
        {
            var g = Nova(1);
            var vm = Com442(g);
            Assert.IsEmpty(vm.Warnings());

            // Um meia no lugar de um zagueiro (slot 2).
            var meia = g.UserTeam.Squad.First(p => p.Position == Position.MEI && !Escalados(vm).Contains(p.Id));
            vm.Move(meia.Id, Place.Slot(2));
            // Um titular com a fadiga exatamente no limite do tuning.
            var cansado = g.UserTeam.Find(vm.Slots[9].PlayerId);
            cansado.Fatigue = g.Data.Tuning.AiLineupMaxFatigue;

            var avisos = vm.Warnings();
            CollectionAssert.AreEqual(new[]
            {
                $"{meia.Name} (MEI) jogando de ZAG: −20%",
                $"{cansado.Name} está cansado: {cansado.Fatigue}",
            }, avisos);
        }

        [Test] public void Avisos_AbaixoDoLimite_SemAviso()
        {
            var g = Nova(1);
            var vm = Com442(g);
            g.UserTeam.Find(vm.Slots[9].PlayerId).Fatigue = g.Data.Tuning.AiLineupMaxFatigue - 1;
            Assert.IsEmpty(vm.Warnings());
        }

        [Test] public void Avisos_Cansaco_BancoNaoAvisa()
        {
            var g = Nova(1);
            var vm = Com442(g);
            g.UserTeam.Find(vm.Bench[0]).Fatigue = 100;
            Assert.IsEmpty(vm.Warnings(), "só quem vai jogar preocupa");
        }

        // ---- Linhas lidas ao vivo ----

        [Test] public void Linhas_LeemNivelEFadigaDaSessao()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string id = vm.Slots[0].PlayerId;
            int nivel = vm.RowOf(id).Level;
            g.UserTeam.Find(id).Fatigue = 41;
            g.UserTeam.Find(id).Level++;
            var depois = vm.RowOf(id);
            Assert.AreEqual(41, depois.Fatigue);
            Assert.IsFalse(depois.IsTired);
            Assert.AreEqual(nivel + 1, depois.Level);
            Assert.AreEqual("GOL", depois.PositionShort);
        }

        // ---- Automático e confirmação ----

        [Test] public void Automatico_SempreValida()
        {
            for (ulong seed = 1; seed <= 6; seed++)
            {
                var g = Nova(seed);
                var vm = new LineupViewModel(g);
                vm.Clear(0);
                vm.SetFormation("3-5-2");
                vm.Auto();
                Assert.IsNull(vm.Validate(), "semente " + seed);
                Assert.AreEqual(11, Escalados(vm).Count());
            }
        }

        [Test] public void Automatico_ComElencoTodoCansado_AindaValida()
        {
            var g = Nova(2);
            foreach (var p in g.UserTeam.Squad) p.Fatigue = 100;
            var vm = new LineupViewModel(g);
            vm.Auto();
            Assert.IsNull(vm.Validate());
            Assert.IsNotEmpty(vm.Warnings(), "todos cansados: a tela avisa");
        }

        [Test] public void Automatico_IgualAoDaIA()
        {
            var g = Nova(3);
            var vm = new LineupViewModel(g);
            vm.Clear(5);
            vm.Auto();
            var (formacao, ids) = AiManager.ChooseLineup(g.UserTeam, g.Data);
            Assert.AreEqual(formacao, vm.FormationId);
            CollectionAssert.AreEqual(ids, vm.Slots.Select(s => s.PlayerId).ToList());
            CollectionAssert.AreEqual(AiManager.ChooseBench(g.UserTeam, ids, g.Data.Tuning), vm.BenchSeats, "banco cheio");
        }

        [Test] public void Confirmar_SetLineupNoCore_SemExcecao()
        {
            var g = Nova(7);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var vm = Com442(g);
            vm.Move(vm.Slots[4].PlayerId, Place.Slot(1)); // troca os laterais

            Assert.DoesNotThrow(() => g.SetLineup(vm.FormationId, vm.ToIds()));
            Assert.AreEqual("4-4-2", g.UserTeam.FormationId);
            CollectionAssert.AreEqual(vm.Slots.Select(s => s.PlayerId).ToList(), g.UserTeam.LineupIds);
            Assert.DoesNotThrow(() => g.StartUserMatch());
        }

        // ---- Campo (coordenadas dos slots) ----

        [Test] public void Campo_TodasAsFormacoes_DentroDoCampo_GoleiroNoFundo_SemSobreposicao()
        {
            var g = Nova(1);
            var vm = new LineupViewModel(g);
            foreach (var f in vm.Formations)
            {
                vm.SetFormation(f.Id);
                Assert.AreEqual(11, vm.Slots.Count);
                foreach (var s in vm.Slots)
                {
                    Assert.That(s.X, Is.InRange(0f, 1f), f.Id + " x");
                    Assert.That(s.Y, Is.InRange(0f, 1f), f.Id + " y");
                }
                float yGol = vm.Slots.Single(s => s.Position == Position.GOL).Y;
                Assert.IsTrue(vm.Slots.Where(s => s.Position != Position.GOL).All(s => s.Y < yGol), f.Id + ": goleiro é o mais fundo");
                var pontos = vm.Slots.Select(s => (s.X, s.Y)).ToList();
                Assert.AreEqual(11, pontos.Distinct().Count(), f.Id + ": cada slot no seu ponto");
            }
        }

        [Test] public void Campo_AtacantesFicamNaFrenteDosMeias()
        {
            var vm = new LineupViewModel(Nova(1));
            vm.SetFormation("4-3-3");
            float yMeia = vm.Slots.First(s => s.Position == Position.MEI).Y;
            float yAta = vm.Slots.First(s => s.Position == Position.ATA).Y;
            Assert.Less(yAta, yMeia, "y menor = mais perto do gol adversário (topo)");
        }

        // ---- Textos ----

        [Test] public void Textos_Escalacao()
        {
            Assert.AreEqual("Falta 1 jogador.", ScreenTexts.LineupMissing(1));
            Assert.AreEqual("Faltam 3 jogadores.", ScreenTexts.LineupMissing(3));
            Assert.AreEqual("Mesmo jogador em dois lugares.", ScreenTexts.LineupDuplicate);
            Assert.AreEqual("Lucas (MEI) jogando de ZAG: −20%", ScreenTexts.LineupOutOfPosition("Lucas", Position.MEI, Position.ZAG, 0.2f));
            Assert.AreEqual("Bruno está cansado: 72", ScreenTexts.LineupTired("Bruno", 72));
            Assert.AreEqual("Escalação confirmada.", ScreenTexts.LineupConfirmed);
        }

        [Test] public void SlotNaCampo_PosicaoENomeCurto()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var goleiro = g.UserTeam.Find(vm.Slots[0].PlayerId);
            string ultimo = goleiro.Name.Split(' ').Last();
            Assert.AreEqual("GOL\n" + ultimo, ScreenTexts.PitchSlot(vm, vm.Slots[0]));
            vm.Clear(0);
            Assert.AreEqual("GOL\n—", ScreenTexts.PitchSlot(vm, vm.Slots[0]));
        }

        [Test] public void Cartao_AtributosDaVaga_OuDaPosicaoNoBanco()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var atacante = g.UserTeam.Find(vm.Slots[10].PlayerId);
            CollectionAssert.AreEqual(PlayerSheetViewModel.AttrsOf(Position.ATA).Select(a => (a, atacante.GetAttr(a))),
                                      vm.CardAttrs(vm.RowOf(atacante.Id)));
            vm.Move(atacante.Id, Place.Slot(0)); // no gol valem os atributos de goleiro
            CollectionAssert.AreEqual(PlayerSheetViewModel.AttrsOf(Position.GOL), vm.CardAttrs(vm.RowOf(atacante.Id)).Select(c => c.attr));
            vm.Move(atacante.Id, Place.Bench(0));
            CollectionAssert.AreEqual(PlayerSheetViewModel.AttrsOf(Position.ATA), vm.CardAttrs(vm.RowOf(atacante.Id)).Select(c => c.attr));
        }

        [Test] public void CadeiraDoBanco_PosicaoENomeCurto()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var p = g.UserTeam.Find(vm.BenchSeats[0]);
            Assert.AreEqual(Texts.PositionShort(p.Position) + " " + p.Name.Split(' ').Last(), ScreenTexts.BenchSeat(vm.RowOf(p.Id)));
            Assert.AreEqual("livre", ScreenTexts.BenchSeat(vm.RowOf(vm.BenchSeats[8])));
            Assert.AreEqual("BANCO DE RESERVAS 8/9", ScreenTexts.BenchTitle(vm));
        }
    }
}
