using System.Collections.Generic;

namespace Game.Core
{
    // Quem escolhe um traço de uma oferta. options = só as opções ainda válidas para o jogador.
    // Devolve um dos ids de options.
    public interface ITraitChooser
    {
        string Choose(Player p, IReadOnlyList<string> options);
    }
}
