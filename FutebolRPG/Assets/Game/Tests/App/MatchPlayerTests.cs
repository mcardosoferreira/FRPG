using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Presentation;
using Game.Unity;
using NUnit.Framework;

namespace Game.App.Tests
{
    // Andamento da partida para a tela: paradas, relato novo, ordens com motivo e fim da rodada.
    public class MatchPlayerTests
    {
        const string SemPA = "Pontos de ação insuficientes.";
        const string SemTrocas = "Sem substituições restantes.";
        const string SemBanco = "Ninguém no banco pode entrar.";
        const string TaticaAtiva = "Essa ordem tática já está ativa.";

        // Semana pronta para a partida: temporada nova, todos os eventos resolvidos com a escolha 0
        // e a escalação inicial (válida desde o NewSeason). "ajuste" muda os dados antes de começar.
        static GameSession ReadyWeek(ulong seed, Action<GameData> ajuste = null)
        {
            var data = GameDataProvider.Load();
            ajuste?.Invoke(data);
            var g = GameSession.NewSeason(data, seed);
            while (g.State.PendingEvents.Count > 0) g.ResolveEvent(0, 0);
            return g;
        }

        // Avança até a próxima decisão do usuário. false = a partida acabou antes.
        static bool AteDecisaoDoUsuario(MatchPlayer mp)
        {
            while (!mp.IsFinished)
            {
                mp.Next();
                if (mp.AwaitingUser) return true;
            }
            return false;
        }

        static void JogarAteOFim(MatchPlayer mp)
        {
            while (!mp.IsFinished)
            {
                mp.Next();
                if (mp.AwaitingUser) mp.Continue();
            }
        }

        static OrderOption Opcao(MatchPlayer mp, string id) => mp.Options().Single(o => o.OrderId == id);

        [Test] public void Partida_SemOrdens_ChegaAoFim_E_FechaARodada()
        {
            var g = ReadyWeek(seed: 7);
            var mp = new MatchPlayer(g);
            Assert.AreSame(g.CurrentMatch, mp.Sim);
            Assert.AreEqual(g.UserSide, mp.UserSide);
            Assert.AreEqual(mp.Sim.TeamOf(Side.Home).Name, mp.HomeName);
            Assert.AreEqual(mp.Sim.TeamOf(Side.Away).Name, mp.AwayName);

            int guarda = 0;
            while (!mp.IsFinished)
            {
                mp.Next();
                if (mp.AwaitingUser) mp.Continue();
                Assert.Less(++guarda, 1000, "a partida não terminou");
            }
            var report = mp.Finish();
            Assert.AreEqual(1, g.State.CurrentRound);
            Assert.IsNotNull(report.UserMatch);
            Assert.AreEqual(WeekPhase.Semana, g.State.Phase);
        }

        [Test] public void Partida_ParaSoNasDecisoesDoUsuario()
        {
            foreach (ulong seed in new ulong[] { 1, 2, 3, 7 })
            {
                var g = ReadyWeek(seed);
                var mp = new MatchPlayer(g);
                var tipos = new List<DecisionKind>();
                while (!mp.IsFinished)
                {
                    var s = mp.Next();
                    if (mp.AwaitingUser)
                    {
                        Assert.IsNotNull(s.Decision, "parada sem decisão");
                        Assert.AreSame(mp.Sim.PendingDecision, s.Decision);
                        Assert.Contains(mp.UserSide, s.Decision.Sides);
                        Assert.IsFalse(s.Finished);
                        tipos.Add(s.Decision.Kind);

                        // Next com a decisão aberta não avança: devolve um passo vazio.
                        int antes = mp.Sim.Log.Count;
                        var parado = mp.Next();
                        Assert.IsEmpty(parado.NewEntries);
                        Assert.AreEqual(antes, mp.Sim.Log.Count);
                        Assert.IsTrue(mp.AwaitingUser);

                        mp.Continue();
                        Assert.IsFalse(mp.AwaitingUser);
                    }
                    else
                    {
                        // Sem parada do usuário, o Next só volta no fim do jogo.
                        Assert.IsTrue(s.Finished, "Next voltou sem decisão do usuário e sem fim de jogo");
                        Assert.IsNull(s.Decision);
                    }
                }
                // As três pausas de todos (início, intervalo, reta final) sempre param para o usuário.
                CollectionAssert.IsSubsetOf(new[] { DecisionKind.Inicio, DecisionKind.Intervalo, DecisionKind.RetaFinal }, tipos);
                // Gol sofrido pelo computador não para a tela: só o gol sofrido pelo usuário.
                int golsContra = mp.UserSide == Side.Home ? mp.Sim.AwayGoals : mp.Sim.HomeGoals;
                Assert.AreEqual(golsContra > 0 ? 1 : 0, tipos.Count(k => k == DecisionKind.AposSofrerGol), "seed " + seed);
            }
        }

        [Test] public void Partida_EntradasNovas_SemRepetir_E_SemPerder()
        {
            var g = ReadyWeek(seed: 3);
            var mp = new MatchPlayer(g);
            var todas = new List<MatchLogEntry>();
            while (!mp.IsFinished)
            {
                var s = mp.Next();
                todas.AddRange(s.NewEntries);
                if (mp.AwaitingUser)
                {
                    // Ordens também entram no relato e aparecem no próximo Next.
                    if (s.Decision.Kind == DecisionKind.Intervalo) Assert.IsNull(mp.Order("discurso"));
                    mp.Continue();
                }
            }
            Assert.IsEmpty(mp.Next().NewEntries, "depois do fim não há nada novo");
            CollectionAssert.AreEqual(mp.Sim.Log, todas);
            Assert.AreEqual(LogKind.Fim, todas.Last().Kind);
        }

        // Drain: a linha da ordem aparece logo depois da ordem, sem esperar o próximo Next,
        // e nenhuma entrada se perde nem se repete entre Next, Order, Drain e Continue.
        [Test] public void Drain_DevolveAOrdemNaHora_SemPerderNemRepetir()
        {
            var g = ReadyWeek(seed: 3);
            var mp = new MatchPlayer(g);
            int custo = g.Data.Orders["discurso"].PaCost;
            var todas = new List<MatchLogEntry>();
            int ordens = 0;
            Assert.IsEmpty(mp.Drain(), "antes de começar não há relato");
            while (!mp.IsFinished)
            {
                var s = mp.Next();
                todas.AddRange(s.NewEntries);
                Assert.IsEmpty(mp.Drain(), "logo depois do Next não sobra nada");
                if (!mp.AwaitingUser) continue;

                if (mp.Sim.ActionPoints(mp.UserSide) >= custo)
                {
                    Assert.IsNull(mp.Order("discurso"));
                    var novas = mp.Drain();
                    Assert.AreEqual(1, novas.Count, "a ordem vira uma linha do relato");
                    Assert.AreEqual(LogKind.Ordem, novas[0].Kind);
                    todas.AddRange(novas);
                    ordens++;
                    Assert.IsEmpty(mp.Drain(), "o segundo Drain não repete");
                    Assert.IsEmpty(mp.Next().NewEntries, "Next com a decisão aberta não repete a ordem");
                }
                mp.Continue();
                todas.AddRange(mp.Drain()); // Continue não escreve no relato, mas nada pode sumir
            }
            Assert.Greater(ordens, 0, "o teste precisa dar pelo menos uma ordem");
            Assert.IsEmpty(mp.Drain());
            CollectionAssert.AreEqual(mp.Sim.Log, todas);
        }

        // "Confirmar troca" só liga com quem sai (em campo) e quem entra (no banco) escolhidos.
        [Test] public void ConfirmarTroca_SoComOsDoisEscolhidosEValidos()
        {
            var g = ReadyWeek(seed: 7);
            var mp = new MatchPlayer(g);
            Assert.IsTrue(AteDecisaoDoUsuario(mp));
            var campo = mp.SubstitutionOutCandidates();
            var banco = mp.SubstitutionInCandidates();
            Assert.IsFalse(mp.CanConfirmSubstitution(null, null));
            Assert.IsFalse(mp.CanConfirmSubstitution(campo[1], null));
            Assert.IsFalse(mp.CanConfirmSubstitution(null, banco[0]));
            Assert.IsFalse(mp.CanConfirmSubstitution(banco[0], banco[1]), "quem sai precisa estar em campo");
            Assert.IsFalse(mp.CanConfirmSubstitution(campo[1], campo[2]), "quem entra precisa estar no banco");
            Assert.IsTrue(mp.CanConfirmSubstitution(campo[1], banco[0]));
        }

        [Test] public void Opcoes_ListamAsOrdensDoJogo()
        {
            var g = ReadyWeek(seed: 7);
            var mp = new MatchPlayer(g);
            Assert.IsTrue(AteDecisaoDoUsuario(mp));
            var opcoes = mp.Options();
            CollectionAssert.AreEquivalent(g.Data.Orders.Keys, opcoes.Select(o => o.OrderId));
            foreach (var o in opcoes)
            {
                var def = g.Data.Orders[o.OrderId];
                Assert.AreEqual(def.Name, o.Name);
                Assert.AreEqual(def.PaCost, o.Cost);
                Assert.AreEqual(def.Type == OrderType.Substituicao, o.NeedsSubstitution);
                // No começo (com PA, banco cheio e sem tática) tudo está ligado.
                Assert.IsTrue(o.Enabled, o.OrderId + ": " + o.DisabledReason);
                Assert.IsNull(o.DisabledReason);
            }
            CollectionAssert.AreEqual(mp.Sim.OnField(mp.UserSide), mp.SubstitutionOutCandidates());
            var team = mp.Sim.TeamOf(mp.UserSide);
            // Só o banco pode entrar; quem ficou fora da lista, não.
            Assert.AreEqual(g.Data.Tuning.BenchSize, team.BenchIds.Count);
            CollectionAssert.AreEquivalent(team.BenchIds, mp.SubstitutionInCandidates());
        }

        [Test] public void Ordem_SemPA_DesligadaComMotivo_E_NaoGasta()
        {
            var g = ReadyWeek(seed: 7);
            var mp = new MatchPlayer(g);
            Assert.IsTrue(AteDecisaoDoUsuario(mp));
            // Gasta todos os PA em discursos (custo 1).
            while (mp.Sim.ActionPoints(mp.UserSide) >= g.Data.Orders["discurso"].PaCost) Assert.IsNull(mp.Order("discurso"));
            int pa = mp.Sim.ActionPoints(mp.UserSide);
            Assert.AreEqual(0, pa);

            foreach (var o in mp.Options())
            {
                Assert.IsFalse(o.Enabled, o.OrderId);
                Assert.AreEqual(SemPA, o.DisabledReason, o.OrderId);
            }
            Assert.AreEqual(SemPA, mp.Order("pressionar"));
            var outs = mp.SubstitutionOutCandidates();
            var ins = mp.SubstitutionInCandidates();
            Assert.AreEqual(SemPA, mp.Order("substituicao", new OrderArgs { PlayerOutId = outs[1], PlayerInId = ins[0] }));
            Assert.AreEqual(pa, mp.Sim.ActionPoints(mp.UserSide));

            // "Continuar" sempre funciona, e a partida segue até o fim.
            mp.Continue();
            Assert.IsFalse(mp.AwaitingUser);
            JogarAteOFim(mp);
            Assert.IsNotNull(mp.Finish().UserMatch);
        }

        [Test] public void Ordem_RecusadaPeloCore_DevolveMensagem_SemMudarPA()
        {
            var g = ReadyWeek(seed: 7);
            var mp = new MatchPlayer(g);
            Assert.IsTrue(AteDecisaoDoUsuario(mp));
            var side = mp.UserSide;
            int pa = mp.Sim.ActionPoints(side);
            var campo = mp.SubstitutionOutCandidates();
            var banco = mp.SubstitutionInCandidates();
            string invalida = Texts.Order(OrderResult.InvalidArgs);

            // Substituição com argumentos ruins: o Core recusa, a tela mostra a mensagem e nada muda.
            Assert.AreEqual(invalida, mp.Order("substituicao"));
            Assert.AreEqual(invalida, mp.Order("substituicao", new OrderArgs { PlayerOutId = banco[0], PlayerInId = banco[1] }));
            Assert.AreEqual(invalida, mp.Order("substituicao", new OrderArgs { PlayerOutId = campo[1], PlayerInId = campo[2] }));
            Assert.AreEqual(invalida, mp.Order("ordem-que-nao-existe"));
            Assert.AreEqual(pa, mp.Sim.ActionPoints(side));
            CollectionAssert.AreEqual(campo, mp.Sim.OnField(side));

            // Quem saiu não pode sair de novo (mesmo caminho do expulso: já não está em campo).
            Assert.IsNull(mp.Order("substituicao", new OrderArgs { PlayerOutId = campo[1], PlayerInId = banco[0] }));
            pa = mp.Sim.ActionPoints(side);
            CollectionAssert.DoesNotContain(mp.SubstitutionOutCandidates(), campo[1]);
            CollectionAssert.DoesNotContain(mp.SubstitutionInCandidates(), banco[0]);
            Assert.AreEqual(invalida, mp.Order("substituicao", new OrderArgs { PlayerOutId = campo[1], PlayerInId = banco[1] }));
            Assert.AreEqual(pa, mp.Sim.ActionPoints(side));

            // Ordem tática já ativa: desligada com motivo e não cobra de novo.
            Assert.IsNull(mp.Order("recuar"));
            pa = mp.Sim.ActionPoints(side);
            var recuar = Opcao(mp, "recuar");
            Assert.IsFalse(recuar.Enabled);
            Assert.AreEqual(TaticaAtiva, recuar.DisabledReason);
            Assert.AreEqual(TaticaAtiva, mp.Order("recuar"));
            Assert.AreEqual(pa, mp.Sim.ActionPoints(side));
            // Outra tática continua ligada (ela substitui a anterior).
            Assert.IsTrue(Opcao(mp, "pressionar").Enabled || Opcao(mp, "pressionar").DisabledReason == SemPA);

            // Fora da pausa, nada de ordens.
            mp.Continue();
            string pausa = Texts.Order(OrderResult.NoDecisionOpen);
            Assert.AreEqual(pausa, mp.Order("discurso"));
            Assert.IsTrue(mp.Options().All(o => !o.Enabled && o.DisabledReason == pausa));
            Assert.AreEqual(pa, mp.Sim.ActionPoints(side));
        }

        [Test] public void Substituicao_SemBanco_OuSemTrocas_Desligada()
        {
            // Sem banco: o elenco só tem os 11 titulares.
            var g = ReadyWeek(seed: 7);
            g.UserTeam.Squad.RemoveAll(p => !g.UserTeam.LineupIds.Contains(p.Id));
            var mp = new MatchPlayer(g);
            Assert.IsTrue(AteDecisaoDoUsuario(mp));
            int pa = mp.Sim.ActionPoints(mp.UserSide);
            Assert.GreaterOrEqual(pa, g.Data.Orders["substituicao"].PaCost);
            Assert.IsEmpty(mp.SubstitutionInCandidates());
            var sub = Opcao(mp, "substituicao");
            Assert.IsFalse(sub.Enabled);
            Assert.AreEqual(SemBanco, sub.DisabledReason);
            var campo = mp.SubstitutionOutCandidates();
            Assert.AreEqual(SemBanco, mp.Order("substituicao", new OrderArgs { PlayerOutId = campo[1], PlayerInId = campo[2] }));
            Assert.AreEqual(pa, mp.Sim.ActionPoints(mp.UserSide));
            Assert.IsTrue(Opcao(mp, "discurso").Enabled, "as outras ordens continuam");

            // Sem trocas: técnico com PA de sobra faz todas as substituições permitidas.
            var h = ReadyWeek(seed: 7);
            h.State.Coach.Tatica = 20;
            h.State.Coach.LeituraDeJogo = 20;
            h.State.Coach.UnlockedSkillIds.AddRange(new[] { "est-prancheta-afiada", "est-leitura-rapida", "est-mente-fria" });
            var mp2 = new MatchPlayer(h);
            Assert.IsTrue(AteDecisaoDoUsuario(mp2));
            int max = h.Data.Tuning.MaxSubstitutions;
            int custo = h.Data.Orders["substituicao"].PaCost;
            Assert.Greater(mp2.Sim.ActionPoints(mp2.UserSide), max * custo, "o teste precisa de PA para todas as trocas e mais uma");
            for (int i = 0; i < max; i++)
            {
                Assert.IsTrue(Opcao(mp2, "substituicao").Enabled);
                var sai = mp2.SubstitutionOutCandidates()[i + 1]; // o goleiro (índice 0) fica
                var entra = mp2.SubstitutionInCandidates()[0];
                Assert.IsNull(mp2.Order("substituicao", new OrderArgs { PlayerOutId = sai, PlayerInId = entra }));
            }
            Assert.AreEqual(max, mp2.Sim.SubstitutionsUsed(mp2.UserSide));
            Assert.IsNotEmpty(mp2.SubstitutionInCandidates(), "ainda há reservas: o motivo é o limite de trocas");
            pa = mp2.Sim.ActionPoints(mp2.UserSide);
            var sub2 = Opcao(mp2, "substituicao");
            Assert.IsFalse(sub2.Enabled);
            Assert.AreEqual(SemTrocas, sub2.DisabledReason);
            Assert.AreEqual(SemTrocas, mp2.Order("substituicao", new OrderArgs
                { PlayerOutId = mp2.SubstitutionOutCandidates()[1], PlayerInId = mp2.SubstitutionInCandidates()[0] }));
            Assert.AreEqual(pa, mp2.Sim.ActionPoints(mp2.UserSide));
        }

        [Test] public void Substituicao_DeExpulso_NaoOferecida_ERecusada()
        {
            // Cartão vermelho em todo lance: alguém do usuário é expulso antes de uma pausa.
            var g = ReadyWeek(seed: 5, d => { d.Tuning.CardChancePerLance = 1f; d.Tuning.RedCardShareOfCards = 1f; });
            var mp = new MatchPlayer(g);
            while (AteDecisaoDoUsuario(mp))
            {
                var expulso = mp.Sim.Log.Where(e => e.Kind == LogKind.Expulsao && e.Side == mp.UserSide)
                                .Select(e => e.PlayerId).FirstOrDefault();
                if (expulso == null) { mp.Continue(); continue; }

                CollectionAssert.DoesNotContain(mp.SubstitutionOutCandidates(), expulso);
                CollectionAssert.DoesNotContain(mp.SubstitutionInCandidates(), expulso);
                int pa = mp.Sim.ActionPoints(mp.UserSide);
                var antes = mp.Sim.OnField(mp.UserSide).ToList();
                Assert.AreEqual(Texts.Order(OrderResult.InvalidArgs), mp.Order("substituicao",
                    new OrderArgs { PlayerOutId = expulso, PlayerInId = mp.SubstitutionInCandidates()[0] }));
                Assert.AreEqual(pa, mp.Sim.ActionPoints(mp.UserSide));
                CollectionAssert.AreEqual(antes, mp.Sim.OnField(mp.UserSide));
                return;
            }
            Assert.Fail("Nenhuma expulsão do usuário antes de uma pausa.");
        }

        [Test] public void Finish_DuasVezes_Lanca()
        {
            var g = ReadyWeek(seed: 7);
            var mp = new MatchPlayer(g);
            Assert.Throws<InvalidOperationException>(() => mp.Finish(), "antes do fim não fecha a rodada");
            JogarAteOFim(mp);
            Assert.IsNotNull(mp.Finish());
            Assert.Throws<InvalidOperationException>(() => mp.Finish());
            Assert.AreEqual(1, g.State.CurrentRound, "a rodada fechou uma vez só");
        }

        // Roteiro fixo de decisões, jogado pela mesma API que a tela usa.
        static (int casa, int fora, List<string> relato) JogarComRoteiro(ulong seed)
        {
            var g = ReadyWeek(seed);
            var mp = new MatchPlayer(g);
            while (!mp.IsFinished)
            {
                var s = mp.Next();
                if (!mp.AwaitingUser) continue;
                switch (s.Decision.Kind)
                {
                    case DecisionKind.Inicio:
                        mp.Order("pressionar");
                        break;
                    case DecisionKind.Intervalo:
                        var sai = mp.SubstitutionOutCandidates().Last();
                        var entra = mp.SubstitutionInCandidates().Last();
                        mp.Order("substituicao", new OrderArgs { PlayerOutId = sai, PlayerInId = entra });
                        break;
                    default:
                        mp.Order("discurso");
                        break;
                }
                mp.Continue();
            }
            return (mp.Sim.HomeGoals, mp.Sim.AwayGoals, mp.Sim.Log.Select(e => e.Text).ToList());
        }

        [Test] public void MesmaSemente_MesmasDecisoes_MesmoPlacar()
        {
            var a = JogarComRoteiro(11);
            var b = JogarComRoteiro(11);
            Assert.AreEqual(a.casa, b.casa);
            Assert.AreEqual(a.fora, b.fora);
            CollectionAssert.AreEqual(a.relato, b.relato);
            // O roteiro mexeu na partida: a ordem e a troca estão no relato.
            Assert.IsTrue(a.relato.Any(t => t.Contains("Pressionar")));
            Assert.IsTrue(a.relato.Any(t => t.Contains("🔄")));
        }
    }
}
