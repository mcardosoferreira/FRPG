using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Game.Core.Tests
{
    public class EventTests
    {
        GameData data;
        ProgressionService prog;

        [SetUp] public void SetUp() { data = TestData.Load(); prog = new ProgressionService(data); }

        // Estado com um time do usuário de 4 jogadores (um deles da base) e moral neutra.
        SeasonState NewState(int round = 1)
        {
            var team = new Team { Id = "user", IsUserControlled = true };
            for (int i = 1; i <= 4; i++)
            {
                var p = TestFactory.Player("p" + i);
                p.PotentialLevel = 10;
                p.IsYouth = i == 4;
                team.Squad.Add(p);
            }
            var s = new SeasonState { UserTeamId = "user", CurrentRound = round };
            s.Teams.Add(team);
            return s;
        }

        EventDef Find(ConditionType type) => data.Events.First(e => e.Condition.Type == type);

        [Test] public void SoSorteiaEventosComCondicaoValida()
        {
            var rng = new XorShiftRandom(11);
            for (int i = 0; i < 500; i++)
            {
                var s = NewState(); // sem sequência de derrotas, moral 70, jovem com minutos 0 mas rodada 1
                s.MinutesThisSeason["p4"] = 90;
                foreach (var ev in EventDeck.Draw(s, data, rng))
                {
                    var type = data.Events.First(d => d.Id == ev.EventId).Condition.Type;
                    Assert.AreNotEqual(ConditionType.LosingStreakAtLeast, type);
                    Assert.AreNotEqual(ConditionType.WinningStreakAtLeast, type);
                    Assert.AreNotEqual(ConditionType.TeamMoraleBelow, type);
                    Assert.AreNotEqual(ConditionType.PlayerMoraleBelow, type);
                    Assert.AreNotEqual(ConditionType.YouthWithoutMinutes, type);
                }
            }
        }

        [Test] public void CondicaoValida_EntraNoSorteio()
        {
            var crise = Find(ConditionType.LosingStreakAtLeast);
            var rng = new XorShiftRandom(5);
            bool saiu = false;
            for (int i = 0; i < 500 && !saiu; i++)
            {
                var s = NewState();
                s.LosingStreak = crise.Condition.Value;
                saiu = EventDeck.Draw(s, data, rng).Any(ev => ev.EventId == crise.Id);
            }
            Assert.IsTrue(saiu);
        }

        [Test] public void Sorteia1ou2_Distintos()
        {
            var t = data.Tuning;
            var rng = new XorShiftRandom(3);
            var sizes = new HashSet<int>();
            for (int i = 0; i < 300; i++)
            {
                var drawn = EventDeck.Draw(NewState(), data, rng);
                Assert.GreaterOrEqual(drawn.Count, t.EventsPerWeekMin);
                Assert.LessOrEqual(drawn.Count, t.EventsPerWeekMax);
                Assert.AreEqual(drawn.Count, drawn.Select(d => d.EventId).Distinct().Count());
                sizes.Add(drawn.Count);
            }
            Assert.AreEqual(t.EventsPerWeekMax - t.EventsPerWeekMin + 1, sizes.Count); // todos os tamanhos aparecem
        }

        [Test] public void SemElegiveis_DevolveListaVazia()
        {
            data.Events.Clear();
            Assert.AreEqual(0, EventDeck.Draw(NewState(), data, new XorShiftRandom(1)).Count);
        }

        [Test] public void RespeitaCooldown()
        {
            var cooldown = data.Tuning.EventCooldownRounds;
            var s = NewState();
            var rng = new XorShiftRandom(9);
            var lastSeen = new Dictionary<string, int>();
            for (int round = 1; round <= 40; round++)
            {
                s.CurrentRound = round;
                foreach (var ev in EventDeck.Draw(s, data, rng))
                {
                    if (lastSeen.TryGetValue(ev.EventId, out var prev))
                        Assert.GreaterOrEqual(round - prev, cooldown, $"{ev.EventId} voltou cedo");
                    lastSeen[ev.EventId] = round;
                }
            }
            Assert.Greater(lastSeen.Count, 0);
        }

        [Test] public void MesmaSemente_MesmoSorteio()
        {
            string Run()
            {
                var s = NewState(); var rng = new XorShiftRandom(77);
                var parts = new List<string>();
                for (int round = 1; round <= 20; round++)
                {
                    s.CurrentRound = round;
                    parts.AddRange(EventDeck.Draw(s, data, rng).Select(e => e.EventId + ":" + e.SubjectPlayerId));
                }
                return string.Join(",", parts);
            }
            Assert.AreEqual(Run(), Run());
        }

        [Test] public void JovemSemMinutos_TemJovemComoAlvo()
        {
            var def = Find(ConditionType.YouthWithoutMinutes);
            var rng = new XorShiftRandom(21);
            int vezes = 0;
            for (int i = 0; i < 500; i++)
            {
                var s = NewState(def.Condition.Value);
                foreach (var ev in EventDeck.Draw(s, data, rng).Where(x => x.EventId == def.Id))
                {
                    vezes++;
                    Assert.AreEqual("p4", ev.SubjectPlayerId); // único jovem sem minutos
                }
            }
            Assert.Greater(vezes, 0);
            // Com minutos jogados, o evento não vale.
            var com = NewState(def.Condition.Value); com.MinutesThisSeason["p4"] = 30;
            for (int i = 0; i < 200; i++)
                Assert.IsFalse(EventDeck.Draw(com, data, rng).Any(x => x.EventId == def.Id));
        }

        [Test] public void MoralBaixa_TemJogadorDeMoralBaixaComoAlvo()
        {
            var def = Find(ConditionType.PlayerMoraleBelow);
            var rng = new XorShiftRandom(4);
            int vezes = 0;
            for (int i = 0; i < 500; i++)
            {
                var s = NewState();
                s.UserTeam.Find("p2").Morale = def.Condition.Value - 1;
                foreach (var ev in EventDeck.Draw(s, data, rng).Where(x => x.EventId == def.Id))
                { vezes++; Assert.AreEqual("p2", ev.SubjectPlayerId); }
            }
            Assert.Greater(vezes, 0);
        }

        [Test] public void Efeito_LimitadoAFaixa()
        {
            data.Events.Add(new EventDef
            {
                Id = "teste", Title = "t", Text = "t", Condition = new EventCondition { Type = ConditionType.Always },
                Choices =
                {
                    new EventChoice { Text = "a", Effects =
                    {
                        new EventEffect { Target = EffectTarget.SubjectPlayer, Stat = EffectStat.Morale, Amount = 10 },
                        new EventEffect { Target = EffectTarget.SubjectPlayer, Stat = EffectStat.Attribute, Attribute = Attr.Passe, Amount = 3 },
                    } },
                    new EventChoice { Text = "b", Effects =
                    {
                        new EventEffect { Target = EffectTarget.SubjectPlayer, Stat = EffectStat.Morale, Amount = -200 },
                        new EventEffect { Target = EffectTarget.SubjectPlayer, Stat = EffectStat.Attribute, Attribute = Attr.Passe, Amount = -30 },
                    } },
                }
            });
            var s = NewState();
            var p = s.UserTeam.Find("p1"); p.Morale = 98; p.Attributes[Attr.Passe] = 20;
            EventResolver.Apply(s, new ActiveEvent { EventId = "teste", SubjectPlayerId = "p1" }, 0, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(Player.MaxMeter, p.Morale);
            Assert.AreEqual(Player.MaxAttr, p.GetAttr(Attr.Passe));
            EventResolver.Apply(s, new ActiveEvent { EventId = "teste", SubjectPlayerId = "p1" }, 1, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(Player.MinMeter, p.Morale);
            Assert.AreEqual(Player.MinAttr, p.GetAttr(Attr.Passe));
        }

        [Test] public void EfeitoDeXp_PassaPeloAprendizRapido()
        {
            var fast = data.Traits.Values.First(t => t.Effect == TraitEffectType.FastLearner);
            data.Events.Add(new EventDef
            {
                Id = "xp", Title = "t", Text = "t", Condition = new EventCondition { Type = ConditionType.Always },
                Choices = { new EventChoice { Text = "a", Effects =
                    { new EventEffect { Target = EffectTarget.SubjectPlayer, Stat = EffectStat.Xp, Amount = 10 } } } }
            });
            var s = NewState();
            var comTraco = s.UserTeam.Find("p1"); comTraco.TraitIds.Add(fast.Id);
            var sem = s.UserTeam.Find("p2");
            EventResolver.Apply(s, new ActiveEvent { EventId = "xp", SubjectPlayerId = "p1" }, 0, data, prog, new XorShiftRandom(1));
            EventResolver.Apply(s, new ActiveEvent { EventId = "xp", SubjectPlayerId = "p2" }, 0, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(10, sem.Xp);
            Assert.Greater(comTraco.Xp, sem.Xp);
        }

        [Test] public void EfeitoNoTecnicoETime()
        {
            data.Events.Add(new EventDef
            {
                Id = "misto", Title = "t", Text = "t", Condition = new EventCondition { Type = ConditionType.Always },
                Choices = { new EventChoice { Text = "a", Effects =
                {
                    new EventEffect { Target = EffectTarget.Team, Stat = EffectStat.Morale, Amount = -5 },
                    new EventEffect { Target = EffectTarget.Coach, Stat = EffectStat.SkillPoints, Amount = 2 },
                } } }
            });
            var s = NewState();
            var moraleBefore = s.UserTeam.Squad.Select(p => p.Morale).ToList();
            EventResolver.Apply(s, new ActiveEvent { EventId = "misto" }, 0, data, prog, new XorShiftRandom(1));
            Assert.AreEqual(2, s.Coach.SkillPoints);
            CollectionAssert.AreEqual(moraleBefore.Select(m => m - 5), s.UserTeam.Squad.Select(p => p.Morale));
        }

        [Test] public void EscolhaInexistente_Lanca()
        {
            var s = NewState();
            var def = data.Events.First();
            var ev = new ActiveEvent { EventId = def.Id, SubjectPlayerId = "p1" };
            Assert.Throws<ArgumentOutOfRangeException>(() => EventResolver.Apply(s, ev, def.Choices.Count, data, prog, new XorShiftRandom(1)));
            Assert.Throws<ArgumentOutOfRangeException>(() => EventResolver.Apply(s, ev, -1, data, prog, new XorShiftRandom(1)));
        }

        [Test] public void Dados_12EventosCobrindoCondicoes()
        {
            Assert.AreEqual(12, data.Events.Count);
            Assert.AreEqual(12, data.Events.Select(e => e.Id).Distinct().Count());
            foreach (ConditionType type in Enum.GetValues(typeof(ConditionType)))
                Assert.IsTrue(data.Events.Any(e => e.Condition.Type == type), $"Nenhum evento com {type}");
            foreach (var e in data.Events)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(e.Title));
                Assert.IsFalse(string.IsNullOrWhiteSpace(e.Text));
                Assert.That(e.Choices.Count, Is.InRange(2, 3), e.Id);
                foreach (var c in e.Choices)
                {
                    Assert.IsFalse(string.IsNullOrWhiteSpace(c.Text), e.Id);
                    Assert.IsNotEmpty(c.Effects, e.Id);
                }
            }
            Assert.IsTrue(data.Events.Any(e => e.Condition.Type == ConditionType.LosingStreakAtLeast && e.Condition.Value == 3));
            Assert.IsTrue(data.Events.Any(e => e.Condition.Type == ConditionType.YouthWithoutMinutes && e.Condition.Value == 2));
            Assert.IsTrue(data.Events.Any(e => e.Id == "proposta_outro_clube"));
        }

        [Test] public void Carregador_RejeitaEventoSemEscolhasValidas()
        {
            var dir = TestData.CopyDataToTemp();
            try
            {
                File.WriteAllText(Path.Combine(dir, "events.json"),
                    "[{\"Id\":\"x\",\"Title\":\"t\",\"Text\":\"t\",\"Condition\":{\"Type\":\"Always\",\"Value\":0},\"Choices\":[{\"Text\":\"a\",\"Effects\":[]}]}]");
                var ex = Assert.Throws<GameDataException>(() => GameDataLoader.LoadFromDirectory(dir));
                StringAssert.Contains("events.json", ex.Message);
            }
            finally { TestData.DeleteTemp(dir); }
        }

        // Jogador-alvo p4 (jovem); todos os jogadores começam no extremo pedido.
        SeasonState ExtremeState(bool high)
        {
            var s = NewState();
            foreach (var p in s.UserTeam.Squad)
            {
                p.Morale = high ? Player.MaxMeter : Player.MinMeter;
                p.Fatigue = high ? Player.MaxMeter : Player.MinMeter;
                foreach (Attr a in Enum.GetValues(typeof(Attr))) p.Attributes[a] = high ? Player.MaxAttr : Player.MinAttr;
            }
            return s;
        }

        [Test] public void EventosDoJogo_TodasAsEscolhasAplicamSemEstourarFaixas()
        {
            foreach (var def in data.Events)
                for (int choice = 0; choice < def.Choices.Count; choice++)
                    foreach (var high in new[] { true, false })
                    {
                        var s = ExtremeState(high);
                        var ev = new ActiveEvent { EventId = def.Id, SubjectPlayerId = EventDeck.HasSubject(def.Condition.Type) ? "p4" : null };
                        Assert.DoesNotThrow(() => EventResolver.Apply(s, ev, choice, data, prog, new XorShiftRandom(1)), $"{def.Id}/{choice}");
                        foreach (var p in s.UserTeam.Squad)
                        {
                            Assert.That(p.Morale, Is.InRange(Player.MinMeter, Player.MaxMeter), $"{def.Id}/{choice} moral");
                            Assert.That(p.Fatigue, Is.InRange(Player.MinMeter, Player.MaxMeter), $"{def.Id}/{choice} fadiga");
                            foreach (Attr a in Enum.GetValues(typeof(Attr)))
                                Assert.That(p.GetAttr(a), Is.InRange(Player.MinAttr, Player.MaxAttr), $"{def.Id}/{choice} {a}");
                        }
                        Assert.GreaterOrEqual(s.Coach.SkillPoints, 0, def.Id);
                    }
        }

        // Soma por (alvo, estatística, atributo). Todas as estatísticas dos dados são "quanto maior, melhor"
        // (não há fadiga nem custo positivo nos eventos); se surgir uma, ajuste o sinal aqui.
        static Dictionary<string, int> Totals(EventChoice c)
        {
            var d = new Dictionary<string, int>();
            foreach (var fx in c.Effects)
            {
                var key = $"{fx.Target}|{fx.Stat}|{fx.Attribute}";
                d[key] = (d.TryGetValue(key, out var v) ? v : 0) + fx.Amount;
            }
            return d;
        }

        static bool Dominates(EventChoice a, EventChoice b)
        {
            var ta = Totals(a); var tb = Totals(b);
            bool strictly = false;
            foreach (var key in ta.Keys.Union(tb.Keys))
            {
                int va = ta.TryGetValue(key, out var x) ? x : 0, vb = tb.TryGetValue(key, out var y) ? y : 0;
                if (va < vb) return false;
                if (va > vb) strictly = true;
            }
            return strictly;
        }

        [Test] public void EventosDoJogo_NenhumaEscolhaDominaOutra()
        {
            foreach (var def in data.Events)
                for (int i = 0; i < def.Choices.Count; i++)
                    for (int j = 0; j < def.Choices.Count; j++)
                        if (i != j)
                            Assert.IsFalse(Dominates(def.Choices[i], def.Choices[j]),
                                $"{def.Id}: escolha {i} domina a escolha {j}");
        }

        [Test] public void AlvoInvalido_NaoDeixaEscolhaAplicadaPelaMetade()
        {
            data.Events.Add(new EventDef
            {
                Id = "metade", Title = "t", Text = "t", Condition = new EventCondition { Type = ConditionType.PlayerMoraleBelow, Value = 40 },
                Choices = { new EventChoice { Text = "a", Effects =
                {
                    new EventEffect { Target = EffectTarget.Team, Stat = EffectStat.Morale, Amount = -5 },
                    new EventEffect { Target = EffectTarget.Coach, Stat = EffectStat.SkillPoints, Amount = 1 },
                    new EventEffect { Target = EffectTarget.SubjectPlayer, Stat = EffectStat.Morale, Amount = 5 },
                } } }
            });
            var s = NewState();
            var moraleBefore = s.UserTeam.Squad.Select(p => p.Morale).ToList();
            Assert.Throws<InvalidOperationException>(() =>
                EventResolver.Apply(s, new ActiveEvent { EventId = "metade", SubjectPlayerId = "naoexiste" }, 0, data, prog, new XorShiftRandom(1)));
            CollectionAssert.AreEqual(moraleBefore, s.UserTeam.Squad.Select(p => p.Morale));
            Assert.AreEqual(0, s.Coach.SkillPoints);
        }
    }
}
