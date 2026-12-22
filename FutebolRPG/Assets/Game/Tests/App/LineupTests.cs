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
                vm.Put(slot.Index, p.Id);
            }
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
            // Todo mundo que ficou num slot joga na posição do slot (a troca só mantém quem cabe).
            foreach (var s in vm.Slots.Where(s => s.PlayerId != null))
                Assert.AreEqual(s.Position, g.UserTeam.Find(s.PlayerId).Position);
            // 4-4-2 tem 2 VOL e 2 MEI; 4-3-3 tem 1 VOL, 2 MEI e 3 ATA: sobra 1 VOL e falta 1 ATA.
            Assert.AreEqual(1, vm.Slots.Count(s => s.PlayerId == null));
            Assert.AreEqual(Position.ATA, vm.Slots.Single(s => s.PlayerId == null).Position);
            // Quem saiu foi para o banco: ninguém se perde, ninguém se repete.
            var todos = Escalados(vm).Concat(vm.Bench).ToList();
            Assert.AreEqual(g.UserTeam.Squad.Count, todos.Count);
            Assert.AreEqual(todos.Count, todos.Distinct().Count());
            Assert.AreEqual(Position.VOL, g.UserTeam.Find(vm.Bench.First(id => antes.ContainsValue(id))).Position);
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

        [Test] public void Put_JogadorJaEscalado_TrocaDeLugar()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string a = vm.Slots[1].PlayerId, b = vm.Slots[4].PlayerId; // os dois laterais

            vm.Put(1, b);

            Assert.AreEqual(b, vm.Slots[1].PlayerId);
            Assert.AreEqual(a, vm.Slots[4].PlayerId, "quem estava no slot vai para o lugar do outro");
            Assert.AreEqual(11, Escalados(vm).Distinct().Count());
        }

        [Test] public void Put_JogadorDoBanco_TiraOTitularParaOBanco()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string saiu = vm.Slots[9].PlayerId;
            string entrou = vm.Bench.First(id => g.UserTeam.Find(id).Position == Position.ATA);

            vm.Put(9, entrou);

            Assert.AreEqual(entrou, vm.Slots[9].PlayerId);
            CollectionAssert.Contains(vm.Bench, saiu);
            CollectionAssert.DoesNotContain(vm.Bench, entrou);
        }

        [Test] public void Put_Invalido_Ignorado()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var antes = vm.Slots.Select(s => s.PlayerId).ToList();
            vm.Put(-1, vm.Bench[0]);
            vm.Put(11, vm.Bench[0]);
            vm.Put(3, "ninguem");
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
            var g = Nova(1);
            var vm = Com442(g);
            // Dois goleiros: o Core recusa, e a mensagem dele é a que aparece.
            var segundo = vm.Bench.First(id => g.UserTeam.Find(id).Position == Position.GOL);
            vm.Put(9, segundo);
            string esperado = GameSession.LineupError(g.UserTeam, Escalados(vm).ToList());
            Assert.IsNotNull(esperado);
            Assert.AreEqual(esperado, vm.Validate());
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
            var meia = vm.Bench.Select(id => g.UserTeam.Find(id)).First(p => p.Position == Position.MEI);
            vm.Put(2, meia.Id);
            // Um titular com a fadiga exatamente no limite do tuning.
            var cansado = g.UserTeam.Find(vm.Slots[9].PlayerId);
            cansado.Fatigue = g.Data.Tuning.AiLineupMaxFatigue;

            var avisos = vm.Warnings();
            CollectionAssert.AreEqual(new[]
            {
                $"{meia.Name} (MEI) jogando de ZAG",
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

        [Test] public void Linhas_LeemMoralEFadigaDaSessao()
        {
            var g = Nova(1);
            var vm = Com442(g);
            string id = vm.Slots[0].PlayerId;
            var antes = vm.RowOf(id);
            g.UserTeam.Find(id).Fatigue = 41;
            g.UserTeam.Find(id).Morale = 33;
            var depois = vm.RowOf(id);
            Assert.AreEqual(41, depois.Fatigue);
            Assert.AreEqual(33, depois.Morale);
            Assert.AreNotEqual(antes.Fatigue, depois.Fatigue);
            Assert.AreEqual("GOL", depois.PositionShort);
        }

        [Test] public void Candidatos_SemOsDeOutrosSlots_ComOAtualEPosicaoCertaPrimeiro()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var candidatos = vm.Candidates(2); // slot de ZAG
            var ids = candidatos.Select(r => r.Id).ToList();
            CollectionAssert.Contains(ids, vm.Slots[2].PlayerId, "o atual aparece (marcado)");
            foreach (var outro in vm.Slots.Where(s => s.Index != 2)) CollectionAssert.DoesNotContain(ids, outro.PlayerId);
            CollectionAssert.AreEquivalent(vm.Bench.Concat(new[] { vm.Slots[2].PlayerId }), ids);
            Assert.IsTrue(candidatos.Take(2).All(r => r.PositionShort == "ZAG"), "quem joga na posição vem primeiro");
            Assert.IsTrue(candidatos.Single(r => r.Id == vm.Slots[2].PlayerId).IsCurrent);
            Assert.IsEmpty(vm.Candidates(99));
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
        }

        [Test] public void Confirmar_SetLineupNoCore_SemExcecao()
        {
            var g = Nova(7);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            var vm = Com442(g);
            vm.Put(1, vm.Slots[4].PlayerId); // troca os laterais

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
            Assert.AreEqual("Lucas (MEI) jogando de ZAG", ScreenTexts.LineupOutOfPosition("Lucas", Position.MEI, Position.ZAG));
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

        [Test] public void LinhaDoJogador_PosicaoMoralFadiga()
        {
            var g = Nova(1);
            var vm = Com442(g);
            var p = g.UserTeam.Find(vm.Slots[0].PlayerId);
            p.Morale = 80;
            p.Fatigue = 12;
            Assert.AreEqual("GOL · moral 80 · fadiga 12", ScreenTexts.LineupRowStats(vm.RowOf(p.Id)));
        }
    }
}
