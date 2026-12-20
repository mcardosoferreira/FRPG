using System;
using System.Linq;

namespace Game.Core
{
    // Efeitos dos traços dentro do lance. Cada TraitEffectType é implementado uma vez
    // e o tamanho do efeito vem de TraitDef.Value (traits.json). Todo disparo vai para o relato.
    // Nenhum traço é só "+N em atributo": cada um muda QUANDO ou COMO algo acontece.
    internal static class TraitRules
    {
        public static void Apply(LanceContext ctx, GameData data)
        {
            if (ctx.Stage == LanceStage.Construcao)
            {
                Build(ctx, data, ctx.Attacker, ctx.AttackSide, attacking: true);
                Build(ctx, data, ctx.Defender, ctx.DefendSide, attacking: false);
            }
            else
            {
                Shot(ctx, data);
            }
            SynergyRules.Apply(ctx, data);
        }

        // Construção da jogada: quem conduz (attacking) e quem marca.
        static void Build(LanceContext ctx, GameData data, Player p, Side side, bool attacking)
        {
            var sim = ctx.Sim;
            bool leading = sim.Goals(ctx.AttackSide) > sim.Goals(ctx.DefendSide);
            foreach (var t in TraitsOf(p, data))
            {
                switch (t.Effect)
                {
                    case TraitEffectType.NoLateFatigue:
                        // Só depois do limite de fadiga: cansado, rende como descansado.
                        if (p.Fatigue < data.Tuning.FatigueLateThreshold) break;
                        ctx.BuildUpBonus += attacking ? t.Value : -t.Value;
                        Say(ctx, side, p, t, "🔋", attacking ? "ainda tem fôlego para conduzir a jogada." : "ainda tem fôlego para marcar.");
                        break;
                    case TraitEffectType.AggressionWithCardRisk:
                        if (attacking) break;
                        ctx.BuildUpBonus -= t.Value;
                        ctx.CardBonus += data.Tuning.AggressionCardRiskBonus;
                        Say(ctx, side, p, t, "🔥", "entra firme na marcação, arriscando o cartão.");
                        break;
                    case TraitEffectType.Interception:
                        // Só quando a leitura de jogo do marcador (Mentalidade) supera o Passe de quem conduz.
                        if (attacking || p.GetAttr(Attr.Mentalidade) <= ctx.Attacker.GetAttr(Attr.Passe)) break;
                        ctx.BuildUpBonus -= t.Value;
                        Say(ctx, side, p, t, "✂️", "antecipa o passe.");
                        break;
                    case TraitEffectType.PlaymakerVision:
                        // Só quando o time precisa criar: empatando ou perdendo.
                        if (!attacking || leading) break;
                        ctx.BuildUpBonus += t.Value;
                        Say(ctx, side, p, t, "🎯", "enxerga o passe que abre a defesa.");
                        break;
                    case TraitEffectType.CounterAttack:
                        // Só quando o time está na frente e o rival se lança ao ataque.
                        if (!attacking || !leading) break;
                        ctx.BuildUpBonus += t.Value;
                        Say(ctx, side, p, t, "🏃", "dispara no contra-ataque.");
                        break;
                    case TraitEffectType.FastLearner:
                        // Sem efeito no lance; o bônus de XP é aplicado na progressão. Registra uma vez por jogador e partida.
                        if (sim.Log.Any(l => l.TraitId == t.Id && l.PlayerId == p.Id)) break;
                        Say(ctx, side, p, t, "📚", "aprende com o duelo.");
                        break;
                }
            }
        }

        // Finalização: chutador, goleiro e (em bola aérea) o marcador.
        static void Shot(LanceContext ctx, GameData data)
        {
            var sim = ctx.Sim;
            bool losing = sim.Goals(ctx.AttackSide) < sim.Goals(ctx.DefendSide);
            bool closeShot = ctx.IsPenalty || ctx.Shooter.Position == Position.ATA;

            foreach (var t in TraitsOf(ctx.Shooter, data))
            {
                switch (t.Effect)
                {
                    case TraitEffectType.PenaltyAccuracy:
                        if (!ctx.IsPenalty) break;
                        ctx.GoalBonus += t.Value;
                        Say(ctx, ctx.AttackSide, ctx.Shooter, t, "⚡", "bate com frieza, sem nervosismo.");
                        break;
                    case TraitEffectType.ClutchWhenLosing:
                        if (!losing) break;
                        ctx.GoalBonus += t.Value;
                        Say(ctx, ctx.AttackSide, ctx.Shooter, t, "💪", "chuta com garra, precisando do gol.");
                        break;
                    case TraitEffectType.LongShot:
                        // Só no chute de longe: nem pênalti nem bola aérea.
                        if (ctx.IsPenalty || ctx.IsAerial) break;
                        ctx.GoalBonus += t.Value;
                        Say(ctx, ctx.AttackSide, ctx.Shooter, t, "🚀", "arrisca de fora da área.");
                        break;
                    case TraitEffectType.AerialDuel:
                        if (!ctx.IsAerial) break;
                        ctx.GoalBonus += t.Value;
                        Say(ctx, ctx.AttackSide, ctx.Shooter, t, "🦅", "sobe mais que a defesa na bola aérea.");
                        break;
                    case TraitEffectType.NoLateFatigue:
                        if (ctx.Shooter.Fatigue < data.Tuning.FatigueLateThreshold) break;
                        ctx.GoalBonus += t.Value;
                        Say(ctx, ctx.AttackSide, ctx.Shooter, t, "🔋", "chega inteiro à finalização, apesar do cansaço.");
                        break;
                }
            }

            foreach (var t in TraitsOf(ctx.Keeper, data))
            {
                switch (t.Effect)
                {
                    case TraitEffectType.SaveReflex:
                        // Só em pênalti ou chute de dentro da área.
                        if (!closeShot) break;
                        ctx.GoalBonus -= t.Value;
                        Say(ctx, ctx.DefendSide, ctx.Keeper, t, "🐱", "se estica todo no reflexo.");
                        break;
                    case TraitEffectType.NoLateFatigue:
                        if (ctx.Keeper.Fatigue < data.Tuning.FatigueLateThreshold) break;
                        ctx.GoalBonus -= t.Value;
                        Say(ctx, ctx.DefendSide, ctx.Keeper, t, "🔋", "segue firme no gol, mesmo cansado.");
                        break;
                }
            }

            // Na bola aérea, o marcador com Dono do ar disputa o lance.
            if (ctx.IsAerial)
                foreach (var t in TraitsOf(ctx.Defender, data))
                    if (t.Effect == TraitEffectType.AerialDuel)
                    {
                        ctx.GoalBonus -= t.Value;
                        Say(ctx, ctx.DefendSide, ctx.Defender, t, "🦅", "vai ao alto e atrapalha a cabeçada.");
                    }
        }

        // Líder: quando o time sofre gol, a perda de moral é reduzida. Devolve a perda final.
        public static int MoraleLossOnConcede(MatchSimulation sim, Side conceding, int baseLoss, GameData data)
        {
            var s = sim.State(conceding);
            foreach (var id in s.OnField)
            {
                var p = s.Team.Find(id);
                foreach (var t in TraitsOf(p, data))
                    if (t.Effect == TraitEffectType.TeamMoraleShield)
                    {
                        sim.LogTrait(conceding, p.Id, t.Id, $"{sim.Minute}' 🛡️ {p.Name} ({t.Name}) levanta o time depois do gol sofrido.");
                        return (int)Math.Round(baseLoss * (1 - t.Value));
                    }
            }
            return baseLoss;
        }

        // Traços do jogador na ordem em que ele os tem (ordem fixa, nada de sorteio).
        static System.Collections.Generic.IEnumerable<TraitDef> TraitsOf(Player p, GameData data)
        {
            if (p == null) yield break;
            foreach (var id in p.TraitIds)
                if (data.Traits.TryGetValue(id, out var t)) yield return t;
        }

        static void Say(LanceContext ctx, Side side, Player p, TraitDef t, string icon, string what)
            => ctx.Sim.LogTrait(side, p.Id, t.Id, $"{ctx.Minute}' {icon} {p.Name} ({t.Name}) {what}");
    }
}
