using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Core
{
    public class Team
    {
        public string Id;
        public string Name;
        public int StrengthTier;
        public List<Player> Squad = new List<Player>();
        public string FormationId;
        // Titulares: o id de índice i joga na vaga i da formação.
        public List<string> LineupIds = new List<string>();
        // Banco de reservas: só estes podem entrar durante a partida (até Tuning.BenchSize).
        public List<string> BenchIds = new List<string>();
        public bool IsUserControlled;
        // Jogos em que dois jogadores atuaram juntos. Chave: ver PartnershipKey.
        public Dictionary<string, int> PartnershipGames = new Dictionary<string, int>();

        public Player Find(string id) => Squad.FirstOrDefault(p => p.Id == id);

        // Os dois ids em ordem alfabética unidos por '|', para a chave não depender da ordem.
        public static string PartnershipKey(string idA, string idB)
            => string.CompareOrdinal(idA, idB) <= 0 ? idA + "|" + idB : idB + "|" + idA;
    }
}
