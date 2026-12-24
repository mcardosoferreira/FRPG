using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    // Resolve um lance: quem ataca, construção da jogada, finalização, cartão e fadiga.
    // Toda chance é "base + ajustes" e depois limitada entre ChanceMin e ChanceMax.
    internal class LanceResolver
    {
        // Disputa equilibrada: sem diferença nenhuma, cada lado tem metade da posse.
        const double EvenContest = 0.5;

        static readonly Position[] Midfield = { Position.VOL, Position.MEI };
        static readonly Position[] BuildUpPositions = { Position.MEI, Position.VOL, Position.LAT, Position.ATA };
        static readonly Position[] DefensePositions = { Position.ZAG, Position.LAT, Position.VOL };
        static readonly Position[] ShooterPositions = { Position.ATA, Position.MEI };

        readonly MatchSimulation _sim;
        readonly Tuning _t;
        readonly IRandom _rng;

        public LanceResolver(MatchSimulation sim, Tuning tuning, IRandom rng)
        {
            _sim = sim; _t = tuning; _rng = rng;
        }

        public void Resolve(int minute)
        {
            var attackSide = Roll(PossessionChanceHome()) ? Side.Home : Side.Away;
            var defendSide = Other(attackSide);
            var att = _sim.State(attackSide);
            var def = _sim.State(defendSide);

            var ctx = new LanceContext
            {
                Sim = _sim, Minute = minute, Stage = LanceStage.Construcao,
                AttackSide = attackSide, DefendSide = defendSide,
                Attacker = PickWeighted(att, BuildUpPositions, p => p.GetAttr(Attr.Passe) + p.GetAttr(Attr.Drible)),
                Defender = PickWeighted(def, DefensePositions, p => p.GetAttr(Attr.Defesa)),
            };
            _sim.SetBall(BallZones.Build(attackSide)); // a bola sobe pelo meio antes dos traços logarem
            TraitRules.Apply(ctx, _sim.Data); // traços e sinergias mexem em ctx.BuildUpBonus

            if (!Roll(BuildUpChance(ctx, att, def)))
            {
                _sim.Stats(ctx.Defender.Id).Tackles++;
                _sim.AddLog(minute, LogKind.Lance, defendSide, ctx.Defender.Id,
                    $"{minute}' {ctx.Defender.Name} desarma {ctx.Attacker.Name}.");
            }
            else
            {
                ctx.Stage = LanceStage.Finalizacao;
                _sim.SetBall(BallZones.Finish(attackSide)); // a bola chega à área: pênalti, gol e defesa saem aqui
                ctx.Shooter = PickWeighted(att, ShooterPositions, p => p.GetAttr(Attr.Finalizacao));
                ctx.Keeper = Keeper(def);
                // Parte das finalizações é pênalti; das outras, parte é bola aérea.
                ctx.IsPenalty = Roll(_t.PenaltyShareOfShots);
                ctx.IsAerial = !ctx.IsPenalty && Roll(_t.AerialShareOfShots);
                if (ctx.IsPenalty)
                    _sim.AddLog(minute, LogKind.Lance, attackSide, ctx.Shooter.Id,
                        $"{minute}' 🎯 Pênalti para {att.Team.Name}! {ctx.Shooter.Name} vai para a cobrança.");
                TraitRules.Apply(ctx, _sim.Data); // traços e sinergias mexem em ctx.GoalBonus

                if (Roll(GoalChance(ctx)))
                    _sim.ScoreGoal(attackSide, ctx.Shooter, minute);
                else
                {
                    _sim.Stats(ctx.Keeper.Id).Saves++;
                    _sim.AddLog(minute, LogKind.Defesa, defendSide, ctx.Keeper.Id,
                        $"{minute}' 🧤 {ctx.Keeper.Name} defende a finalização de {ctx.Shooter.Name}.");
                }
            }

            MaybeCard(ctx, def);
            AddFatigue(_sim.State(Side.Home));
            AddFatigue(_sim.State(Side.Away));
        }

        // ---------- Chances ----------

        // Chance de o mandante ficar com a bola neste lance.
        internal double PossessionChanceHome()
        {
            var h = _sim.State(Side.Home);
            var a = _sim.State(Side.Away);
            double p = EvenContest + _t.HomeAdvantage
                + _t.AttributeWeight * (MidfieldScore(h) - MidfieldScore(a))
                + _t.MoraleWeight * (AvgMorale(h) - AvgMorale(a))
                + TacticPossession(h) - TacticPossession(a)
                - _t.ShortHandedPenalty * (Missing(h) - Missing(a));
            return Clamp(p);
        }

        // Construção: (Passe + Drible) / 2 de quem conduz contra a Defesa de quem marca.
        double BuildUpChance(LanceContext ctx, SideState att, SideState def)
        {
            double attack = (Eff(ctx.Attacker, Attr.Passe) + Eff(ctx.Attacker, Attr.Drible)) / 2;
            double p = _t.BuildUpBaseChance
                + _t.AttributeWeight * (attack - Eff(ctx.Defender, Attr.Defesa))
                + _t.MoraleWeight * (ctx.Attacker.Morale - ctx.Defender.Morale)
                + (att.TacticType == OrderType.AtacarPelosLados ? OrderEffect(att) : 0)
                - (def.TacticType == OrderType.Recuar ? OrderEffect(def) : 0)
                + ctx.BuildUpBonus;
            return Clamp(p);
        }

        // Finalização contra a média de Reflexo e Posicionamento do goleiro.
        double GoalChance(LanceContext ctx)
        {
            double keeper = (Eff(ctx.Keeper, Attr.Reflexo) + Eff(ctx.Keeper, Attr.Posicionamento)) / 2;
            double p = _t.BaseGoalChance
                + _t.AttributeWeight * (Eff(ctx.Shooter, Attr.Finalizacao) - keeper)
                + _t.MoraleWeight * (ctx.Shooter.Morale - ctx.Keeper.Morale)
                + (ctx.IsPenalty ? _t.PenaltyGoalBonus : 0)
                + ctx.GoalBonus;
            return Clamp(p);
        }

        // Pressionar ganha posse; Recuar abre mão dela.
        double TacticPossession(SideState s)
        {
            if (s.TacticType == OrderType.Pressionar) return OrderEffect(s);
            if (s.TacticType == OrderType.Recuar) return -OrderEffect(s);
            return 0;
        }

        // Value da ordem multiplica o efeito base (Value 1 = OrderBaseEffect inteiro);
        // habilidades do técnico do lado reforçam o resultado.
        internal double OrderEffect(SideState s)
            => s.Tactic.Value * _t.OrderBaseEffect * CoachService.OrderEffectMultiplier(s.Coach, _sim.Data);

        // ---------- Rendimento ----------

        // Atributo com a perda por fadiga (cada ponto acima do limite tira uma fração do valor)
        // e a perda por jogar fora de posição.
        internal double Eff(Player p, Attr a)
        {
            int overLimit = Math.Max(0, p.Fatigue - _t.FatigueLateThreshold);
            double factor = Math.Max(0, 1 - overLimit * _t.FatiguePenaltyPerPoint);
            return p.GetAttr(a) * factor * (1 - PositionRules.Penalty(p.Position, RoleOf(p), _t));
        }

        double MidfieldScore(SideState s)
        {
            var mids = Players(s, Midfield);
            if (mids.Count == 0) mids = Outfield(s);
            if (mids.Count == 0) return 0;
            return mids.Average(p => (Eff(p, Attr.Passe) + Eff(p, Attr.Mentalidade)) / 2);
        }

        double AvgMorale(SideState s) => s.OnField.Count == 0 ? 0 : s.OnField.Average(id => s.Team.Find(id).Morale);

        int Missing(SideState s) => s.StartingCount - s.OnField.Count;

        // ---------- Cartões e fadiga ----------

        // Quem marcou no lance pode levar cartão. Parte dos cartões é vermelho direto;
        // segundo amarelo também expulsa. Time no mínimo de jogadores não leva mais cartão.
        void MaybeCard(LanceContext ctx, SideState def)
        {
            if (!Roll(_t.CardChancePerLance + ctx.CardBonus)) return;
            if (def.OnField.Count <= _t.MinPlayersOnField) return;
            var p = ctx.Defender;
            if (!def.OnField.Contains(p.Id)) return;

            bool red = Roll(_t.RedCardShareOfCards);
            if (!red && def.Booked.Add(p.Id))
            {
                _sim.AddLog(ctx.Minute, LogKind.Cartao, def.Side, p.Id, $"{ctx.Minute}' 🟨 Cartão amarelo para {p.Name}.");
                return;
            }
            string why = red ? "Vermelho direto" : "Segundo amarelo";
            _sim.SendOff(def.Side, p, ctx.Minute, why);
        }

        void AddFatigue(SideState s)
        {
            int amount = _t.FatiguePerLance + (s.TacticType == OrderType.Pressionar ? _t.PressExtraFatigue : 0);
            foreach (var id in s.OnField) s.Team.Find(id).AddFatigue(amount);
        }

        // ---------- Escolha de jogadores ----------

        // Sorteia um jogador das posições pedidas, com peso pelo atributo (quem é melhor aparece mais).
        // Sem ninguém dessas posições em campo, vale qualquer jogador de linha.
        Player PickWeighted(SideState s, Position[] positions, Func<Player, int> weight)
        {
            var pool = Players(s, positions);
            if (pool.Count == 0) pool = Outfield(s);
            if (pool.Count == 0) pool = s.OnField.Select(id => s.Team.Find(id)).ToList();
            int total = pool.Sum(p => Math.Max(1, weight(p)));
            int roll = _rng.Next(0, total);
            foreach (var p in pool)
            {
                roll -= Math.Max(1, weight(p));
                if (roll < 0) return p;
            }
            return pool[pool.Count - 1];
        }

        // O goleiro em campo; sem goleiro, o jogador de linha com mais Reflexo vai para o gol.
        Player Keeper(SideState s)
        {
            var gk = Players(s, new[] { Position.GOL }).FirstOrDefault();
            if (gk != null) return gk;
            var field = s.OnField.Select(id => s.Team.Find(id)).ToList();
            return field.OrderByDescending(p => p.GetAttr(Attr.Reflexo)).First();
        }

        // Quem atua nessas posições: vale a vaga em que o jogador está, não a posição de origem.
        List<Player> Players(SideState s, Position[] positions)
            => s.OnField.Where(id => Array.IndexOf(positions, _sim.RoleOf(s.Side, id)) >= 0).Select(id => s.Team.Find(id)).ToList();

        List<Player> Outfield(SideState s)
            => s.OnField.Where(id => _sim.RoleOf(s.Side, id) != Position.GOL).Select(id => s.Team.Find(id)).ToList();

        // Em que posição o jogador atua, seja de que lado for (os ids não se repetem entre os times).
        Position RoleOf(Player p)
        {
            if (_sim.State(Side.Home).Roles.TryGetValue(p.Id, out var role)) return role;
            return _sim.State(Side.Away).Roles.TryGetValue(p.Id, out role) ? role : p.Position;
        }

        // ---------- Utilitários ----------

        bool Roll(double chance) => _rng.NextDouble() < chance;

        double Clamp(double p) => Math.Max(_t.ChanceMin, Math.Min(_t.ChanceMax, p));

        static Side Other(Side s) => s == Side.Home ? Side.Away : Side.Home;
    }
}
