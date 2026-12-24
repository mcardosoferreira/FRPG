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
    // (com uma pilha para o Esc/Voltar), salva quando o jogador pede e mostra avisos.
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

        // Slot da carreira aberta (-1 = nenhuma).
        public int Slot { get; private set; } = -1;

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

        SaveSlots slots;
        // A carreira como está no arquivo (null = ainda não foi salva).
        string savedJson;
        // O arquivo do slot não abre: ao salvar por cima, ele é guardado à parte.
        bool slotIsBroken;
        // O jogador já respondeu que quer fechar o jogo.
        bool quitAllowed;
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

            menu = new TopMenu(id => GoTo(id), PlayMatch, OpenSettings);
            UiKit.SetShown(menu, false);
            app.Add(menu);
            app.RegisterCallback<GeometryChangedEvent>(e => app.EnableInClassList("app--baixa", e.newRect.height < LowWindowHeight));
            screenHost = new VisualElement();
            screenHost.AddToClassList("tela-host");
            app.Add(screenHost);
            toastHost = new VisualElement();
            toastHost.AddToClassList("avisos");
            app.Add(toastHost);

            slots = new SaveSlots(SaveDirectoryOverride ?? Application.persistentDataPath);
            // Não conseguir levar o save antigo para o slot 1 não impede de jogar: o arquivo fica onde está.
            try
            {
                slots.ImportOldSave();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao levar o save antigo para o slot 1: " + e);
                Toast(ScreenTexts.SlotsFailed(e.Message), true);
            }
            quitAllowed = false;
            Application.wantsToQuit += OnWantsToQuit;
            Show(ScreenId.Inicio);
        }

        void OnDisable() => Application.wantsToQuit -= OnWantsToQuit;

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
            if (id == ScreenId.Inicio) CloseCareer();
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
                case ScreenId.EscolhaTime: return new EscolhaTimeScreen();
                case ScreenId.Carreiras: return new CarreirasScreen();
                default: return null;
            }
        }

        // ---- Carreira ----

        // O que há em cada slot agora, lido do disco, e qual foi usado por último (-1 = nenhum).
        public IReadOnlyList<SlotViewModel> ReadSlots(out int mostRecent)
        {
            var all = slots.ReadAll(Data);
            mostRecent = slots.MostRecent(all);
            return all.Select(s => SlotViewModel.From(s.Slot, s.Session, s.Error)).ToList();
        }

        // Começa uma carreira com o time escolhido. Nada é gravado até o jogador salvar:
        // a carreira que estava no slot continua no disco até lá.
        // A semente vem do relógio aqui, na camada Unity; o Core só recebe o número.
        public void NewGame(string teamName, int slot) => StartCareer((ulong)DateTime.UtcNow.Ticks, teamName, slot);

        // Só para testes: uma carreira no slot 1, com o time sorteado (e uma semente fixa, se vier).
        internal void NewSeason() => NewSeason((ulong)DateTime.UtcNow.Ticks);
        internal void NewSeason(ulong seed) => StartCareer(seed, null, 0);

        void StartCareer(ulong seed, string teamName, int slot)
        {
            GameSession created;
            try
            {
                created = GameSession.NewSeason(Data, seed, teamName);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao criar a temporada: " + e);
                Toast(ScreenTexts.NewSeasonFailed(e.Message), true);
                return;
            }
            var store = slots[slot];
            slotIsBroken = store.HasSave && store.TryLoad(Data).Error != null;
            Session = created;
            Slot = slot;
            savedJson = null;
            Show(ScreenId.Semana);
        }

        // Abre a carreira de um slot, na tela certa para o momento dela.
        public void LoadGame(int slot)
        {
            var r = slots[slot].TryLoad(Data);
            if (r.Session == null)
            {
                Toast(r.Error, true);
                RefreshCurrent();
                return;
            }
            slots[slot].MarkUsed();
            Session = r.Session;
            Slot = slot;
            slotIsBroken = false;
            // Não o texto do arquivo: um save de versão anterior muda ao ser regravado, sem o jogador ter feito nada.
            savedJson = Session.Save();
            Continue();
        }

        public void DeleteSave(int slot)
        {
            try
            {
                slots[slot].Delete();
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao apagar a carreira: " + e);
                Toast(ScreenTexts.DeleteFailed(e.Message), true);
            }
            RefreshCurrent();
        }

        void CloseCareer()
        {
            Session = null;
            Slot = -1;
            savedJson = null;
            slotIsBroken = false;
        }

        // Há progresso que se perde ao fechar a carreira? No meio da partida sempre há.
        public bool HasUnsavedProgress
            => Session != null && (Session.State.Phase == WeekPhase.Partida || Session.Save() != savedJson);

        // Grava a carreira no slot dela. O jogo só grava aqui, quando o jogador pede.
        // Na partida o Core recusa salvar. Devolve false se não gravou (a falha já virou aviso).
        public bool Save()
        {
            if (Session == null || Session.State.Phase == WeekPhase.Partida) return false;
            try
            {
                if (slotIsBroken)
                {
                    slots[Slot].SetAsideBroken();
                    slotIsBroken = false;
                }
                string json = Session.Save();
                slots[Slot].Write(json);
                slots[Slot].MarkUsed();
                savedJson = json;
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao salvar: " + e);
                Toast(ScreenTexts.SaveFailed(e.Message), true);
                return false;
            }
        }

        // A janela "Configurações".
        public void OpenSettings()
        {
            Dialog(ScreenTexts.Settings, null, true,
                new DialogButton("salvar", ScreenTexts.SaveGame, SaveAndTell, true),
                new DialogButton("voltar-inicio", ScreenTexts.BackToStart, () => LeaveCareer(() => Show(ScreenId.Inicio))),
                new DialogButton("fechar", ScreenTexts.Close));
        }

        void SaveAndTell()
        {
            bool draft = CurrentScreen is IHasDraft d && d.HasUnsavedChanges;
            if (Save()) Toast(draft ? ScreenTexts.SavedWithoutDraft : ScreenTexts.Saved);
        }

        // Sai da carreira. Pergunta pelo rascunho da tela e depois pelo progresso não salvo.
        public void LeaveCareer(Action leave)
        {
            LeaveScreen(() =>
            {
                if (HasUnsavedProgress) AskToSave(leave);
                else leave();
            });
        }

        void AskToSave(Action leave)
        {
            Dialog(null, ScreenTexts.UnsavedLeave, false,
                new DialogButton("salvar-e-sair", ScreenTexts.SaveAndLeave, () => { if (Save()) leave(); }, true),
                new DialogButton("sair-sem-salvar", ScreenTexts.LeaveWithoutSaving, leave),
                new DialogButton("cancelar", ScreenTexts.Cancel));
        }

        // Fechar a janela do jogo com progresso não salvo pergunta antes. Devolver false segura o fechamento.
        internal bool OnWantsToQuit()
        {
            if (quitAllowed || !HasUnsavedProgress) return true;
            Action quit = () =>
            {
                quitAllowed = true;
                Application.Quit();
            };
            if (Session.State.Phase == WeekPhase.Partida)
                Confirm(ScreenTexts.UnsavedQuitInMatch, quit, ScreenTexts.LeaveWithoutSaving);
            else AskToSave(quit);
            return false;
        }

        // Desfaz uma partida que deu erro: a sessão volta a ser a da semana logo antes dela
        // (weekSnapshot = Session.Save() feito antes de começar). Não troca de tela nem grava.
        // Se nem isso der certo, a carreira fecha, e o jogador volta ao último jogo salvo pela tela inicial.
        public void RestoreWeekBeforeMatch(string weekSnapshot)
        {
            try
            {
                Session = GameSession.Load(Data, weekSnapshot);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Falha ao desfazer a partida: " + e);
                CloseCareer();
            }
        }

        // Mostra a tela certa para o momento da carreira aberta (sem carreira: a tela inicial).
        public void Continue() => Show(AppFlow.OnOpen(Session));

        // Roda uma mudança na sessão. Se der erro, mostra o aviso e o jogo continua. Depois atualiza a tela atual.
        public void Act(Action change)
        {
            try
            {
                change();
            }
            catch (Exception e)
            {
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
            RefreshCurrent();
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
            => Dialog(null, message, false,
                new DialogButton("confirmar", confirmText, onConfirm, true),
                new DialogButton("cancelar", cancelText));

        class DialogButton
        {
            public readonly string Name, Text;
            public readonly Action OnClick; // null: só fecha a janela
            public readonly bool Primary;
            public DialogButton(string name, string text, Action onClick = null, bool primary = false)
            {
                Name = name;
                Text = text;
                OnClick = onClick;
                Primary = primary;
            }
        }

        // Uma janela por vez, por cima de tudo. Qualquer botão fecha a janela antes de agir; o Esc só fecha.
        void Dialog(string title, string message, bool vertical, params DialogButton[] buttons)
        {
            CloseConfirmation();
            confirmation = new VisualElement();
            confirmation.AddToClassList("modal-fundo");

            var box = new VisualElement();
            box.AddToClassList("painel");
            box.AddToClassList("modal");
            if (title != null) box.Add(UiKit.NewLabel(title, "titulo-painel"));
            if (message != null) box.Add(UiKit.NewLabel(message, "texto"));

            var row = new VisualElement();
            row.AddToClassList(vertical ? "coluna-botoes" : "linha-botoes");
            foreach (var b in buttons)
            {
                var button = new Button { name = b.Name, text = b.Text };
                button.AddToClassList("botao");
                if (b.Primary) button.AddToClassList("botao--primario");
                UiKit.OnClick(button, () =>
                {
                    CloseConfirmation();
                    b.OnClick?.Invoke();
                });
                row.Add(button);
            }
            box.Add(row);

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
