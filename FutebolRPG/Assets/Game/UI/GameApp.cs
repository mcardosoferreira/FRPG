using System;
using System.Collections.Generic;
using System.Linq;
using Game.Core;
using Game.Presentation;
using Game.Unity;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.UI
{
    // Ponto de entrada do jogo na cena Main. Carrega os dados, guarda a sessão, troca de tela
    // (com uma pilha para o Esc/Voltar), salva depois de cada mudança e mostra avisos.
    // Nunca fecha o jogo por causa de um erro: o erro vira um aviso na tela.
    [RequireComponent(typeof(UIDocument))]
    public class GameApp : MonoBehaviour
    {
        // Liga cada tela ao seu UXML. Preenchido pelo ProjectSetupCli (não editar à mão):
        // ele procura Assets/Game/UI/Screens/<ScreenId>.uxml.
        [Serializable]
        public class ScreenUxml
        {
            public ScreenId Id;
            public VisualTreeAsset Uxml;
        }

        [SerializeField] List<ScreenUxml> screens = new List<ScreenUxml>();

        // Só para testes: troca a pasta do save (no jogo é Application.persistentDataPath).
        // É estático para o teste poder definir antes de carregar a cena; o teste volta para null no fim.
        internal static string SaveDirectoryOverride;

        public GameSession Session { get; private set; }
        public GameData Data { get; private set; }
        public UiSettings Ui { get; private set; }

        // Mensagem do save que não abriu (null se abriu ou se não há save). A tela inicial mostra.
        public string LoadError { get; private set; }

        // Tela que está na frente e o elemento raiz da interface (os testes consultam os dois).
        public ScreenId Current => stack.Count > 0 ? stack[stack.Count - 1].Id : ScreenId.Inicio;
        public VisualElement Root { get; private set; }

        struct Entry
        {
            public ScreenId Id;
            public object Arg;
        }

        // Caminho de volta: a última entrada é a tela atual.
        readonly List<Entry> stack = new List<Entry>();
        // Telas já montadas (cada uma é montada uma vez e reaproveitada).
        readonly Dictionary<ScreenId, (IScreen screen, VisualElement element)> built =
            new Dictionary<ScreenId, (IScreen, VisualElement)>();

        SaveStore store;
        VisualElement screenHost, toastHost, confirmation;
        TopMenu menu;
        // Altura (na escala da interface) abaixo da qual o menu do topo fica mais baixo.
        const float LowWindowHeight = 1000f;

        // O UIDocument monta o rootVisualElement no OnEnable dele, que roda antes deste.
        void OnEnable()
        {
            Root = GetComponent<UIDocument>().rootVisualElement;
            Root.Clear();
            stack.Clear();
            built.Clear();

            var app = new VisualElement();
            app.AddToClassList("app");
            Root.Add(app);

            try
            {
                Data = GameDataProvider.Load();
                Ui = UiSettings.Load();
            }
            catch (Exception e)
            {
                // Sem dados não há jogo: a mensagem (em pt-BR, citando o arquivo) vai para a tela.
                Debug.LogError("Falha ao carregar os dados do jogo: " + e);
                var erro = new Label(e.Message);
                erro.AddToClassList("erro");
                app.Add(erro);
                return;
            }

            menu = new TopMenu(id => GoTo(id), PlayMatch);
            UiKit.SetShown(menu, false);
            app.Add(menu);
            app.RegisterCallback<GeometryChangedEvent>(e => app.EnableInClassList("app--baixa", e.newRect.height < LowWindowHeight));
            screenHost = new VisualElement();
            screenHost.AddToClassList("tela-host");
            app.Add(screenHost);
            toastHost = new VisualElement();
            toastHost.AddToClassList("avisos");
            app.Add(toastHost);

            // Abrir o save não pode deixar a interface pela metade: qualquer falha aqui
            // vira a mensagem de erro da tela inicial.
            try
            {
                store = new SaveStore(SaveDirectoryOverride ?? Application.persistentDataPath);
                LoadSave();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao abrir o save: " + e);
                Session = null;
                LoadError = ScreenTexts.SaveOpenFailed(e.Message);
            }
            Show(ScreenId.Inicio);
        }

        // Abre o save, se houver. Save ruim não é erro fatal: vira LoadError para a tela inicial.
        void LoadSave()
        {
            Session = null;
            LoadError = null;
            if (!store.HasSave) return;
            var result = store.TryLoad(Data);
            Session = result.Session;
            LoadError = result.Error;
        }

        // Esc volta à tela anterior; com a confirmação aberta, Esc é "Cancelar".
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) Escape();
        }

        // O Esc: a decisão é do AppFlow (confirmação, depois subpainel, depois voltar).
        public void Escape()
        {
            var sub = CurrentScreen as IHasSubPanel;
            switch (AppFlow.OnEscape(Current, confirmation != null, sub != null && sub.SubPanelOpen))
            {
                case EscapeAction.CloseConfirmation: CloseConfirmation(); break;
                case EscapeAction.CloseSubPanel: sub.CloseSubPanel(); break;
                case EscapeAction.Back: Back(); break;
            }
        }

        IScreen CurrentScreen
            => stack.Count > 0 && built.TryGetValue(stack[stack.Count - 1].Id, out var pair) ? pair.screen : null;

        // ---- Navegação ----

        // Abre uma tela. Telas raiz (início, semana, fim) zeram o caminho de volta.
        // A pilha só muda se a tela montou e atualizou sem erro; senão fica a tela de antes e um aviso.
        public void Show(ScreenId id, object arg = null)
        {
            if (!HasScreen(id))
            {
                Toast(ScreenTexts.ScreenNotReady);
                return;
            }
            if (!TryBuild(id, out var screen, out var element) || !Display(screen, element, arg))
            {
                RedisplayTop();
                return;
            }
            if (AppFlow.IsRoot(id)) stack.Clear();
            stack.Add(new Entry { Id = id, Arg = arg });
            RefreshMenu();
        }

        // Menu do topo: abre a tela no lugar da atual (o Esc então volta à semana).
        // Com mudanças não confirmadas na tela atual, pergunta antes.
        public void GoTo(ScreenId id, object arg = null)
        {
            if (id == Current) return;
            LeaveScreen(() =>
            {
                Show(id, arg);
                if (Current == id && stack.Count > 2) stack.RemoveRange(1, stack.Count - 2);
            });
        }

        // "Jogar partida": um pedido novo a cada clique.
        void PlayMatch() => GoTo(ScreenId.Partida, new NewMatchRequest());

        void LeaveScreen(Action leave)
        {
            if (CurrentScreen is IHasDraft draft && draft.HasUnsavedChanges)
                Confirm(ScreenTexts.LeaveDraft, leave, ScreenTexts.LeaveDraftConfirm, ScreenTexts.LeaveDraftCancel);
            else leave();
        }

        // O menu aparece nas telas da semana; na partida, no pós-jogo, no início e no fim, não.
        void RefreshMenu()
        {
            bool shown = Session != null && AppFlow.ShowsMenu(stack.Select(e => e.Id).ToList());
            UiKit.SetShown(menu, shown);
            if (!shown) return;
            try
            {
                menu.Refresh(Session, Current);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao atualizar o menu: " + e);
                Toast(ScreenTexts.ScreenFailed(e.Message), true);
            }
        }

        // Volta uma tela. Numa tela raiz (como o hub) não faz nada; na partida também não
        // (ela só termina pelo "Ver pós-jogo"). Com mudanças não confirmadas, pergunta antes.
        public void Back()
        {
            if (stack.Count <= 1 || !AppFlow.CanGoBack(Current)) return;
            LeaveScreen(() =>
            {
                stack.RemoveAt(stack.Count - 1);
                RedisplayTop();
                RefreshMenu();
            });
        }

        // Mostra de novo a tela do topo da pilha (já montada antes).
        void RedisplayTop()
        {
            if (stack.Count == 0) return;
            var top = stack[stack.Count - 1];
            if (built.TryGetValue(top.Id, out var pair)) Display(pair.screen, pair.element, top.Arg);
        }

        // Troca a tela visível e atualiza. Devolve false se o Refresh falhou (o aviso já foi mostrado).
        bool Display(IScreen screen, VisualElement element, object arg)
        {
            screenHost.Clear();
            screenHost.Add(element);
            return RefreshScreen(screen, arg);
        }

        // Refresh também pode lançar (ex.: um view model com um caso não previsto): vira aviso.
        bool RefreshScreen(IScreen screen, object arg)
        {
            try
            {
                screen.Refresh(this, arg);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao atualizar a tela " + screen.Id + ": " + e);
                Toast(ScreenTexts.ScreenFailed(e.Message), true);
                return false;
            }
        }

        // A tela existe nesta versão: tem script e UXML.
        bool HasScreen(ScreenId id)
            => built.ContainsKey(id) || (CreateScreen(id) != null && screens.Any(s => s.Id == id && s.Uxml != null));

        // Monta a tela na primeira vez (depois reaproveita). Falha ao montar vira aviso.
        bool TryBuild(ScreenId id, out IScreen screen, out VisualElement element)
        {
            if (built.TryGetValue(id, out var pair))
            {
                screen = pair.screen;
                element = pair.element;
                return true;
            }
            screen = null;
            element = null;
            try
            {
                var created = CreateScreen(id);
                var uxml = screens.First(s => s.Id == id).Uxml;
                var root = created.Build(uxml);
                root.style.flexGrow = 1;
                built[id] = (created, root);
                screen = created;
                element = root;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao montar a tela " + id + ": " + e);
                Toast(ScreenTexts.ScreenFailed(e.Message), true);
                return false;
            }
        }

        // Só para testes: troca o script de uma tela (ex.: uma tela que falha ao montar).
        // Devolver null usa o script normal. O teste volta para null no fim.
        internal static Func<ScreenId, IScreen> ScreenFactoryOverride;

        // As telas do jogo.
        static IScreen CreateScreen(ScreenId id)
        {
            var custom = ScreenFactoryOverride?.Invoke(id);
            if (custom != null) return custom;
            switch (id)
            {
                case ScreenId.Inicio: return new InicioScreen();
                case ScreenId.Semana: return new SemanaScreen();
                case ScreenId.Elenco: return new ElencoScreen();
                case ScreenId.Jogador: return new JogadorScreen();
                case ScreenId.Tabela: return new TabelaScreen();
                case ScreenId.Evento: return new EventoScreen();
                case ScreenId.Treino: return new TreinoScreen();
                case ScreenId.Tecnico: return new TecnicoScreen();
                case ScreenId.Escalacao: return new EscalacaoScreen();
                case ScreenId.Partida: return new PartidaScreen();
                case ScreenId.PosJogo: return new PosJogoScreen();
                case ScreenId.EscolhaTraco: return new EscolhaTracoScreen();
                case ScreenId.FimDeTemporada: return new FimDeTemporadaScreen();
                default: return null;
            }
        }

        // ---- Temporada ----

        // Começa uma temporada nova, salva e abre o hub. Um save ruim é guardado à parte antes.
        // A semente vem do relógio aqui, na camada Unity; o Core só recebe o número.
        public void NewSeason() => NewSeason((ulong)DateTime.UtcNow.Ticks);

        // Só para testes: a mesma temporada nova, com uma semente fixa (sempre a mesma temporada).
        internal void NewSeason(ulong seed)
        {
            if (LoadError != null) SetAsideBrokenSave();
            try
            {
                Session = GameSession.NewSeason(Data, seed);
                LoadError = null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao criar a temporada: " + e);
                Toast(ScreenTexts.NewSeasonFailed(e.Message), true);
                return;
            }
            SaveNow();
            Show(ScreenId.Semana);
        }

        // Se não der para guardar o save ruim à parte, avisa e segue: a próxima gravação o
        // transforma em temporada.json.bak (o SaveStore não apaga a versão anterior).
        void SetAsideBrokenSave()
        {
            try
            {
                store?.SetAsideBroken();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao guardar o save ruim: " + e);
                Toast(ScreenTexts.SetAsideFailed(e.Message), true);
            }
        }

        // Desfaz uma partida que deu erro: a sessão volta a ser a da semana logo antes dela
        // (weekSnapshot = Session.Save() feito antes de começar), como se o jogo tivesse fechado
        // no meio da partida. Salva de novo para o arquivo ficar igual. Não troca de tela.
        // Se nem isso der certo, recarrega o save do disco (que nunca é gravado durante a partida).
        public void RestoreWeekBeforeMatch(string weekSnapshot)
        {
            try
            {
                Session = GameSession.Load(Data, weekSnapshot);
                LoadError = null;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao desfazer a partida; recarregando o save: " + e);
                try { LoadSave(); }
                catch (Exception e2)
                {
                    Debug.LogWarning("Falha ao recarregar o save: " + e2);
                    Session = null;
                    LoadError = ScreenTexts.SaveOpenFailed(e2.Message);
                }
            }
            SaveNow();
        }

        // Volta para a temporada salva, na tela certa para o momento dela (sem sessão: a tela inicial).
        public void Continue()
        {
            if (Session == null)
            {
                Show(ScreenId.Inicio);
                return;
            }
            Show(AppFlow.OnOpen(Session));
        }

        // Roda uma mudança na sessão. Se der erro, mostra o aviso e o jogo continua.
        // Depois salva (fora da partida) e atualiza a tela atual.
        public void Act(Action change)
        {
            bool deu = true;
            try
            {
                change();
            }
            catch (Exception e)
            {
                deu = false;
                if (e is InvalidOperationException || e is ArgumentException)
                {
                    // Recusa do Core: a mensagem já é para o jogador.
                    Debug.LogWarning("Ação recusada: " + e);
                    Toast(e.Message, true);
                }
                else
                {
                    Debug.LogException(e);
                    Toast(ScreenTexts.ActionFailed, true);
                }
            }
            if (deu) SaveNow(); // mudança que lançou pode ter ficado pela metade: não grava
            RefreshCurrent();
        }

        // Regra do save: grava em toda fase menos a Partida. Na Semana, para guardar cada ação;
        // no FimDeTemporada, para o "Continuar" abrir o fim da temporada. Na Partida o Core
        // recusa salvar (a partida recomeça do zero se o jogo fechar). Falha ao gravar vira aviso.
        void SaveNow()
        {
            if (Session == null || Session.State.Phase == WeekPhase.Partida) return;
            try
            {
                store.Write(Session.Save());
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao salvar: " + e);
                Toast(ScreenTexts.SaveFailed(e.Message), true);
            }
        }

        void RefreshCurrent()
        {
            if (stack.Count == 0) return;
            var top = stack[stack.Count - 1];
            if (built.TryGetValue(top.Id, out var pair)) RefreshScreen(pair.screen, top.Arg);
            RefreshMenu();
        }

        // ---- Avisos e confirmação ----

        // Mostra um aviso no canto da tela por UiSettings.ToastSeconds.
        // Erros em cor de tensão; subida de nível (isLevelUp) em âmbar.
        public void Toast(string message, bool isError = false, bool isLevelUp = false)
        {
            if (toastHost == null || Ui == null) return;
            var label = new Label(message);
            label.AddToClassList("aviso");
            if (isError) label.AddToClassList("aviso--erro");
            if (isLevelUp) label.AddToClassList("aviso--traco");
            toastHost.Add(label);
            label.schedule.Execute(() => label.RemoveFromHierarchy()).ExecuteLater((long)(Ui.ToastSeconds * 1000));
        }

        // Janela simples com "Confirmar" e "Cancelar" (ou outros textos). Confirmar fecha a janela e roda onConfirm.
        public void Confirm(string message, Action onConfirm,
                            string confirmText = ScreenTexts.Confirm, string cancelText = ScreenTexts.Cancel)
        {
            CloseConfirmation();
            confirmation = new VisualElement();
            confirmation.AddToClassList("modal-fundo");

            var box = new VisualElement();
            box.AddToClassList("painel");
            box.AddToClassList("modal");
            box.Add(Game.UI.UiKit.NewLabel(message, "texto"));

            var buttons = new VisualElement();
            buttons.AddToClassList("linha-botoes");
            var confirm = new Button { name = "confirmar", text = confirmText };
            confirm.AddToClassList("botao");
            confirm.AddToClassList("botao--primario");
            var cancel = new Button { name = "cancelar", text = cancelText };
            cancel.AddToClassList("botao");
            Game.UI.UiKit.OnClick(confirm, () =>
            {
                CloseConfirmation();
                onConfirm();
            });
            Game.UI.UiKit.OnClick(cancel, CloseConfirmation);
            buttons.Add(confirm);
            buttons.Add(cancel);
            box.Add(buttons);

            confirmation.Add(box);
            Root.Q(className: "app").Add(confirmation);
        }

        void CloseConfirmation()
        {
            confirmation?.RemoveFromHierarchy();
            confirmation = null;
        }
    }
}
