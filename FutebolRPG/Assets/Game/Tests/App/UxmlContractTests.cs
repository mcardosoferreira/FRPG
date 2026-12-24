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
            Tem<Button>(r, "continuar", "carregar-jogo", "novo-jogo");
            Tem<Label>(r, "motivo-continuar", "carreira-time", "carreira-momento", "versao");
        }

        [Test] public void EscolhaTime_TemListaEBotoes()
        {
            var r = Abrir("EscolhaTime");
            Tem<ScrollView>(r, "times");
            Tem<Button>(r, "voltar", "escolher");
        }

        [Test] public void Carreiras_TemSlotsEVoltar()
        {
            var r = Abrir("Carreiras");
            Tem<Label>(r, "titulo", "dica");
            Tem<VisualElement>(r, "slots");
            Tem<Button>(r, "voltar");
        }

        [Test] public void Semana_TemCampoTarefasECampeonato()
        {
            var r = Abrir("Semana");
            Tem<Label>(r, "titulo-escalacao", "escalacao-adversario", "objetivo");
            Tem<Button>(r, "escolher-traco", "tarefa-tecnico", "tarefa-treino", "tarefa-escalacao", "tarefa-eventos");
            Tem<VisualElement>(r, "campo");
            Tem<ScrollView>(r, "classificacao");
        }

        [Test] public void Elenco_TemListaEAtalhoDeTraco()
        {
            var r = Abrir("Elenco");
            Tem<ListView>(r, "lista-elenco");
            Tem<Button>(r, "escolher-traco");
        }

        [Test] public void Jogador_TemFichaCompleta()
        {
            var r = Abrir("Jogador");
            Tem<Label>(r, "nome", "cabecalho", "nivel-xp", "temporada");
            Tem<VisualElement>(r, "barra-xp", "moral", "fadiga", "atributos", "tracos");
            Tem<Button>(r, "voltar", "escolher-traco");
        }

        [Test] public void Tabela_TemLista()
        {
            var r = Abrir("Tabela");
            Tem<ListView>(r, "lista-tabela");
        }

        [Test] public void Evento_TemEventoResultadoEContinuar()
        {
            var r = Abrir("Evento");
            Tem<Label>(r, "titulo", "texto", "jogador", "restantes", "motivo-vazio");
            Tem<VisualElement>(r, "painel-evento", "escolhas", "painel-resultado", "linhas-resultado");
            Tem<Button>(r, "continuar");
        }

        [Test] public void Treino_TemListaVagasEBotoes()
        {
            var r = Abrir("Treino");
            Tem<ScrollView>(r, "lista-treino");
            Tem<Label>(r, "vagas", "motivo", "dica");
            Tem<VisualElement>(r, "barras-vagas");
            Tem<Button>(r, "automatico", "confirmar");
        }

        [Test] public void Tecnico_TemAtributosPontosEOsDoisRamos()
        {
            var r = Abrir("Tecnico");
            Tem<Label>(r, "atributos", "extras", "pontos");
            Tem<VisualElement>(r, "ramo-Motivador", "ramo-Estrategista");
        }

        [Test] public void Escalacao_TemCampoBancoFormacaoEBotoes()
        {
            var r = Abrir("Escalacao");
            Tem<VisualElement>(r, "campo", "banco", "formacoes", "painel-escolha", "lista-escolha", "titulos-elenco");
            Tem<ScrollView>(r, "elenco", "lista-escolha");
            Tem<Label>(r, "titulo-escolha", "titulo-banco", "dica", "avisos", "motivo", "escalacao-adversario");
            Tem<Button>(r, "automatico", "confirmar");
        }

        [Test] public void Partida_TemPlacarRelatoPainelEBotoes()
        {
            var r = Abrir("Partida");
            Tem<Label>(r, "placar", "minuto", "titulo-decisao", "pa", "resultado-ordem");
            Tem<ScrollView>(r, "relato", "lista-sai", "lista-entra");
            Tem<VisualElement>(r, "campo", "painel-decisao", "ordens", "painel-troca");
            Tem<Button>(r, "continuar-decisao", "pular", "rapido", "ver-pos-jogo", "confirmar-troca", "cancelar-troca");
        }

        [Test] public void PosJogo_TemResultadoNotasSubidasETabela()
        {
            var r = Abrir("PosJogo");
            Tem<Label>(r, "placar", "resultado", "posicao");
            Tem<VisualElement>(r, "notas", "subidas", "outros-resultados", "tabela");
            Tem<Button>(r, "continuar");
        }

        [Test] public void EscolhaTraco_TemCartasEBotaoDeSeguir()
        {
            var r = Abrir("EscolhaTraco");
            Tem<Label>(r, "titulo", "jogador", "motivo-vazio");
            Tem<VisualElement>(r, "cartas");
            Tem<Button>(r, "depois");
        }

        [Test] public void FimDeTemporada_TemCampeaoObjetivoHistoriaEBotoes()
        {
            var r = Abrir("FimDeTemporada");
            Tem<Label>(r, "campeao", "posicao", "objetivo", "pendentes");
            Tem<VisualElement>(r, "tabela", "historia");
            Tem<Button>(r, "novo-jogo", "configuracoes", "escolher-traco");
        }
    }
}
