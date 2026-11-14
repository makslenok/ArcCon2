using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Хранит прогресс расследования по слотам и показывает найденные улики в сюжете и телефоне.</summary>
public sealed class InvestigationJournal : MonoBehaviour
{
    public const string ObjectiveKey = "investigation_objective";
    private const string CluePrefix = "journal_unlocked_";
    private static readonly string[] ClueIds =
    {
        "strange_phone", "journal_clue_1", "alice_link", "missing_father", "ivan_help", "tower_warning"
    };
    private static readonly string[] ObjectiveIds = { "scan_notes", "meet_alice", "investigate_father", "find_album" };
    private static InvestigationJournal _instance;
    public static bool IsOpen => _instance != null && _instance.gameObject.activeInHierarchy;
    public static event Action<bool> OpenStateChanged;

    private GameOverlayUI _panel;
    private int _openedSlot;

    public static bool IsDiscovered(string id)
    {
        return IsKnownClue(id) && GameSaveSystem.GetScopedInt(CluePrefix + id) == 1;
    }

    public static void DiscoverClue(string id)
    {
        if (!IsKnownClue(id) || IsDiscovered(id)) return;
        GameSaveSystem.SetScopedInt(CluePrefix + id, 1);
        if (IsOpen) _instance.Rebuild();
    }

    public static void SetObjective(string id)
    {
        int next = Array.IndexOf(ObjectiveIds, id);
        int current = Array.IndexOf(ObjectiveIds, GameSaveSystem.GetScopedString(ObjectiveKey));
        if (next < 0 || next <= current) return;
        GameSaveSystem.SetScopedString(ObjectiveKey, id);
        if (IsOpen) _instance.Rebuild();
    }

    public static void Open(Transform canvasOrParent)
    {
        if (IsOpen)
        {
            _instance.Rebuild();
            return;
        }
        GameOverlayUI panel = GameOverlayUI.CreatePanel(canvasOrParent, "InvestigationJournal", Title(), Close);
        panel.GetComponent<Canvas>().sortingOrder = 12010;
        _instance = panel.gameObject.AddComponent<InvestigationJournal>();
        _instance._panel = panel;
        _instance._openedSlot = GameSaveSystem.GetActiveSaveSlot();
        GameLocalization.LanguageChanged += _instance.Rebuild;
        SceneManager.activeSceneChanged += _instance.HandleSceneChanged;
        _instance.Rebuild();
        OpenStateChanged?.Invoke(true);
    }

    public static void Close()
    {
        if (_instance == null) return;
        InvestigationJournal journal = _instance;
        _instance = null;
        if (journal._panel != null) journal._panel.Dispose();
        else Destroy(journal.gameObject);
        OpenStateChanged?.Invoke(false);
    }

    private void Update()
    {
        if (_openedSlot != GameSaveSystem.GetActiveSaveSlot()) Rebuild();
#if ENABLE_INPUT_SYSTEM
        if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame) Close();
#elif ENABLE_LEGACY_INPUT_MANAGER
        if (Input.GetKeyDown(KeyCode.Escape)) Close();
#endif
    }

    private void Rebuild()
    {
        if (_panel == null) return;
        _openedSlot = GameSaveSystem.GetActiveSaveSlot();
        _panel.SetTitle(Title());
        _panel.ClearContent();
        _panel.AddCard(L("Текущая задача", "Current objective", "Aktuelle Aufgabe"), ObjectiveText());

        int unlocked = 0;
        foreach (string id in ClueIds) if (IsDiscovered(id)) unlocked++;
        _panel.AddParagraph(L("Найденные улики", "Discovered clues", "Entdeckte Hinweise") + " · " + unlocked, true);
        if (unlocked > 2)
        {
            _panel.AddParagraph(L("Прокрутите список, чтобы прочитать все записи.", "Scroll to read all entries.", "Scrollt, um alle Einträge zu lesen."));
        }
        if (unlocked == 0)
        {
            _panel.AddParagraph(L(
                "Здесь появятся сведения из разговоров и мини-игр. Журнал хранит только то, что Марк уже узнал.",
                "Facts from conversations and puzzles will appear here. The journal records only what Mark has learned.",
                "Hier erscheinen Informationen aus Gesprächen und Rätseln. Das Tagebuch enthält nur, was Mark bereits erfahren hat."));
        }
        foreach (string id in ClueIds)
        {
            if (IsDiscovered(id)) _panel.AddCard(ClueTitle(id), ClueText(id));
        }

        if (IsDiscovered("journal_clue_1") && IsDiscovered("missing_father"))
        {
            _panel.AddCard(L("Возможная связь", "Possible connection", "Mögliche Verbindung"), L(
                "Имя Виктора С. на чеке может быть связано с исчезнувшим отцом Алисы. Пока это гипотеза: уточните его имя у Алисы и расспросите Аркадия о телефоне.",
                "Viktor S. on the receipt may be connected to Alice's missing father. This is still a hypothesis: confirm his name with Alice and ask Arkady about the phone.",
                "Viktor S. auf dem Beleg könnte mit Alices verschwundenem Vater zusammenhängen. Das ist noch eine Vermutung: Klärt seinen Namen mit Alice und fragt Arkady nach dem Telefon."));
        }
        _panel.AddParagraph(L(
            "Задания и улики сохраняются вместе с выбранной ячейкой. Прокручивайте список, чтобы перечитать записи.",
            "Objectives and clues belong to the selected save slot. Scroll to review your notes.",
            "Aufgaben und Hinweise gehören zum ausgewählten Spielstand. Scrollt, um die Notizen nachzulesen."));
        Canvas.ForceUpdateCanvases();
        _panel.Scroll.verticalNormalizedPosition = 1f;
    }

    private static string ObjectiveText()
    {
        switch (GameSaveSystem.GetScopedString(ObjectiveKey))
        {
            case "scan_notes":
                return L("Откройте телефон и отсканируйте конспект. Нажмите круглую кнопку сканирования.",
                    "Open the phone and scan the notes. Press the round scan button.",
                    "Öffnet das Telefon und scannt die Notizen mit der runden Scan-Taste.");
            case "meet_alice":
                return L("Найдите Алису и выясните, почему приложение связало её с конспектом.",
                    "Meet Alice and find out why the app linked her to the notes.",
                    "Trefft Alice und klärt, warum die App sie mit den Notizen verbunden hat.");
            case "investigate_father":
                return L("Расспросите Алису об отце. Сопоставьте его исчезновение с телефоном и найденными сведениями.",
                    "Ask Alice about her father. Compare his disappearance with the phone and the facts you have found.",
                    "Fragt Alice nach ihrem Vater. Vergleicht sein Verschwinden mit dem Telefon und den gefundenen Informationen.");
            case "find_album":
                return L("Вместе с Алисой найдите фотоальбом её отца: приложение указало на «память о начале».",
                    "Find her father's photo album with Alice: the app pointed to the “memory of the beginning”.",
                    "Sucht mit Alice das Fotoalbum ihres Vaters: Die App verwies auf die „Erinnerung an den Anfang“.");
            default:
                return L("Исследуйте происходящее и продолжайте разговор. Новая задача появится, когда станет известен следующий шаг.",
                    "Explore what is happening and continue the conversation. A new objective will appear when the next lead is known.",
                    "Untersucht die Ereignisse und setzt das Gespräch fort. Eine neue Aufgabe erscheint, sobald die nächste Spur bekannt ist.");
        }
    }

    private static string ClueTitle(string id)
    {
        switch (id)
        {
            case "strange_phone": return L("Необычный телефон", "The unusual phone", "Das ungewöhnliche Telefon");
            case "journal_clue_1": return L("Чек: Виктор С.", "Receipt: Viktor S.", "Beleg: Viktor S.");
            case "alice_link": return L("Связь с Алисой · Отшельник", "Alice connection · The Hermit", "Verbindung zu Alice · Der Eremit");
            case "missing_father": return L("Исчезнувший отец", "The missing father", "Der verschwundene Vater");
            case "ivan_help": return L("Помощь Ивана", "Ivan's help", "Ivans Hilfe");
            case "tower_warning": return L("Предупреждение · Башня", "Warning · The Tower", "Warnung · Der Turm");
            default: return id;
        }
    }

    private static string ClueText(string id)
    {
        switch (id)
        {
            case "strange_phone":
                return L("Телефон из лавки сам запускает приложение Таро. Его происхождение и поведение требуют проверки.",
                    "The phone from the shop launches the Tarot app by itself. Its origin and behavior need investigation.",
                    "Das Telefon aus dem Laden startet die Tarot-App von selbst. Seine Herkunft und sein Verhalten müssen untersucht werden.");
            case "journal_clue_1":
                return L("Виктор С. — телефон для связи. Спросите у Аркадия.",
                    "Viktor S. — a phone for contact. Ask Arkady.",
                    "Viktor S. — ein Telefon zur Kontaktaufnahme. Fragt Arkady.");
            case "alice_link":
                return L("Сканирование конспекта показало Отшельника и установило связь с Алисой С. Телефон распознаёт связь между людьми и предметами.",
                    "Scanning the notes revealed The Hermit and a link to Alice S. The phone recognizes connections between people and objects.",
                    "Der Scan der Notizen zeigte den Eremiten und eine Verbindung zu Alice S. Das Telefon erkennt Verbindungen zwischen Menschen und Gegenständen.");
            case "missing_father":
                return L("Отец Алисы исчез полгода назад. Он был программистом и изучал Таро, символы и паттерны. Приложение на её телефоне появилось без установки.",
                    "Alice's father disappeared six months ago. He was a programmer studying Tarot, symbols and patterns. The app appeared on her phone without being installed.",
                    "Alices Vater verschwand vor sechs Monaten. Er war Programmierer und beschäftigte sich mit Tarot, Symbolen und Mustern. Die App erschien ohne Installation auf ihrem Telefon.");
            case "ivan_help":
                return L("Иван готов помочь в расследовании. Его доверие открыло дополнительную поддержку: к нему можно обратиться за проверкой сведений.",
                    "Ivan is willing to help with the investigation. His trust opened up additional support: he can help verify information.",
                    "Ivan will bei den Ermittlungen helfen. Sein Vertrauen ermöglicht zusätzliche Unterstützung: Er kann Informationen überprüfen.");
            case "tower_warning":
                return L("В конце встречи на мгновение появилась Башня. Возможно, приложение предупреждает о переломе или опасности впереди.",
                    "The Tower briefly appeared at the end of the meeting. The app may be warning of an upheaval or danger ahead.",
                    "Am Ende des Treffens erschien kurz der Turm. Die App warnt möglicherweise vor einem Umbruch oder einer kommenden Gefahr.");
            default: return string.Empty;
        }
    }

    private static bool IsKnownClue(string id) => Array.IndexOf(ClueIds, id) >= 0;
    private static string Title() => L("Журнал расследования", "Investigation journal", "Ermittlungstagebuch");
    private static string L(string ru, string en, string de) => GameOverlayUI.Localize(ru, en, de);

    private void HandleSceneChanged(Scene previous, Scene current) => Close();

    private void OnDestroy()
    {
        GameLocalization.LanguageChanged -= Rebuild;
        SceneManager.activeSceneChanged -= HandleSceneChanged;
        if (_instance != this) return;
        _instance = null;
        OpenStateChanged?.Invoke(false);
    }
}
