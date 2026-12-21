using NUnit.Framework;
using UnityEditor;
using UnityEngine.UIElements;

namespace Game.App.Tests
{
    // Contrato entre cada UXML e o script da tela: os nomes abaixo são os que o script procura
    // com Q<...>("nome"). Se alguém renomear um elemento no UXML, este teste avisa antes do jogo quebrar.
    public class UxmlContractTests
    {
        const string Pasta = "Assets/Game/UI/Screens/";

        static VisualElement Abrir(string tela)
        {
            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(Pasta + tela + ".uxml");
            Assert.IsNotNull(uxml, "UXML não encontrado: " + tela);
            return uxml.CloneTree();
        }

        static void Tem<T>(VisualElement raiz, params string[] nomes) where T : VisualElement
        {
            foreach (var nome in nomes)
                Assert.IsNotNull(raiz.Q<T>(nome), $"falta o elemento {typeof(T).Name} \"{nome}\"");
        }

        [Test] public void Inicio_TemBotoesEMensagens()
        {
            var r = Abrir("Inicio");
            Tem<Button>(r, "nova-temporada", "continuar");
            Tem<Label>(r, "motivo-continuar", "erro-save");
        }

        [Test] public void Semana_TemResumoBotoesEMotivo()
        {
            var r = Abrir("Semana");
            Tem<Label>(r, "rodada", "adversario", "posicao", "objetivo", "escalacao-adversario", "ofertas-traco", "motivo-bloqueio");
            Tem<Button>(r, "eventos", "treino", "escalacao", "elenco", "tecnico", "tabela", "menu", "jogar");
        }

        [Test] public void Elenco_TemListaEVoltar()
        {
            var r = Abrir("Elenco");
            Tem<ListView>(r, "lista-elenco");
            Tem<Button>(r, "voltar");
        }

        [Test] public void Jogador_TemFichaCompleta()
        {
            var r = Abrir("Jogador");
            Tem<Label>(r, "nome", "cabecalho", "nivel-xp", "temporada");
            Tem<VisualElement>(r, "barra-xp", "moral", "fadiga", "atributos", "tracos");
            Tem<Button>(r, "voltar");
        }

        [Test] public void Tabela_TemListaEVoltar()
        {
            var r = Abrir("Tabela");
            Tem<ListView>(r, "lista-tabela");
            Tem<Button>(r, "voltar");
        }
    }
}
