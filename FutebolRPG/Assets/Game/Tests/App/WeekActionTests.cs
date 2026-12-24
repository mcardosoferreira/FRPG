using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using Game.Core;
using Game.Presentation;
using Game.Unity;
using NUnit.Framework;

namespace Game.App.Tests
{
    // Telas de ação da semana: eventos, treino e técnico (só a parte de regra, sem UI Toolkit).
    public class WeekActionTests
    {
        static GameData Dados => GameDataProvider.Load();
        static GameSession Nova(ulong seed) => GameSession.NewSeason(Dados, seed);

        // Com a semente 7 o NewSeason sorteia eventos na semana 1 (ver ReadViewModelTests).
        const ulong SementeComEvento = 7;

        // ---- Treino ----

        [Test] public void Treino_NaoPassaDasVagas_ComMotivo()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            var elenco = g.UserTeam.Squad;
            Assert.AreEqual(CoachService.TrainingSlotsFor(g.State.Coach, g.Data), vm.Slots);

            for (int i = 0; i < vm.Slots; i++)
            {
                Assert.IsTrue(vm.CanAssign(elenco[i].Id, out var motivo), "vaga livre: " + motivo);
                vm.Assign(elenco[i].Id, PlayerSheetViewModel.AttrsOf(elenco[i].Position).First());
            }
            Assert.AreEqual(vm.Slots, vm.Assignments.Count);

            var extra = elenco[vm.Slots].Id;
            Assert.AreEqual("Todas as vagas estão ocupadas.", vm.Note);
            Assert.IsFalse(vm.CanAssign(extra, out var cheio));
            Assert.AreEqual("Todas as vagas estão ocupadas.", cheio);
            vm.Assign(extra, PlayerSheetViewModel.AttrsOf(elenco[vm.Slots].Position).First());
            Assert.AreEqual(vm.Slots, vm.Assignments.Count, "Assign recusado não muda o rascunho");

            // Quem já está no treino pode trocar de foco mesmo com tudo cheio.
            var primeiro = elenco[0];
            Assert.IsTrue(vm.CanAssign(primeiro.Id, out _));
            var outro = PlayerSheetViewModel.AttrsOf(primeiro.Position).Last();
            vm.Assign(primeiro.Id, outro);
            Assert.AreEqual(outro, vm.Assignments[primeiro.Id]);

            // Tirar libera a vaga.
            vm.Remove(primeiro.Id);
            Assert.IsTrue(vm.CanAssign(extra, out _));
            Assert.AreEqual($"{vm.Slots - 1} de {vm.Slots} vagas", ScreenTexts.TrainingSlots(vm));
        }

        [Test] public void Treino_AtributoForaDaPosicao_Ignorado()
        {
            var g = Nova(1);
            var goleiro = g.UserTeam.Squad.First(p => p.Position == Position.GOL);
            var vm = new TrainingViewModel(g);
            vm.Assign(goleiro.Id, Attr.Finalizacao); // goleiro não treina finalização
            Assert.IsEmpty(vm.Assignments);
            vm.Assign(goleiro.Id, Attr.Reflexo);
            Assert.AreEqual(Attr.Reflexo, vm.Assignments[goleiro.Id]);
        }

        [Test] public void Treino_Automatico_PreencheAteAsVagas_SoComAtributosDaPosicao()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            vm.Auto();
            Assert.AreEqual(vm.Slots, vm.Assignments.Count);
            foreach (var par in vm.Assignments)
            {
                var jogador = g.UserTeam.Find(par.Key);
                Assert.IsNotNull(jogador);
                CollectionAssert.Contains(PlayerSheetViewModel.AttrsOf(jogador.Position).ToList(), par.Value);
            }
            // O plano que a tela confirma é o mesmo do rascunho.
            CollectionAssert.AreEquivalent(vm.Assignments, vm.ToPlan().Assignments);
        }

        [Test] public void Treino_Automatico_PoupaOsCansados_MesmoSobrandoVaga()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            var t = g.Data.Tuning;
            int limite = t.AiLineupMaxFatigue - t.FatigueGainTrained;
            vm.Auto();
            var antes = vm.Assignments.Keys.ToList();

            // Todos cansados demais, menos dois dos escolhidos, que estão bem no limite.
            foreach (var p in g.UserTeam.Squad) p.Fatigue = limite + 1;
            foreach (var id in antes.Take(2)) g.UserTeam.Find(id).Fatigue = limite;
            vm.Auto();
            CollectionAssert.AreEquivalent(antes.Take(2), vm.Assignments.Keys);

            // O cansado ainda pode ser escolhido à mão.
            vm.Toggle(antes[2]);
            Assert.IsTrue(vm.Assignments.ContainsKey(antes[2]));
        }

        [Test] public void Treino_VagasLivres_ContaETextoDaPergunta()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            Assert.AreEqual(vm.Slots, vm.OpenSlots);
            StringAssert.Contains($"{vm.Slots} vagas livres", ScreenTexts.TrainingOpenSlots(vm));
            foreach (var p in g.UserTeam.Squad.Take(vm.Slots - 1)) vm.Toggle(p.Id);
            Assert.AreEqual(1, vm.OpenSlots);
            StringAssert.Contains("1 vaga livre no", ScreenTexts.TrainingOpenSlots(vm));
            vm.Toggle(g.UserTeam.Squad[vm.Slots].Id);
            Assert.AreEqual(0, vm.OpenSlots);
        }

        [Test] public void Treino_LinhasMostramOValorDeCadaAtributo()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            foreach (var linha in vm.Rows)
            {
                var p = g.UserTeam.Find(linha.Id);
                CollectionAssert.AreEquivalent(linha.Options, linha.Values.Keys);
                foreach (var a in linha.Options) Assert.AreEqual(p.GetAttr(a), linha.Values[a], linha.Name + " " + a);
            }
            // Lido na hora: o valor acompanha o jogador.
            var primeiro = g.UserTeam.Squad[0];
            var attr = vm.Rows[0].Options[0];
            int antes = vm.Rows[0].Values[attr];
            primeiro.AddAttr(attr, antes < 20 ? 1 : -1);
            Assert.AreNotEqual(antes, vm.Rows[0].Values[attr]);
        }

        [Test] public void Treino_RascunhoNaoConfirmado_EPrevisaoDeFadiga()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            var p = g.UserTeam.Squad[0];
            p.Fatigue = 12;
            Assert.IsFalse(vm.HasChanges, "sem escolha não há o que perder");
            Assert.AreEqual("12", ScreenTexts.FatigueForecast(vm.Rows[0]));
            vm.Toggle(p.Id);
            Assert.IsTrue(vm.HasChanges);
            Assert.AreEqual($"12 → {12 + vm.FatigueGain}", ScreenTexts.FatigueForecast(vm.Rows[0]));
            vm.Toggle(p.Id);
            Assert.IsFalse(vm.HasChanges);

            vm.Toggle(p.Id);
            g.SetTraining(vm.ToPlan());
            g.ApplyTraining();
            Assert.IsFalse(vm.HasChanges, "treino feito: nada a perder");
        }

        [Test] public void Escalacao_RascunhoNaoConfirmado()
        {
            var g = Nova(1);
            var vm = new LineupViewModel(g);
            Assert.IsFalse(vm.HasChanges);
            string titular = g.UserTeam.LineupIds[1], reserva = g.UserTeam.BenchIds[0];
            vm.Swap(titular, reserva);
            Assert.IsTrue(vm.HasChanges);
            vm.Swap(titular, reserva);
            Assert.IsFalse(vm.HasChanges, "desfeito: igual ao confirmado");
            vm.Swap(titular, reserva);
            g.SetLineup(vm.FormationId, vm.ToIds(), vm.ToBenchIds());
            Assert.IsFalse(vm.HasChanges, "confirmado");
            vm.SetFormation(g.Data.Formations.Keys.First(k => k != vm.FormationId));
            Assert.IsTrue(vm.HasChanges, "formação");
        }

        [Test] public void Treino_Confirmar_AplicaNoCore_ESubidasDeNivelVoltam()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            vm.Auto();
            Assert.IsTrue(vm.CanConfirm);
            g.SetTraining(vm.ToPlan());
            var ups = g.ApplyTraining();
            Assert.IsNotNull(ups);
            Assert.IsTrue(g.State.TrainingDoneThisWeek);
        }

        [Test] public void Treino_DepoisDeAplicado_NaoAceitaMais()
        {
            var g = Nova(1);
            var antes = new TrainingViewModel(g);
            antes.Auto();
            g.SetTraining(antes.ToPlan());
            g.ApplyTraining();

            var vm = new TrainingViewModel(g);
            Assert.IsTrue(vm.Done);
            Assert.IsFalse(vm.CanAssign(g.UserTeam.Squad[0].Id, out var motivo));
            Assert.AreEqual("O treino desta semana já foi feito.", motivo);
            vm.Assign(g.UserTeam.Squad[0].Id, PlayerSheetViewModel.AttrsOf(g.UserTeam.Squad[0].Position).First());
            vm.Auto();
            Assert.IsEmpty(vm.Assignments, "nada muda no rascunho depois do treino");
            Assert.IsFalse(vm.CanConfirm);
            Assert.AreEqual("O treino desta semana já foi feito.", vm.ConfirmBlockedReason);
        }

        // ---- Eventos ----

        [Test] public void Evento_MostraTituloTextoEEscolhas_SemConsequencias()
        {
            var g = Nova(SementeComEvento);
            var vm = EventViewModel.From(g, 0);
            var def = g.Data.Events.First(e => e.Id == g.State.PendingEvents[0].EventId);
            Assert.AreEqual(def.Title, vm.Title);
            Assert.AreEqual(def.Text, vm.Text);
            CollectionAssert.AreEqual(def.Choices.Select(c => c.Text).ToList(), vm.Choices);
            Assert.IsNull(EventViewModel.From(g, 99), "índice fora da lista não lança");
        }

        [Test] public void Evento_ResumoDaEscolha_UmItemPorEfeito_EmPortugues()
        {
            var data = Dados;
            // Sinal sempre "+" ou "−" (U+2212), nunca o hífen do teclado; número no fim.
            var formato = new Regex("^.+ [+−][0-9]+$");
            foreach (var e in data.Events)
                for (int c = 0; c < e.Choices.Count; c++)
                {
                    var linhas = EventViewModel.DescribeOutcome(e, c, data);
                    Assert.AreEqual(e.Choices[c].Effects.Count, linhas.Count, e.Id + " escolha " + c);
                    foreach (var l in linhas)
                    {
                        StringAssert.DoesNotContain("-", l, e.Id);
                        Assert.IsTrue(formato.IsMatch(l), e.Id + ": " + l);
                    }
                }
        }

        [Test] public void Evento_ResumoDaEscolha_FormatoExatoDeCadaTipo()
        {
            var data = Dados;
            EventDef Def(string id) => data.Events.First(e => e.Id == id);

            // Team+Morale, Coach+SkillPoints, Team+Morale negativo
            CollectionAssert.AreEqual(new[] { "Pontos de habilidade +2", "Moral do elenco −3" },
                EventViewModel.DescribeOutcome(Def("proposta_outro_clube"), 1, data));
            CollectionAssert.AreEqual(new[] { "Moral do elenco +4" },
                EventViewModel.DescribeOutcome(Def("proposta_outro_clube"), 0, data));
            // Team+Attribute
            CollectionAssert.AreEqual(new[] { "Moral do elenco +3", "Mentalidade do elenco +1" },
                EventViewModel.DescribeOutcome(Def("elenco_desanimado"), 1, data));
            CollectionAssert.AreEqual(new[] { "Moral do elenco +6", "Mentalidade do elenco −1" },
                EventViewModel.DescribeOutcome(Def("crise_torcida"), 2, data));
            // Team+Xp
            CollectionAssert.AreEqual(new[] { "XP do elenco +30", "Moral do elenco −3" },
                EventViewModel.DescribeOutcome(Def("embalo_vitorias"), 2, data));
            // SubjectPlayer: com nome e sem nome
            CollectionAssert.AreEqual(new[] { "Moral de Caio −3", "XP de Caio +40" },
                EventViewModel.DescribeOutcome(Def("jovem_pede_chance"), 1, data, "Caio"));
            CollectionAssert.AreEqual(new[] { "Mentalidade de Caio +1", "Moral de Caio −2" },
                EventViewModel.DescribeOutcome(Def("jovem_pede_chance"), 2, data, "Caio"));
            CollectionAssert.AreEqual(new[] { "Moral do jogador −3", "XP do jogador +40" },
                EventViewModel.DescribeOutcome(Def("jovem_pede_chance"), 1, data));
        }

        [Test] public void Evento_ResolverTodos_LiberaAPartidaNoHub()
        {
            var g = Nova(SementeComEvento);
            Assert.IsFalse(WeekHubViewModel.From(g).CanPlay);
            int guarda = 0;
            while (g.State.PendingEvents.Count > 0 && guarda++ < 20)
            {
                var vm = EventViewModel.From(g, 0);
                Assert.IsNotNull(vm);
                Assert.IsNotEmpty(vm.Choices);
                var resumo = vm.OutcomeOf(0);
                Assert.IsNotEmpty(resumo);
                g.ResolveEvent(0, 0);
            }
            Assert.IsTrue(WeekHubViewModel.From(g).CanPlay);
        }

        [Test] public void Evento_NomeDoJogadorDoEvento_VemDaSessao()
        {
            var g = Nova(1);
            var alvo = g.UserTeam.Squad[3];
            g.State.PendingEvents.Add(new ActiveEvent { EventId = "jovem_pede_chance", SubjectPlayerId = alvo.Id });
            var vm = EventViewModel.From(g, g.State.PendingEvents.Count - 1);
            Assert.AreEqual(alvo.Name, vm.SubjectName);
            Assert.AreEqual("Moral de " + alvo.Name + " +8", vm.OutcomeOf(0)[0]);
        }

        [Test] public void SubidasDeNivel_ViramTextoComONomeDoJogador()
        {
            var g = Nova(1);
            var p = g.UserTeam.Squad[0];
            var ups = new List<LevelUp>
            {
                new LevelUp { PlayerId = p.Id, NewLevel = 4 },
                new LevelUp { PlayerId = p.Id, NewLevel = 5, TraitOffer = new List<string> { "x" } },
            };
            Assert.AreEqual("", ScreenTexts.LevelUps(g, new List<LevelUp>()));
            Assert.AreEqual(p.Name + " subiu para o nível 4\n" + p.Name + " subiu para o nível 5 · nova oferta de traço",
                ScreenTexts.LevelUps(g, ups));
        }

        // ---- Técnico ----

        [Test] public void Tecnico_MostraAtributosEPontos_ComOsDoisRamos()
        {
            var g = Nova(1);
            g.State.Coach.SkillPoints = 3;
            var vm = CoachViewModel.From(g);
            Assert.AreEqual(g.State.Coach.Tatica, vm.Tatica);
            Assert.AreEqual(g.State.Coach.Carisma, vm.Carisma);
            Assert.AreEqual(g.State.Coach.LeituraDeJogo, vm.LeituraDeJogo);
            Assert.AreEqual(3, vm.SkillPoints);
            Assert.AreEqual(CoachService.ActionPointsFor(g.State.Coach, g.Data), vm.ActionPointsPerMatch);
            Assert.AreEqual(CoachService.TrainingSlotsFor(g.State.Coach, g.Data), vm.TrainingSlots);
            CollectionAssert.AreEqual(new[] { "Motivador", "Estrategista" }, vm.Branches.Select(b => b.Name).ToList());
            Assert.AreEqual(g.Data.Skills.Count, vm.Branches.Sum(b => b.Nodes.Count));
        }

        [Test] public void Tecnico_NosVemDepoisDoPreRequisito()
        {
            var vm = CoachViewModel.From(Nova(1));
            foreach (var ramo in vm.Branches)
            {
                var vistos = new HashSet<string>();
                foreach (var no in ramo.Nodes)
                {
                    var def = Dados.Skills[no.Id];
                    if (!string.IsNullOrEmpty(def.RequiresId))
                        Assert.IsTrue(vistos.Contains(def.RequiresId), no.Id + " antes do pré-requisito");
                    vistos.Add(no.Id);
                }
            }
        }

        [Test] public void Tecnico_NoComPreRequisitoFaltando_BloqueadoComMotivoDoTexts()
        {
            var g = Nova(1);
            g.State.Coach.SkillPoints = 10;
            var vm = CoachViewModel.From(g);
            var no = vm.Branches.SelectMany(b => b.Nodes).First(n => Dados.Skills[n.Id].RequiresId != null);
            Assert.IsFalse(no.CanUnlock);
            Assert.AreEqual(Texts.Unlock(UnlockResult.MissingRequirement), no.BlockedReason);
        }

        [Test] public void Tecnico_CanUnlockBateComOResultadoDoCore()
        {
            var data = Dados;
            // Vários estados: sem pontos, poucos, muitos, e com a primeira habilidade de cada ramo já comprada.
            foreach (int pontos in new[] { 0, 1, 2, 10 })
                foreach (bool comprouRaizes in new[] { false, true })
                {
                    var g = GameSession.NewSeason(data, 1);
                    g.State.Coach.SkillPoints = 20;
                    if (comprouRaizes)
                        foreach (var raiz in data.Skills.Values.Where(s => string.IsNullOrEmpty(s.RequiresId)))
                            g.UnlockSkill(raiz.Id);
                    g.State.Coach.SkillPoints = pontos;

                    var vm = CoachViewModel.From(g);
                    foreach (var no in vm.Branches.SelectMany(b => b.Nodes))
                    {
                        // A cópia é do save: o Core compra nela, o estado de g não muda.
                        var copia = GameSession.Load(data, g.Save());
                        var resultado = copia.UnlockSkill(no.Id);
                        string contexto = $"{no.Id} com {pontos} pontos (raízes: {comprouRaizes})";
                        Assert.AreEqual(resultado == UnlockResult.Ok, no.CanUnlock, contexto);
                        Assert.AreEqual(resultado == UnlockResult.Ok, no.BlockedReason == null, contexto);
                        if (resultado != UnlockResult.Ok)
                            Assert.AreEqual(Texts.Unlock(resultado), no.BlockedReason, contexto);
                        Assert.AreEqual(resultado == UnlockResult.AlreadyUnlocked, no.Unlocked, contexto);
                    }
                }
        }

        [Test] public void Treino_DepoisDeConfirmar_LinhasMostramNivelEFadigaAtuais()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            // Fadiga no meio: dá para ver subir (quem treina) e descer (quem descansa).
            foreach (var p in g.UserTeam.Squad) p.Fatigue = 50;
            vm.Auto();
            g.SetTraining(vm.ToPlan());
            g.ApplyTraining();

            foreach (var linha in vm.Rows)
            {
                var p = g.UserTeam.Find(linha.Id);
                Assert.AreEqual(p.Fatigue, linha.Fatigue, linha.Name);
                Assert.AreEqual(p.Level, linha.Level, linha.Name);
                if (vm.Assignments.ContainsKey(linha.Id)) Assert.Greater(linha.Fatigue, 50, "quem treina cansa");
                else Assert.Less(linha.Fatigue, 50, "quem descansa recupera");
            }
        }

        [Test] public void Treino_CliqueNaLinha_LigaComFocoAutomatico_EDesliga()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            var elenco = g.UserTeam.Squad;
            var p = elenco[0];
            vm.Toggle(p.Id);
            Assert.AreEqual(AiManager.AutoFocus(p), vm.Assignments[p.Id]);
            vm.Toggle(p.Id);
            CollectionAssert.IsEmpty(vm.Assignments);

            // Escolhido pelo foco também sai pela linha.
            vm.Assign(p.Id, PlayerSheetViewModel.AttrsOf(p.Position).Last());
            vm.Toggle(p.Id);
            CollectionAssert.IsEmpty(vm.Assignments);

            // Vagas cheias: não entra mais ninguém, mas quem está dentro sai.
            foreach (var x in elenco.Take(vm.Slots)) vm.Toggle(x.Id);
            var deFora = elenco[vm.Slots];
            vm.Toggle(deFora.Id);
            Assert.IsFalse(vm.Assignments.ContainsKey(deFora.Id));
            vm.Toggle(p.Id);
            Assert.AreEqual(vm.Slots - 1, vm.Assignments.Count);

            // Treino feito: o clique não muda nada.
            g.SetTraining(vm.ToPlan());
            g.ApplyTraining();
            vm.Toggle(p.Id);
            Assert.AreEqual(vm.Slots - 1, vm.Assignments.Count);
        }

        [Test] public void Treino_PrevisaoSoNosEscolhidos_EBateComOResultado()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            foreach (var p in g.UserTeam.Squad) p.Fatigue = 50;
            vm.Auto();
            var antes = vm.Rows.ToDictionary(r => r.Id);
            foreach (var r in antes.Values)
            {
                bool escolhido = vm.Assignments.ContainsKey(r.Id);
                Assert.AreEqual(escolhido, r.FatigueForecast > r.Fatigue, r.Name + " fadiga");
                Assert.AreEqual(escolhido, r.XpForecast > r.XpProgress, r.Name + " XP");
            }

            g.SetTraining(vm.ToPlan());
            g.ApplyTraining();
            foreach (var r in vm.Rows)
            {
                Assert.AreEqual(r.Fatigue, r.FatigueForecast, "treino feito: sem previsão");
                Assert.AreEqual(r.XpProgress, r.XpForecast, "treino feito: sem previsão");
                if (!vm.Assignments.ContainsKey(r.Id)) continue;
                Assert.AreEqual(antes[r.Id].FatigueForecast, r.Fatigue, r.Name);
                if (r.Level == antes[r.Id].Level) Assert.AreEqual(antes[r.Id].XpForecast, r.XpProgress, 1e-5f, r.Name);
            }
        }

        [Test] public void Treino_CanToggle_FechaDepoisDoTreino_EOsFocosForaDaPosicao()
        {
            var g = Nova(1);
            var vm = new TrainingViewModel(g);
            var p = g.UserTeam.Squad.First(x => x.Position == Position.GOL);
            Assert.IsTrue(vm.CanToggle(p.Id, Attr.Reflexo));
            Assert.IsFalse(vm.CanToggle(p.Id, Attr.Finalizacao), "foco fora da posição");
            vm.Assign(p.Id, Attr.Reflexo);
            Assert.IsTrue(vm.CanToggle(p.Id, Attr.Reflexo), "quem está nele pode sair");

            g.SetTraining(vm.ToPlan());
            g.ApplyTraining();
            Assert.IsFalse(vm.CanToggle(p.Id, Attr.Reflexo), "treino feito: nem o escolhido mexe");
            Assert.IsFalse(vm.CanToggle(p.Id, Attr.Posicionamento));
        }
    }
}
