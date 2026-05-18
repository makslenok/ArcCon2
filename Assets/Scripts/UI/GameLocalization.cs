using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Хранит простую двуязычную локализацию и применяет выбранный язык к текстам сцены.
/// </summary>
public static class GameLocalization
{
    public const string LanguageKey = "settings_language";
    public const string Russian = "ru";
    public const string English = "en";
    public const string German = "de";

    public static event Action LanguageChanged;

    private static readonly Dictionary<string, string> RuToEn = new Dictionary<string, string>
    {
        ["Пауза"] = "Pause",
        ["ПАУЗА"] = "PAUSE",
        ["Настройки"] = "Settings",
        ["Вернуться в игру"] = "Return to game",
        ["Продолжить игру"] = "Continue game",
        ["Назад"] = "Back",
        ["Start"] = "Start",
        ["Restart"] = "Restart",
        ["Return"] = "Return",
        ["Back to Story"] = "Back to Story",
        ["Button"] = "Button",
        ["New Text"] = "New Text",
        ["CloseCulc"] = "Close",
        ["Submit"] = "Submit",
        ["Звук"] = "Sound",
        ["Музыка"] = "Music",
        ["Язык"] = "Language",
        ["Русский"] = "English",
        ["Главное меню"] = "Main menu",
        ["Сохранить"] = "Save",
        ["Загрузить"] = "Load",
        ["Загрузка"] = "Load",
        ["Сохранение"] = "Save",
        ["Слоты"] = "Slots",
        ["Занят"] = "Used",
        ["Пуст"] = "Empty",
        ["Закрыть меню"] = "Close menu",
        ["Начать игру"] = "Start game",
        ["Загрузить игру"] = "Load game",
        ["Выход"] = "Exit",
        ["Сканировать"] = "Scan",
        ["Сканирование завершено."] = "Scan complete.",
        ["Нажмите кнопку «Сканировать»."] = "Press the Scan button.",
        ["Продолжить"] = "Continue",
        ["Основной текст"] = "Main text",
        ["Здесь будет название"] = "Title goes here",
        ["Здесь будет описание"] = "Description goes here",
        ["Таро"] = "Tarot",
        ["Тар"] = "Tarot",
        ["Кам"] = "Cam",
        ["Это была душа, страдающая именно этой двойственностью: скептицизма и глубокого, ничем непоколебимого верования в некоторые свои убеждения и надежды."] = "That was a soul suffering precisely from this duality: skepticism and a deep, unshakable faith in certain convictions and hopes.",
        ["Ф. М. Достоевский"] = "F. M. Dostoevsky",
        ["Анализ сигнатуры..."] = "Analyzing signature...",
        ["Построение связи..."] = "Building connection...",
        ["Нажмите на кнопку"] = "Press the button",
        ["чтобы сканировать объект"] = "to scan the object",
        ["Связь установлена."] = "Connection established.",
        ["Объект привязан: Алиса С."] = "Object bound: Alice S.",
        ["Привязка прошла\nуспешно, объект\nпривязки Алиса\nС."] = "Binding complete: Alice S. is now linked.",
        ["Привязка прошла успешно, объект привязки Алиса С."] = "Binding complete: Alice S. is now linked.",
        ["Отшельник"] = "The Hermit",
        ["Шут"] = "The Fool",
        ["Звезда"] = "The Star",
        ["Колесница"] = "The Chariot",
        ["Башня"] = "The Tower",
        ["Верховная Жрица"] = "The High Priestess",
        ["Пауза, одиночество и поиск смысла. Ответы рядом, но требуют тишины."] = "Pause, solitude, and the search for meaning. The answers are close, but they require silence.",
        ["Надежда и восстановление. Мягкий, но устойчивый прогресс."] = "Hope and recovery. Gentle, steady progress.",
        ["Движение вперед и контроль курса. Важно не потерять фокус."] = "Forward motion and control of the course. Do not lose focus.",
        ["Резкий перелом. Старое рушится, чтобы освободить место новому."] = "A sharp break. The old collapses to make room for the new.",
        ["Скрытая информация. Перед действием собери недостающие детали."] = "Hidden information. Gather the missing details before acting.",
        ["Путь к знанию и уединению. Ответы приходят, когда замедляешься."] = "A path toward knowledge and solitude. Answers come when you slow down.",
        ["Путь к истинному знанию лежит через одиночество."] = "The path to true knowledge lies through solitude.",
        ["Нажмите «Старт»."] = "Press \"Start\".",
        ["Ошибка"] = "Error",
        ["Проверьте настройку: 3 карты и 3 объекта."] = "Check setup: 3 cards and 3 objects.",
        ["Выберите карту, затем объект."] = "Choose a card, then an object.",
        ["Выбрана карта: {0}. Теперь выберите объект."] = "Selected card: {0}. Now choose an object.",
        ["Для карты не задана привязка."] = "No binding is set for this card.",
        ["Неверно. Попробуйте другой объект."] = "Incorrect. Try another object.",
        ["Верно. Выберите следующую карту."] = "Correct. Choose the next card.",
        ["Все 3 пары собраны."] = "All 3 pairs matched.",
        ["Время вышло."] = "Time is up.",
        ["Успех"] = "Success",
        ["Провал"] = "Failure",
        ["Искать"] = "Search",
        ["Мягкий страж с пуговичным взглядом сидит на полу. В его швах спрятан первый шаг."] = "A soft guardian with button eyes sits on the floor. The first step is hidden in its seams.",
        ["Там, где рука собирала мысли в строки, ищи бумажный след: тетрадь, что помнит путь."] = "Where the hand gathered thoughts into lines, seek the paper trail: the notebook that remembers the way.",
        ["Маленькая колесница без колёс ждёт на столе: стеклянный экран зовёт в дорогу одним касанием."] = "A little chariot without wheels waits on the desk: a glass screen calls you onward with one touch.",
        ["Звёзды к вам благосклонны"] = "The stars favor you",
        ["Виктор С. — телефон для связи. Спросите у Аркадия."] = "Viktor S. - contact phone. Ask Arkady.",
        ["Виктор С. — телефон\nдля связи. Спросите\nу Аркадия."] = "Viktor S. - contact phone.\nAsk Arkady.",
        ["Код уже разгадан. Нажмите на чек, чтобы продолжить."] = "The code is already solved. Tap the receipt to continue.",
        ["Введите день и месяц основания лавки."] = "Enter the shop's founding day and month.",
        ["Введите полный код."] = "Enter the full code.",
        ["Неверный код. Попробуйте ещё раз."] = "Wrong code. Try again.",
        ["Откройте телефон и завершите сканирование, чтобы продолжить сюжет."] = "Open the phone and finish the scan to continue the story.",
        ["Ждать"] = "Wait",
        ["Нажать кнопку"] = "Press button",
        ["Интересно, кто она..."] = "I wonder who she is...",
        ["Нужно собрать данные"] = "I need to gather data",
        ["Удалю это приложение завтра"] = "I will delete this app tomorrow",
        ["Продавец"] = "Seller",
        ["Алиса"] = "Alice",
        ["Марк"] = "Mark",
        ["Иван"] = "Ivan",
        ["Эмпатия"] = "Empathy",
        ["Рациональность"] = "Rationality",
        ["Агрессия"] = "Aggression",
        ["Благосклонность звёзд"] = "Star Favor",
        ["Сохранено в слот {0}."] = "Saved to slot {0}.",
        ["Слот {0} пуст."] = "Slot {0} is empty.",
        ["Слот {0} — {1}"] = "Slot {0} - {1}",
        ["Выберите слот для сохранения."] = "Choose a slot to save.",
        ["Выберите слот для загрузки."] = "Choose a slot to load.",

        ["Глава 1: «Голос из прошлого»"] = "Chapter 1: \"A Voice from the Past\"",
        ["Антикварная лавка «Хронос», 14:30 субботы."] = "The Chronos antique shop, Saturday, 14:30.",
        ["В лавке полумрак, запах дерева, воска и забытого времени."] = "The shop is dim, smelling of wood, wax, and forgotten time.",
        ["Ничего подходящего... Как назло."] = "Nothing useful... Of course.",
        ["Ищешь что-то конкретное, сынок? Или ищешь, чтобы нашло тебя?"] = "Looking for something specific, son? Or waiting for something to find you?",
        ["Да мне бы коннектор для материнки. Старая модель, уже не выпускают."] = "I need a motherboard connector. Old model, discontinued.",
        ["Коннекторы для тех, кто знает, куда идти."] = "Connectors are for people who know where they are going.",
        ["А вот это... для тех, кто не знает, но чувствует, что пора."] = "But this... is for those who do not know, yet feel it is time.",
        ["На отдельной полке лежит потёртый смартфон. На чёрном корпусе странно мерцают блики."] = "A worn smartphone lies on a separate shelf. Strange glints shimmer across its black casing.",
        ["Не включается. Но ты не спеши."] = "It will not turn on. But do not rush.",
        ["Он будто... живой."] = "It is almost... alive.",
        ["Он будто... живой. Сколько за него?"] = "It is almost... alive. How much?",
        ["Он твой. Бери. Деньги не главное."] = "It is yours. Take it. Money is not the point.",
        ["Он ждал того, кто услышит его дыхание."] = "It was waiting for someone who could hear it breathe.",
        ["Редкая модель. Проверю разъёмы."] = "Rare model. I will check the ports.",
        ["Редкая модель. Интересно, подойдут ли современные кабели. Сколько?"] = "Rare model. I wonder if modern cables will fit. How much?",
        ["Кабели подойдут. Но дело не в кабелях."] = "The cables will fit. But this is not about cables.",
        ["Двести рублей, и он твой."] = "Two hundred rubles, and it is yours.",
        ["Хлам. На запчасти пойдёт."] = "Junk. Good for parts.",
        ["Хлам. Но за символическую цену возьму на запчасти."] = "Junk. But I will take it for parts if it is cheap.",
        ["С этой вещью нужно обращаться уважительно..."] = "This thing must be treated with respect...",
        ["пауза"] = "pause",
        ["Ладно, бери."] = "Fine, take it.",
        ["Марк убирает телефон в рюкзак и уже у двери слышит голос Аркадия."] = "Mark puts the phone into his backpack and hears Arkady's voice near the door.",
        ["Когда проснётся — не пугайся."] = "When it wakes up, do not be afraid.",
        ["И не вздумай удалять. Он сам решает, оставаться или нет."] = "And do not even think of deleting it. It decides whether to stay.",
        ["Чего?.."] = "What?..",
        ["Старик уже склонился над другой сломанной вещью."] = "The old man is already bent over another broken thing.",
        ["Ладно, проверю ещё витрину..."] = "Fine, I will check the display case too...",
        ["Осмотреть механический калькулятор на витрине (бонус)"] = "Inspect the mechanical calculator in the display case (bonus)",
        ["Хм вроде калькулятор как калькулятор, но что это за табличка на нём"] = "Hm, it looks like an ordinary calculator, but what is that plate on it?",
        ["Хм, вроде калькулятор как калькулятор, но что это за табличка на нём"] = "Hm, it looks like an ordinary calculator, but what is that plate on it?",
        ["Табличка: «15.08.1987 — дата основания лавки»."] = "Plate: \"15.08.1987 - the shop's founding date.\"",
        ["Подпись: Введи меня в нужном объекте и откроется частичка тайны"] = "Inscription: Enter me into the right object, and a piece of the mystery will open.",
        ["Хм какой-то чек и записка? Ладно разберусь с этим дома"] = "Hm, some receipt and a note? Fine, I will figure it out at home.",
        ["Не тратить время и сразу уйти домой"] = "Do not waste time and go straight home",
        ["Сцена 2. Комната Марка, утро воскресенья."] = "Scene 2. Mark's room, Sunday morning.",
        ["Комната Марка, утро воскресенья."] = "Mark's room, Sunday morning.",
        ["Техника, книги, паяльник, пустые банки, полосы света от дешёвых жалюзи."] = "Tech, books, a soldering iron, empty cans, and strips of light from cheap blinds.",
        ["Десять утра. Воскресенье. Я должен спать."] = "Ten in the morning. Sunday. I should be asleep.",
        ["Но мозг как проклятый процессор — загрузился и не выключается."] = "But my brain is like a cursed processor: booted up and refusing to shut down.",
        ["Он замечает телефон из лавки и пытается включить."] = "He notices the phone from the shop and tries to turn it on.",
        ["Вчерашний трофей... Триста рублей за кирпич."] = "Yesterday's trophy... Three hundred rubles for a brick.",
        ["Телефон не реагирует. Марк ставит его на зарядку. Через время — 45% батареи."] = "The phone does not respond. Mark plugs it in. Later: 45% battery.",
        ["Ну что, приветствуем в мире живых."] = "Well then, welcome back to the world of the living.",
        ["Долгая загрузка. На экране не Android-логотип, а узор: платы, звёзды, масти и глаз."] = "A long boot. The screen shows no Android logo, but a pattern of circuits, stars, suits, and an eye.",
        ["Кастомная прошивка? Кто-то очень постарался."] = "Custom firmware? Someone worked hard on this.",
        ["Главный экран пуст, затем жестом появляется одна иконка: «Arcana Connection»."] = "The home screen is empty, then one icon appears with a gesture: \"Arcana Connection.\"",
        ["Оккультный хлам. Ладно, посмотрим."] = "Occult junk. Fine, let's see.",
        ["Сцена 3. Первый расклад."] = "Scene 3. The first spread.",
        ["Камера приложения активна. Марк наводит её на конспект «ТФКП. Семестр 4»."] = "The app camera is active. Mark points it at his notes: \"Complex Analysis. Semester 4.\"",
        ["На экране появляется кнопка открытия телефона. Чтобы продолжить, нужно открыть приложение и нажать «Сканировать»."] = "A phone button appears on the screen. To continue, open the app and press \"Scan.\"",
        ["После анимации анализа появляется карта: Отшельник."] = "After the analysis animation, a card appears: The Hermit.",
        ["Мрачноватый дедушка. И что это значит?"] = "A gloomy old man. And what is that supposed to mean?",
        ["Под картой текст: «...Связь установлена. Объект привязан: Алиса С.»"] = "Text under the card: \"...Connection established. Object bound: Alice S.\"",
        ["Алиса С.?.. Это баг? Шутка?"] = "Alice S.?.. Is this a bug? A joke?",
        ["Но прежде чем Марк успевает задаться вопросом приходит уведомление."] = "Before Mark can even start wondering, a notification arrives.",
        ["Внимани. Обнаружена аномалия в потоке синхронизации."] = "Attention. An anomaly has been detected in the synchronization stream.",
        ["Внимание. Обнаружена аномалия в потоке синхронизации."] = "Attention. An anomaly has been detected in the synchronization stream.",
        ["Запускаю принудительную калибровку восприятия, пожалуйста следуйте инструкциям на картах."] = "Starting forced perception calibration. Please follow the instructions on the cards.",
        ["Приложение закрывается само по себе."] = "The app closes by itself.",
        ["И что это было? Ладно допустим ещё одна странность в добавок к Алисе."] = "What was that? Fine, one more strange thing on top of Alice.",
        ["Приложение не отвечает и через минуту само возвращает режим камеры."] = "The app does not respond and returns to camera mode by itself after a minute.",
        ["«Интересно, кто она...»"] = "\"I wonder who she is...\"",
        ["Бред, конечно... Но мне любопытно."] = "Nonsense, obviously... But I am curious.",
        ["«Нужно собрать данные»"] = "\"I need to gather data\"",
        ["Объект привязан — значит, есть система и база."] = "Object bound means there is a system and a database.",
        ["Нужно проверить факты."] = "I need to check the facts.",
        ["«Удалю это приложение завтра»"] = "\"I will delete this app tomorrow\"",
        ["Я не собираюсь участвовать в чужом розыгрыше."] = "I am not going to participate in someone else's prank.",
        ["Сцена 4. Университет. Библиотека, понедельник, 11:20."] = "Scene 4. University library, Monday, 11:20.",
        ["Потолки с лепниной, огромные дубовые стеллажи и витражные окна, через которые льётся цветной свет."] = "Stucco ceilings, huge oak shelves, and stained-glass windows pouring colored light inside.",
        ["Запах старой бумаги, мела и кофе. Тишина, только шелест страниц и редкие шаги."] = "The smell of old paper, chalk, and coffee. Silence, broken only by pages and rare footsteps.",
        ["Марк сидит у окна, пытается штудировать конспект по ТФКП, но мысли разбегаются."] = "Mark sits by the window, trying to study complex analysis, but his thoughts scatter.",
        ["(про себя) Ряд Лорана... вычеты... Алиса С.... Ряд Лорана... Алиса С...."] = "(to himself) Laurent series... residues... Alice S.... Laurent series... Alice S....",
        ["(про себя) Чёрт, я не могу думать о формулах. Всё это имя крутится в голове."] = "(to himself) Damn, I cannot think about formulas. That name keeps circling in my head.",
        ["(про себя) Интересно, она красивая? Глупо, конечно. Но... вдруг это действительно судьба?"] = "(to himself) I wonder if she is pretty? Stupid, of course. But... what if this really is fate?",
        ["(про себя) Бред. Я программист, а не герой любовного романа."] = "(to himself) Nonsense. I am a programmer, not the hero of a romance novel.",
        ["(про себя) Преобразование Лапласа... Алиса С.... Преобразование Лапласа... Алиса С...."] = "(to himself) Laplace transform... Alice S.... Laplace transform... Alice S....",
        ["(про себя) Не могу сосредоточиться. Нужно найти эту Алису и задать ей вопросы."] = "(to himself) I cannot focus. I need to find this Alice and ask her questions.",
        ["(про себя) Если у неё тоже есть приложение, это не случайно."] = "(to himself) If she has the app too, this is not random.",
        ["(про себя) Возможно, это часть эксперимента. Или тестирование новой соцсети."] = "(to himself) Maybe this is part of an experiment. Or a test of some new social network.",
        ["(про себя) Я найду эту девчонку и спрошу, какого чёрта она втянула меня в эту игру."] = "(to himself) I will find this girl and ask what the hell she dragged me into.",
        ["(про себя) Если она не при чём, значит есть тот, кто это сделал. И я выясню кто."] = "(to himself) If she has nothing to do with it, then someone else does. And I will find out who.",
        ["Марк откладывает тетрадь и достаёт телефон. Иконка приложения снова смотрит механическим глазом."] = "Mark sets the notebook aside and takes out his phone. The app icon stares back with its mechanical eye.",
        ["В дальнем конце зала, у стеллажа с искусствоведческой литературой, стоит девушка."] = "At the far end of the hall, by the art history shelves, a girl is standing.",
        ["Длинная юбка, чёрный свитер, тёмные волосы в небрежном пучке. В руках стопка книг по Таро и архетипам."] = "A long skirt, a black sweater, dark hair in a loose bun. A stack of books on Tarot and archetypes in her arms.",
        ["На столе рядом с ней бархатный мешочек, из которого выглядывает уголок карты «Колесница»."] = "On the table beside her is a velvet pouch, with the corner of a Chariot card peeking out.",
        ["Алиса... С.?"] = "Alice... S.?",
        ["К девушке подходит Софья и слишком громко для библиотеки бросает:"] = "Sofya approaches the girl and says, too loudly for a library:",
        ["«Брось эти карты, Лиска! Твои фантазии тебя погубят. Сколько можно?»"] = "\"Drop those cards, Liska! Your fantasies will ruin you. How long will this go on?\"",
        ["Алиса поднимает голову и спокойно отвечает: «Это не фантазии. Это знаки»."] = "Alice raises her head and calmly replies, \"They are not fantasies. They are signs.\"",
        ["Софья усмехается: «Твой отец тоже верил в знаки, и где он теперь?»"] = "Sofya smirks: \"Your father believed in signs too, and where is he now?\"",
        ["Алиса бледнеет и отворачивается к книгам."] = "Alice goes pale and turns back to the books.",
        ["Марк машинально открывает приложение, наводит камеру на Алису и нажимает «Сканировать»."] = "Mark opens the app on autopilot, points the camera at Alice, and presses \"Scan.\"",
        ["Анимация, строки кода, символы. Через паузу появляется карта «Колесница»."] = "Animation, lines of code, symbols. After a pause, the Chariot card appears.",
        ["Текст под картой: «Время действовать. Прояви инициативу. Судоходный канал, 17:00»."] = "Text under the card: \"Time to act. Take the initiative. Shipping Canal, 17:00.\"",
        ["Марк медленно встаёт и подходит к её столу."] = "Mark slowly stands and walks to her table.",
        ["Подойти мягко и спокойно"] = "Approach gently and calmly",
        ["Подойти с вопросом и фактами"] = "Approach with questions and facts",
        ["Подойти жёстко и напрямую"] = "Approach bluntly and directly",
        ["Извините... я не подслушивал, но кажется, мы кое-что общее ищем. Ты ведь Алиса?"] = "Sorry... I was not eavesdropping, but I think we are looking for something in common. You are Alice, right?",
        ["Да. А ты... откуда ты знаешь моё имя?"] = "Yes. And you... how do you know my name?",
        ["Меня зовут Марк. У меня на телефоне приложение, оно показало твоё имя и карту «Колесница»."] = "My name is Mark. I have an app on my phone; it showed me your name and the Chariot card.",
        ["Потом выдало «Судоходный канал, 17:00». Я ничего не понимаю, но решил подойти."] = "Then it gave me \"Shipping Canal, 17:00.\" I do not understand any of this, but I decided to come over.",
        ["Покажи приложение."] = "Show me the app.",
        ["Марк протягивает телефон. Алиса смотрит на экран: «Отшельник» и «Колесница», соединённые стрелкой."] = "Mark hands her the phone. Alice looks at the screen: The Hermit and The Chariot, connected by an arrow.",
        ["У меня тоже есть это приложение. Появилось три дня назад само."] = "I have this app too. It appeared by itself three days ago.",
        ["И оно связало меня с кем-то. Видимо, с тобой."] = "And it connected me to someone. Apparently, to you.",
        ["Ты получил «Отшельника», когда сканировал что-то учебное?"] = "Did you get The Hermit when you scanned something academic?",
        ["Да... конспект по матанализу. Откуда ты знаешь?"] = "Yes... my math notes. How did you know?",
        ["Потому что я получила уведомление: «Ключ найден. Ожидайте инициативы»."] = "Because I received a notification: \"Key found. Await initiative.\"",
        ["Я не думала, что инициатива будет от программиста."] = "I did not think the initiative would come from a programmer.",
        ["Не верю в мистику, но это слишком конкретно, чтобы игнорировать."] = "I do not believe in mysticism, but this is too specific to ignore.",
        ["Тогда придёшь на канал?"] = "Then will you come to the canal?",
        ["Да. Приду."] = "Yes. I will.",
        ["До встречи, Марк."] = "See you, Mark.",
        ["Алиса? Меня зовут Марк. Приложение на телефоне выдало ваше имя и карту «Колесница»."] = "Alice? My name is Mark. The app on my phone gave me your name and the Chariot card.",
        ["Можете объяснить, что это значит?"] = "Can you explain what that means?",
        ["Откуда у вас моё имя?"] = "How do you know my name?",
        ["Я сканировал конспект, получил «Отшельника» и текст: «Объект привязан: Алиса С.»"] = "I scanned my notes, got The Hermit, and the text: \"Object bound: Alice S.\"",
        ["Потом увидел вас, просканировал, и получил координаты встречи. Я программист, мне нужны факты."] = "Then I saw you, scanned you, and got meeting coordinates. I am a programmer; I need facts.",
        ["Алиса внимательно смотрит на него, затем показывает свой телефон с тем же приложением."] = "Alice studies him, then shows her phone with the same app.",
        ["Я не скачивала его. И, похоже, оно связало меня с вами."] = "I did not download it. And it seems to have connected me to you.",
        ["Это может быть экспериментальным ПО. Нужно анализировать трафик и структуру данных."] = "It could be experimental software. We need to analyze traffic and data structure.",
        ["Нет. Это всё, что осталось от моего отца. Я не позволю ломать его работу."] = "No. This is all I have left of my father. I will not let anyone break his work.",
        ["Он программист?"] = "Is he a programmer?",
        ["Да. И он пропал полгода назад."] = "Yes. And he disappeared six months ago.",
        ["Если хотите помочь, приходите сегодня на Судоходный канал в 17:00."] = "If you want to help, come to the Shipping Canal today at 17:00.",
        ["Если нет, удалите приложение и забудьте меня."] = "If not, delete the app and forget me.",
        ["Я приду. Мне нужны данные."] = "I will come. I need data.",
        ["Алиса С.? Что это за игра и почему я в неё втянут? У тебя пять секунд, чтобы объяснить."] = "Alice S.? What kind of game is this, and why am I dragged into it? You have five seconds to explain.",
        ["Во-первых, сядь. Во-вторых, не дави на меня."] = "First, sit down. Second, do not pressure me.",
        ["Марк нехотя садится, но продолжает смотреть в упор."] = "Mark reluctantly sits down, still staring straight at her.",
        ["Объясняй."] = "Explain.",
        ["Я ничего не знаю о твоём приложении. У меня своё, и оно появилось три дня назад само."] = "I know nothing about your app. I have my own, and it appeared by itself three days ago.",
        ["Я получила только уведомление: «Ключ найден». Всё."] = "I only received a notification: \"Key found.\" That is all.",
        ["Но приложение привязало меня к твоему имени."] = "But the app bound me to your name.",
        ["Возможно. Но это не я его создала."] = "Maybe. But I did not create it.",
        ["Мой отец был программистом и пропал полгода назад."] = "My father was a programmer, and he disappeared six months ago.",
        ["Хочешь разобраться — приходи на Судоходный канал в 17:00."] = "If you want answers, come to the Shipping Canal at 17:00.",
        ["Не хочешь — удаляй приложение и забудь меня."] = "If you do not, delete the app and forget me.",
        ["Ладно. Приду. Но если это ловушка — я это быстро выясню."] = "Fine. I will come. But if this is a trap, I will find out fast.",
        ["Я уже пожалела, что согласилась на эту встречу."] = "I already regret agreeing to this meeting.",
        ["Сцена 5. Подготовка и размышления, 16:30."] = "Scene 5. Preparation and reflection, 16:30.",
        ["Марк нервно ходит по комнате. На ноутбуке поиск по Виктору С. — результатов нет."] = "Mark paces nervously around the room. The laptop search for Viktor S. returns nothing.",
        ["Телефон рядом: «Отшельник» и «Колесница», соединённые стрелкой."] = "The phone nearby shows The Hermit and The Chariot, connected by an arrow.",
        ["Подпись на экране: «Уровень намерения: сформирован. Благосклонность звёзд: переменная»."] = "Text on the screen: \"Intent level: formed. Star Favor: variable.\"",
        ["Идиот. Встреча с незнакомкой по приказу странного приложения."] = "Idiot. Meeting a stranger because a weird app told me to.",
        ["Классический сценарий для криминальной хроники."] = "Classic crime report scenario.",
        ["Но... она выглядела искренней. И ей правда нужна помощь."] = "But... she looked sincere. And she really needs help.",
        ["Я не могу просто уйти."] = "I cannot just walk away.",
        ["Идти на встречу из-за аномального ПО не научно."] = "Going to a meeting because of anomalous software is not scientific.",
        ["Но другого источника информации нет."] = "But there is no other source of information.",
        ["Если приложение связано с её отцом, это ценные данные."] = "If the app is connected to her father, that is valuable data.",
        ["Значит, нужно идти и собирать факты."] = "So I need to go and collect facts.",
        ["Возможно, меня водят за нос."] = "Maybe someone is leading me around by the nose.",
        ["Но если это ловушка, я выведу всё на чистую воду."] = "But if it is a trap, I will expose it.",
        ["Пойду, но буду начеку."] = "I will go, but I will stay alert.",
        ["Марк открывает ящик комода в поисках куртки и находит старую фотографию."] = "Mark opens a dresser drawer looking for a jacket and finds an old photograph.",
        ["На ней он в детстве вместе с отцом собирает плюшевого робота."] = "In it, he is a child, building a plush robot with his father.",
        ["Пап... Что бы ты сказал сейчас?"] = "Dad... What would you say now?",
        ["Марк вспоминает, как отец спорил о голографической Вселенной и о том, что код и символы могут описывать одно и то же."] = "Mark remembers his father arguing about the holographic universe and how code and symbols can describe the same thing.",
        ["Ладно. Один раз можно сойти с ума. Научный эксперимент."] = "Fine. I can go mad once. Scientific experiment.",
        ["Сцена 6. Судоходный канал, 17:00."] = "Scene 6. Shipping Canal, 17:00.",
        ["Заброшенный промышленный район: чёрная вода, ржавые краны, граффити на бетонных стенах."] = "An abandoned industrial district: black water, rusty cranes, graffiti on concrete walls.",
        ["Закат окрашивает небо в кроваво-золотой цвет, с воды тянет холодным ветром."] = "The sunset stains the sky blood-gold, and a cold wind rises from the water.",
        ["Алиса стоит у перил в тёмном пальто, выглядит уставшей, но собранной."] = "Alice stands by the railing in a dark coat, tired but composed.",
        ["Я пришёл."] = "I came.",
        ["Я вижу. Спасибо."] = "I see. Thank you.",
        ["Давай с начала. Что это за приложение и когда оно появилось?"] = "Start from the beginning. What is this app, and when did it appear?",
        ["Три дня назад. Я делала расклад на отца, и телефон завибрировал."] = "Three days ago. I was doing a spread for my father, and the phone vibrated.",
        ["Появилась эта иконка. Я её не устанавливала."] = "This icon appeared. I did not install it.",
        ["Отец пропал?"] = "Your father disappeared?",
        ["Полгода назад. Ушёл утром на работу и не вернулся."] = "Six months ago. He left for work in the morning and never came back.",
        ["Он был программистом. Увлекался Таро, символами и теорией паттернов."] = "He was a programmer. He was into Tarot, symbols, and pattern theory.",
        ["Говорил, что магия и код — это один принцип, только на разных языках."] = "He said magic and code are the same principle, just in different languages.",
        ["Ты думаешь, приложение связано с ним?"] = "Do you think the app is connected to him?",
        ["В день появления приложения я получила одно сообщение: «Извини»."] = "On the day the app appeared, I received one message: \"I'm sorry.\"",
        ["Поддержать Алису"] = "Support Alice",
        ["Держаться фактов"] = "Stick to the facts",
        ["Давить и подозревать"] = "Pressure her and stay suspicious",
        ["Должно быть, тебе очень тяжело. Я не обещаю чудес, но хочу помочь."] = "This must be very hard for you. I cannot promise miracles, but I want to help.",
        ["Давай разбираться вместе. Честно."] = "Let us figure it out together. Honestly.",
        ["Ты правда хочешь помочь? Даже почти не зная меня?"] = "You really want to help? Even though you barely know me?",
        ["Я вижу, что ты не сдалась. Этого достаточно, чтобы не проходить мимо."] = "I can see you have not given up. That is enough for me not to walk away.",
        ["Алиса вытирает глаза рукавом и протягивает руку. Марк жмёт её."] = "Alice wipes her eyes with her sleeve and offers her hand. Mark shakes it.",
        ["Спасибо. Я уже почти никому не верю. Но тебе попробую."] = "Thank you. I hardly trust anyone anymore. But I will try with you.",
        ["Есть цепочка: приложение, твой отец, исчезновение."] = "There is a chain: the app, your father, the disappearance.",
        ["Нужны данные: документы, фото, его записи. Где это может быть?"] = "We need data: documents, photos, his notes. Where could they be?",
        ["Дома. У него был кабинет с кодовым замком. Я не решалась вскрывать."] = "At home. He had an office with a code lock. I never dared to open it.",
        ["Отлично. Это уже конкретика."] = "Good. That is concrete.",
        ["Можем попробовать открыть кабинет с помощью подсказок приложения."] = "We can try opening the office using the app's clues.",
        ["Хорошо. Но без разрушений и самодеятельности."] = "Fine. But no breaking things and no improvising.",
        ["Я программист, а не взломщик. Действуем аккуратно."] = "I am a programmer, not a burglar. We act carefully.",
        ["А если это ловушка? Кто-то мог использовать имя твоего отца."] = "What if this is a trap? Someone could be using your father's name.",
        ["Или он сам исчез не случайно. Такой вариант ты рассматривала?"] = "Or maybe his disappearance was not accidental. Have you considered that?",
        ["Каждый день. Но это всё, что у меня осталось."] = "Every day. But this is all I have left.",
        ["Если не хочешь помогать, не помогай. Но не обесценивай это."] = "If you do not want to help, then do not. But do not devalue this.",
        ["Я не обесцениваю. Я за осторожность."] = "I am not devaluing it. I am being cautious.",
        ["Тогда идём к тебе, смотрим кабинет и проверяем факты."] = "Then we go to your place, check the office, and verify the facts.",
        ["Договорились. Но без лишнего давления."] = "Agreed. But no unnecessary pressure.",
        ["Из-за угла появляется Иван в спортивной куртке, с банкой колы."] = "Ivan appears from around the corner in a tracksuit jacket, holding a can of cola.",
        ["Марк! Я тебя ищу. Ты что, на свидание тут?"] = "Mark! I was looking for you. Are you on a date here?",
        ["Иван, прекрати. Это Алиса. Мы решаем личную проблему."] = "Ivan, stop. This is Alice. We are dealing with a personal problem.",
        ["Объяснить по-человечески"] = "Explain it like a human being",
        ["Изложить сухо и по делу"] = "Explain it dryly and directly",
        ["Оттолкнуть Ивана"] = "Push Ivan away",
        ["Иван, у Алисы пропал отец. И это связано с приложением на телефоне."] = "Ivan, Alice's father disappeared. And it is connected to an app on her phone.",
        ["Извини, что не сказал раньше, не хотел тебя втягивать."] = "Sorry I did not tell you earlier. I did not want to drag you into it.",
        ["Пропал? Понял."] = "Disappeared? Got it.",
        ["Я не лезу, но если нужна помощь, звони."] = "I will not pry, but if you need help, call me.",
        ["И ты сам будь осторожнее."] = "And be careful yourself.",
        ["Полевой эксперимент: аномальное ПО, общий объект и исчезновение её отца."] = "Field experiment: anomalous software, a shared object, and her father's disappearance.",
        ["Мы собираем данные и проверяем гипотезы."] = "We are collecting data and testing hypotheses.",
        ["Как обычно: ты и твои данные."] = "As usual: you and your data.",
        ["Ладно, не мешаю. Если накопаете что-то полезное, скинь."] = "Fine, I will not interfere. If you dig up anything useful, send it to me.",
        ["Не твоё дело, Ваня. Уходи."] = "None of your business, Vanya. Leave.",
        ["Как знаешь. Я просто хотел убедиться, что ты жив."] = "Suit yourself. I just wanted to make sure you were alive.",
        ["Сцена 7. Финальная синхронизация."] = "Scene 7. Final synchronization.",
        ["Алиса и Марк остаются одни. Телефоны одновременно вибрируют."] = "Alice and Mark are left alone. Their phones vibrate at the same time.",
        ["На экранах появляется аркан «Звезда»."] = "The Star arcana appears on both screens.",
        ["Текст: «Надежда и духовные ориентиры. Следующая подсказка ждёт вас в месте, где хранится память о начале.»"] = "Text: \"Hope and spiritual guidance. The next clue awaits where the memory of the beginning is kept.\"",
        ["«Память о начале»... Что это значит?"] = "\"Memory of the beginning\"... What does that mean?",
        ["Фотоальбом отца. Самые первые снимки."] = "My father's photo album. The very first pictures.",
        ["Он говорил, что там зашифрованы «паттерны начала»."] = "He said the \"patterns of the beginning\" were encoded there.",
        ["Спасибо, что не ушёл. Многие бы ушли."] = "Thank you for not leaving. Many people would have.",
        ["Я не из таких. Пойдём, посмотрим этот альбом вместе."] = "I am not one of them. Let us go look at that album together.",
        ["Хорошо. Завтра после пар — ко мне. Только без взлома, договорились?"] = "Good. Tomorrow after classes, come to my place. No hacking, agreed?",
        ["Договорились. Я приду с блокнотом."] = "Agreed. I will bring a notebook.",
        ["Ты уверен, что хочешь идти до конца? Это может быть опасно."] = "Are you sure you want to see this through? It could be dangerous.",
        ["Я начал — я закончу. Но если это окажется пустышкой, я скажу это прямо."] = "I started this, so I will finish it. But if it turns out to be empty, I will say so directly.",
        ["Марк уже уходит, когда на долю секунды вспыхивает карта «Башня»."] = "Mark is already leaving when the Tower card flashes for a fraction of a second.",
        ["Холодок пробегает по спине."] = "A chill runs down his spine.",
        ["Похоже, это только начало."] = "Looks like this is only the beginning.",
        ["КОНЕЦ ГЛАВЫ 1"] = "END OF CHAPTER 1"
    };

    private static readonly Dictionary<string, string> RuToDe = new Dictionary<string, string>
    {
        ["Пауза"] = "Pause",
        ["ПАУЗА"] = "PAUSE",
        ["Настройки"] = "Einstellungen",
        ["Вернуться в игру"] = "Zurück zum Spiel",
        ["Продолжить игру"] = "Spiel fortsetzen",
        ["Назад"] = "Zurück",
        ["Start"] = "Starten",
        ["Restart"] = "Neu starten",
        ["Return"] = "Zurueck",
        ["Back to Story"] = "Zurueck zur Handlung",
        ["Button"] = "Taste",
        ["New Text"] = "Neuer Text",
        ["CloseCulc"] = "Schliessen",
        ["Submit"] = "Bestaetigen",
        ["Звук"] = "Ton",
        ["Музыка"] = "Musik",
        ["Язык"] = "Sprache",
        ["Главное меню"] = "Hauptmenü",
        ["Сохранить"] = "Speichern",
        ["Загрузить"] = "Laden",
        ["Загрузка"] = "Laden",
        ["Сохранение"] = "Speichern",
        ["Слоты"] = "Slots",
        ["Занят"] = "Belegt",
        ["Пуст"] = "Leer",
        ["Закрыть меню"] = "Menü schließen",
        ["Начать игру"] = "Spiel starten",
        ["Загрузить игру"] = "Spiel laden",
        ["Выход"] = "Beenden",
        ["Сканировать"] = "Scannen",
        ["Сканирование завершено."] = "Scan abgeschlossen.",
        ["Нажмите кнопку «Сканировать»."] = "Drücke die Schaltfläche „Scannen“.",
        ["Продолжить"] = "Fortfahren",
        ["Основной текст"] = "Haupttext",
        ["Здесь будет название"] = "Titel steht hier",
        ["Здесь будет описание"] = "Beschreibung steht hier",
        ["Таро"] = "Tarot",
        ["Тар"] = "Tarot",
        ["Кам"] = "Kam",
        ["Это была душа, страдающая именно этой двойственностью: скептицизма и глубокого, ничем непоколебимого верования в некоторые свои убеждения и надежды."] = "Das war eine Seele, die gerade an dieser Zwiespaeltigkeit litt: an Skepsis und einem tiefen, unerschuetterlichen Glauben an manche ihrer Ueberzeugungen und Hoffnungen.",
        ["Ф. М. Достоевский"] = "F. M. Dostojewski",
        ["Анализ сигнатуры..."] = "Signatur wird analysiert...",
        ["Построение связи..."] = "Verbindung wird aufgebaut...",
        ["Нажмите на кнопку"] = "Druecke die Taste",
        ["чтобы сканировать объект"] = "um das Objekt zu scannen",
        ["Связь установлена."] = "Verbindung hergestellt.",
        ["Объект привязан: Алиса С."] = "Objekt gebunden: Alice S.",
        ["Привязка прошла\nуспешно, объект\nпривязки Алиса\nС."] = "Bindung abgeschlossen: Alice S. ist jetzt verknuepft.",
        ["Привязка прошла успешно, объект привязки Алиса С."] = "Bindung abgeschlossen: Alice S. ist jetzt verknuepft.",
        ["Отшельник"] = "Der Eremit",
        ["Шут"] = "Der Narr",
        ["Звезда"] = "Der Stern",
        ["Колесница"] = "Der Wagen",
        ["Башня"] = "Der Turm",
        ["Верховная Жрица"] = "Die Hohepriesterin",
        ["Путь к истинному знанию лежит через одиночество."] = "Der Weg zu wahrem Wissen fuehrt durch Einsamkeit.",
        ["Нажмите «Старт»."] = "Druecke \"Start\".",
        ["Ошибка"] = "Fehler",
        ["Проверьте настройку: 3 карты и 3 объекта."] = "Pruefe die Einstellung: 3 Karten und 3 Objekte.",
        ["Выберите карту, затем объект."] = "Waehle eine Karte, dann ein Objekt.",
        ["Выбрана карта: {0}. Теперь выберите объект."] = "Ausgewaehlte Karte: {0}. Waehle jetzt ein Objekt.",
        ["Для карты не задана привязка."] = "Fuer diese Karte ist keine Bindung festgelegt.",
        ["Неверно. Попробуйте другой объект."] = "Falsch. Versuche ein anderes Objekt.",
        ["Верно. Выберите следующую карту."] = "Richtig. Waehle die naechste Karte.",
        ["Все 3 пары собраны."] = "Alle 3 Paare wurden gefunden.",
        ["Время вышло."] = "Die Zeit ist abgelaufen.",
        ["Успех"] = "Erfolg",
        ["Провал"] = "Fehlschlag",
        ["Искать"] = "Suchen",
        ["Мягкий страж с пуговичным взглядом сидит на полу. В его швах спрятан первый шаг."] = "Ein weicher Waechter mit Knopfaugen sitzt auf dem Boden. In seinen Naehten ist der erste Schritt verborgen.",
        ["Там, где рука собирала мысли в строки, ищи бумажный след: тетрадь, что помнит путь."] = "Dort, wo die Hand Gedanken in Zeilen sammelte, suche die Papierspur: das Heft, das den Weg kennt.",
        ["Маленькая колесница без колёс ждёт на столе: стеклянный экран зовёт в дорогу одним касанием."] = "Ein kleiner Wagen ohne Raeder wartet auf dem Tisch: ein Glasbildschirm ruft mit einer Beruehrung auf den Weg.",
        ["Звёзды к вам благосклонны"] = "Die Sterne sind dir gewogen",
        ["Виктор С. — телефон для связи. Спросите у Аркадия."] = "Viktor S. - Telefon fuer Kontakt. Frage Arkady.",
        ["Виктор С. — телефон\nдля связи. Спросите\nу Аркадия."] = "Viktor S. - Kontakttelefon.\nFrage Arkady.",
        ["Код уже разгадан. Нажмите на чек, чтобы продолжить."] = "Der Code ist bereits geloest. Tippe auf den Beleg, um fortzufahren.",
        ["Введите день и месяц основания лавки."] = "Gib Tag und Monat der Gruendung des Ladens ein.",
        ["Введите полный код."] = "Gib den vollstaendigen Code ein.",
        ["Неверный код. Попробуйте ещё раз."] = "Falscher Code. Versuche es erneut.",
        ["Ждать"] = "Warten",
        ["Нажать кнопку"] = "Taste druecken",
        ["Интересно, кто она..."] = "Ich frage mich, wer sie ist...",
        ["Нужно собрать данные"] = "Ich muss Daten sammeln",
        ["Удалю это приложение завтра"] = "Morgen loesche ich diese App",
        ["Продавец"] = "Verkäufer",
        ["Алиса"] = "Alice",
        ["Марк"] = "Mark",
        ["Иван"] = "Ivan",
        ["Эмпатия"] = "Empathie",
        ["Рациональность"] = "Rationalität",
        ["Агрессия"] = "Aggression",
        ["Благосклонность звёзд"] = "Sternengunst",
        ["Сохранено в слот {0}."] = "In Slot {0} gespeichert.",
        ["Слот {0} пуст."] = "Slot {0} ist leer.",
        ["Слот {0} — {1}"] = "Slot {0} - {1}",
        ["Выберите слот для сохранения."] = "Wähle einen Slot zum Speichern.",
        ["Выберите слот для загрузки."] = "Wähle einen Slot zum Laden.",
        ["Русский"] = "Russisch",
        ["Пауза, одиночество и поиск смысла. Ответы рядом, но требуют тишины."] = "Pause, Einsamkeit und die Suche nach Sinn. Die Antworten sind nah, aber sie brauchen Stille.",
        ["Надежда и восстановление. Мягкий, но устойчивый прогресс."] = "Hoffnung und Erholung. Sanfter, aber stetiger Fortschritt.",
        ["Движение вперед и контроль курса. Важно не потерять фокус."] = "Vorwaertsbewegung und Kontrolle ueber den Kurs. Wichtig ist, den Fokus nicht zu verlieren.",
        ["Резкий перелом. Старое рушится, чтобы освободить место новому."] = "Ein scharfer Bruch. Das Alte stuerzt ein, um Platz fuer Neues zu schaffen.",
        ["Скрытая информация. Перед действием собери недостающие детали."] = "Verborgene Informationen. Sammle vor dem Handeln die fehlenden Details.",
        ["Путь к знанию и уединению. Ответы приходят, когда замедляешься."] = "Ein Weg zu Wissen und Einsamkeit. Antworten kommen, wenn du langsamer wirst.",
        ["Откройте телефон и завершите сканирование, чтобы продолжить сюжет."] = "Oeffne das Telefon und beende den Scan, um die Handlung fortzusetzen.",
        ["Глава 1: «Голос из прошлого»"] = "Kapitel 1: \"Eine Stimme aus der Vergangenheit\"",
        ["Антикварная лавка «Хронос», 14:30 субботы."] = "Antiquitaetenladen \"Chronos\", Samstag, 14:30 Uhr.",
        ["В лавке полумрак, запах дерева, воска и забытого времени."] = "Im Laden herrscht Halbdunkel, es riecht nach Holz, Wachs und vergessener Zeit.",
        ["Ничего подходящего... Как назло."] = "Nichts Passendes... natuerlich.",
        ["Ищешь что-то конкретное, сынок? Или ищешь, чтобы нашло тебя?"] = "Suchst du etwas Bestimmtes, Junge? Oder suchst du etwas, das dich finden soll?",
        ["Да мне бы коннектор для материнки. Старая модель, уже не выпускают."] = "Ich brauche einen Mainboard-Stecker. Ein altes Modell, wird nicht mehr hergestellt.",
        ["Коннекторы для тех, кто знает, куда идти."] = "Stecker sind fuer Leute, die wissen, wohin sie gehen.",
        ["А вот это... для тех, кто не знает, но чувствует, что пора."] = "Aber das hier... ist fuer die, die es nicht wissen, aber fuehlen, dass es Zeit ist.",
        ["На отдельной полке лежит потёртый смартфон. На чёрном корпусе странно мерцают блики."] = "Auf einem eigenen Regal liegt ein abgenutztes Smartphone. Auf dem schwarzen Gehaeuse flimmern seltsame Reflexe.",
        ["Не включается. Но ты не спеши."] = "Es laesst sich nicht einschalten. Aber beeil dich nicht.",
        ["Он будто... живой."] = "Es wirkt fast... lebendig.",
        ["Он будто... живой. Сколько за него?"] = "Es wirkt fast... lebendig. Wie viel kostet es?",
        ["Он твой. Бери. Деньги не главное."] = "Es gehoert dir. Nimm es. Geld ist nicht das Wichtigste.",
        ["Он ждал того, кто услышит его дыхание."] = "Es hat auf jemanden gewartet, der seinen Atem hoeren kann.",
        ["Редкая модель. Проверю разъёмы."] = "Seltenes Modell. Ich pruefe die Anschluesse.",
        ["Редкая модель. Интересно, подойдут ли современные кабели. Сколько?"] = "Seltenes Modell. Ob moderne Kabel passen? Wie viel?",
        ["Кабели подойдут. Но дело не в кабелях."] = "Die Kabel werden passen. Aber darum geht es nicht.",
        ["Двести рублей, и он твой."] = "Zweihundert Rubel, und es gehoert dir.",
        ["Хлам. На запчасти пойдёт."] = "Schrott. Taugt fuer Ersatzteile.",
        ["Хлам. Но за символическую цену возьму на запчасти."] = "Schrott. Aber fuer einen symbolischen Preis nehme ich es fuer Ersatzteile.",
        ["С этой вещью нужно обращаться уважительно..."] = "Mit diesem Ding muss man respektvoll umgehen...",
        ["Ладно, бери."] = "Gut, nimm es.",
        ["Марк убирает телефон в рюкзак и уже у двери слышит голос Аркадия."] = "Mark steckt das Telefon in den Rucksack und hoert an der Tuer Arkadijs Stimme.",
        ["Когда проснётся — не пугайся."] = "Wenn es aufwacht, erschrick nicht.",
        ["И не вздумай удалять. Он сам решает, оставаться или нет."] = "Und denk nicht daran, es zu loeschen. Es entscheidet selbst, ob es bleibt.",
        ["Чего?.."] = "Was?..",
        ["Старик уже склонился над другой сломанной вещью."] = "Der alte Mann beugt sich schon ueber ein anderes kaputtes Ding.",
        ["Ладно, проверю ещё витрину..."] = "Gut, ich sehe mir noch die Vitrine an...",
        ["Осмотреть механический калькулятор на витрине (бонус)"] = "Den mechanischen Rechner in der Vitrine ansehen (Bonus)",
        ["Хм вроде калькулятор как калькулятор, но что это за табличка на нём"] = "Hm, sieht aus wie ein normaler Rechner, aber was ist das fuer ein Schild daran?",
        ["Хм, вроде калькулятор как калькулятор, но что это за табличка на нём"] = "Hm, sieht aus wie ein normaler Rechner, aber was ist das fuer ein Schild daran?",
        ["Табличка: «15.08.1987 — дата основания лавки»."] = "Schild: \"15.08.1987 - Gruendungsdatum des Ladens.\"",
        ["Подпись: Введи меня в нужном объекте и откроется частичка тайны"] = "Inschrift: Gib mich in das richtige Objekt ein, und ein Teil des Geheimnisses oeffnet sich.",
        ["Хм какой-то чек и записка? Ладно разберусь с этим дома"] = "Hm, irgendein Beleg und eine Notiz? Gut, ich sehe mir das zu Hause an.",
        ["Не тратить время и сразу уйти домой"] = "Keine Zeit verlieren und direkt nach Hause gehen",
        ["Сцена 2. Комната Марка, утро воскресенья."] = "Szene 2. Marks Zimmer, Sonntagmorgen.",
        ["Комната Марка, утро воскресенья."] = "Marks Zimmer, Sonntagmorgen.",
        ["Техника, книги, паяльник, пустые банки, полосы света от дешёвых жалюзи."] = "Technik, Buecher, ein Loetkolben, leere Dosen und Lichtstreifen von billigen Jalousien.",
        ["Десять утра. Воскресенье. Я должен спать."] = "Zehn Uhr morgens. Sonntag. Ich sollte schlafen.",
        ["Но мозг как проклятый процессор — загрузился и не выключается."] = "Aber mein Gehirn ist wie ein verfluchter Prozessor: hochgefahren und weigert sich, auszugehen.",
        ["Он замечает телефон из лавки и пытается включить."] = "Er bemerkt das Telefon aus dem Laden und versucht, es einzuschalten.",
        ["Вчерашний трофей... Триста рублей за кирпич."] = "Die gestrige Trophaee... Dreihundert Rubel fuer einen Ziegelstein.",
        ["Телефон не реагирует. Марк ставит его на зарядку. Через время — 45% батареи."] = "Das Telefon reagiert nicht. Mark steckt es ans Ladegeraet. Spaeter: 45% Akku.",
        ["Ну что, приветствуем в мире живых."] = "Na dann, willkommen zurueck in der Welt der Lebenden.",
        ["Долгая загрузка. На экране не Android-логотип, а узор: платы, звёзды, масти и глаз."] = "Langer Startvorgang. Auf dem Bildschirm erscheint kein Android-Logo, sondern ein Muster: Platinen, Sterne, Kartenfarben und ein Auge.",
        ["Кастомная прошивка? Кто-то очень постарался."] = "Custom-Firmware? Da hat sich jemand sehr viel Muehe gegeben.",
        ["Главный экран пуст, затем жестом появляется одна иконка: «Arcana Connection»."] = "Der Startbildschirm ist leer, dann erscheint durch eine Geste ein einziges Symbol: \"Arcana Connection\".",
        ["Оккультный хлам. Ладно, посмотрим."] = "Okkulter Schrott. Gut, sehen wir es uns an.",
        ["Сцена 3. Первый расклад."] = "Szene 3. Die erste Legung.",
        ["Камера приложения активна. Марк наводит её на конспект «ТФКП. Семестр 4»."] = "Die Kamera der App ist aktiv. Mark richtet sie auf seine Notizen: \"Komplexe Analysis. Semester 4\".",
        ["На экране появляется кнопка открытия телефона. Чтобы продолжить, нужно открыть приложение и нажать «Сканировать»."] = "Auf dem Bildschirm erscheint eine Telefontaste. Um fortzufahren, muss man die App oeffnen und \"Scannen\" druecken.",
        ["После анимации анализа появляется карта: Отшельник."] = "Nach der Analyseanimation erscheint eine Karte: Der Eremit.",
        ["Мрачноватый дедушка. И что это значит?"] = "Ein ziemlich duesterer alter Mann. Und was soll das bedeuten?",
        ["Под картой текст: «...Связь установлена. Объект привязан: Алиса С.»"] = "Text unter der Karte: \"...Verbindung hergestellt. Objekt gebunden: Alice S.\"",
        ["Алиса С.?.. Это баг? Шутка?"] = "Alice S.?.. Ist das ein Fehler? Ein Witz?",
        ["Но прежде чем Марк успевает задаться вопросом приходит уведомление."] = "Bevor Mark sich ueberhaupt fragen kann, erscheint eine Benachrichtigung.",
        ["Внимани. Обнаружена аномалия в потоке синхронизации."] = "Achtung. Im Synchronisationsstrom wurde eine Anomalie entdeckt.",
        ["Внимание. Обнаружена аномалия в потоке синхронизации."] = "Achtung. Im Synchronisationsstrom wurde eine Anomalie entdeckt.",
        ["Запускаю принудительную калибровку восприятия, пожалуйста следуйте инструкциям на картах."] = "Erzwungene Wahrnehmungskalibrierung wird gestartet. Bitte folge den Anweisungen auf den Karten.",
        ["Приложение закрывается само по себе."] = "Die App schliesst sich von selbst.",
        ["И что это было? Ладно допустим ещё одна странность в добавок к Алисе."] = "Was war das? Gut, noch eine Merkwuerdigkeit zu Alice dazu.",
        ["Приложение не отвечает и через минуту само возвращает режим камеры."] = "Die App reagiert nicht und kehrt nach einer Minute von selbst in den Kameramodus zurueck.",
        ["«Интересно, кто она...»"] = "\"Ich frage mich, wer sie ist...\"",
        ["Бред, конечно... Но мне любопытно."] = "Unsinn, natuerlich... Aber ich bin neugierig.",
        ["«Нужно собрать данные»"] = "\"Ich muss Daten sammeln\"",
        ["Объект привязан — значит, есть система и база."] = "Objekt gebunden bedeutet: Es gibt ein System und eine Datenbank.",
        ["Нужно проверить факты."] = "Ich muss die Fakten pruefen.",
        ["«Удалю это приложение завтра»"] = "\"Morgen loesche ich diese App\"",
        ["Я не собираюсь участвовать в чужом розыгрыше."] = "Ich werde nicht an einem fremden Streich teilnehmen.",
        ["Сцена 4. Университет. Библиотека, понедельник, 11:20."] = "Szene 4. Universitaet. Bibliothek, Montag, 11:20 Uhr.",
        ["Потолки с лепниной, огромные дубовые стеллажи и витражные окна, через которые льётся цветной свет."] = "Stuckdecken, riesige Eichenregale und Buntglasfenster, durch die farbiges Licht faellt.",
        ["Запах старой бумаги, мела и кофе. Тишина, только шелест страниц и редкие шаги."] = "Der Geruch von altem Papier, Kreide und Kaffee. Stille, nur das Rascheln von Seiten und vereinzelte Schritte.",
        ["Марк сидит у окна, пытается штудировать конспект по ТФКП, но мысли разбегаются."] = "Mark sitzt am Fenster und versucht, komplexe Analysis zu lernen, doch seine Gedanken schweifen ab.",
        ["(про себя) Ряд Лорана... вычеты... Алиса С.... Ряд Лорана... Алиса С...."] = "(zu sich) Laurent-Reihe... Residuen... Alice S.... Laurent-Reihe... Alice S....",
        ["(про себя) Чёрт, я не могу думать о формулах. Всё это имя крутится в голове."] = "(zu sich) Verdammt, ich kann nicht an Formeln denken. Dieser Name kreist staendig in meinem Kopf.",
        ["(про себя) Интересно, она красивая? Глупо, конечно. Но... вдруг это действительно судьба?"] = "(zu sich) Ob sie huebsch ist? Dumm, klar. Aber... was, wenn das wirklich Schicksal ist?",
        ["(про себя) Бред. Я программист, а не герой любовного романа."] = "(zu sich) Unsinn. Ich bin Programmierer, kein Held aus einem Liebesroman.",
        ["(про себя) Преобразование Лапласа... Алиса С.... Преобразование Лапласа... Алиса С...."] = "(zu sich) Laplace-Transformation... Alice S.... Laplace-Transformation... Alice S....",
        ["(про себя) Не могу сосредоточиться. Нужно найти эту Алису и задать ей вопросы."] = "(zu sich) Ich kann mich nicht konzentrieren. Ich muss diese Alice finden und ihr Fragen stellen.",
        ["(про себя) Если у неё тоже есть приложение, это не случайно."] = "(zu sich) Wenn sie die App auch hat, ist das kein Zufall.",
        ["(про себя) Возможно, это часть эксперимента. Или тестирование новой соцсети."] = "(zu sich) Vielleicht ist das Teil eines Experiments. Oder ein Test fuer ein neues soziales Netzwerk.",
        ["(про себя) Я найду эту девчонку и спрошу, какого чёрта она втянула меня в эту игру."] = "(zu sich) Ich finde dieses Maedchen und frage, warum zum Teufel sie mich in dieses Spiel hineingezogen hat.",
        ["(про себя) Если она не при чём, значит есть тот, кто это сделал. И я выясню кто."] = "(zu sich) Wenn sie nichts damit zu tun hat, gibt es jemanden, der es getan hat. Und ich finde heraus, wer.",
        ["Марк откладывает тетрадь и достаёт телефон. Иконка приложения снова смотрит механическим глазом."] = "Mark legt das Heft weg und holt sein Telefon heraus. Das App-Symbol starrt ihn wieder mit mechanischem Auge an.",
        ["В дальнем конце зала, у стеллажа с искусствоведческой литературой, стоит девушка."] = "Am anderen Ende des Saals, bei den Regalen mit Kunstgeschichte, steht ein Maedchen.",
        ["Длинная юбка, чёрный свитер, тёмные волосы в небрежном пучке. В руках стопка книг по Таро и архетипам."] = "Langer Rock, schwarzer Pullover, dunkles Haar in einem lockeren Knoten. In den Armen ein Stapel Buecher ueber Tarot und Archetypen.",
        ["На столе рядом с ней бархатный мешочек, из которого выглядывает уголок карты «Колесница»."] = "Auf dem Tisch neben ihr liegt ein Samtbeutel, aus dem die Ecke der Karte \"Der Wagen\" hervorschaut.",
        ["Алиса... С.?"] = "Alice... S.?",
        ["К девушке подходит Софья и слишком громко для библиотеки бросает:"] = "Sofja tritt zu dem Maedchen und sagt viel zu laut fuer die Bibliothek:",
        ["«Брось эти карты, Лиска! Твои фантазии тебя погубят. Сколько можно?»"] = "\"Lass diese Karten, Liska! Deine Fantasien werden dich ruinieren. Wie lange noch?\"",
        ["Алиса поднимает голову и спокойно отвечает: «Это не фантазии. Это знаки»."] = "Alice hebt den Kopf und antwortet ruhig: \"Das sind keine Fantasien. Das sind Zeichen.\"",
        ["Софья усмехается: «Твой отец тоже верил в знаки, и где он теперь?»"] = "Sofja grinst: \"Dein Vater hat auch an Zeichen geglaubt, und wo ist er jetzt?\"",
        ["Алиса бледнеет и отворачивается к книгам."] = "Alice wird blass und wendet sich wieder den Buechern zu.",
        ["Марк машинально открывает приложение, наводит камеру на Алису и нажимает «Сканировать»."] = "Mark oeffnet automatisch die App, richtet die Kamera auf Alice und drueckt \"Scannen\".",
        ["Анимация, строки кода, символы. Через паузу появляется карта «Колесница»."] = "Animation, Codezeilen, Symbole. Nach einer Pause erscheint die Karte \"Der Wagen\".",
        ["Текст под картой: «Время действовать. Прояви инициативу. Судоходный канал, 17:00»."] = "Text unter der Karte: \"Zeit zu handeln. Ergreife die Initiative. Schiffskanal, 17:00 Uhr.\"",
        ["Марк медленно встаёт и подходит к её столу."] = "Mark steht langsam auf und geht zu ihrem Tisch.",
        ["Подойти мягко и спокойно"] = "Sanft und ruhig herantreten",
        ["Подойти с вопросом и фактами"] = "Mit Fragen und Fakten herantreten",
        ["Подойти жёстко и напрямую"] = "Hart und direkt herantreten",
        ["Извините... я не подслушивал, но кажется, мы кое-что общее ищем. Ты ведь Алиса?"] = "Entschuldige... ich habe nicht gelauscht, aber ich glaube, wir suchen etwas Gemeinsames. Du bist Alice, oder?",
        ["Да. А ты... откуда ты знаешь моё имя?"] = "Ja. Und du... woher kennst du meinen Namen?",
        ["Меня зовут Марк. У меня на телефоне приложение, оно показало твоё имя и карту «Колесница»."] = "Ich heisse Mark. Auf meinem Telefon ist eine App, sie hat deinen Namen und die Karte \"Der Wagen\" gezeigt.",
        ["Потом выдало «Судоходный канал, 17:00». Я ничего не понимаю, но решил подойти."] = "Dann kam \"Schiffskanal, 17:00 Uhr\". Ich verstehe nichts davon, aber ich wollte dich ansprechen.",
        ["Покажи приложение."] = "Zeig mir die App.",
        ["Марк протягивает телефон. Алиса смотрит на экран: «Отшельник» и «Колесница», соединённые стрелкой."] = "Mark reicht ihr das Telefon. Alice sieht auf den Bildschirm: \"Der Eremit\" und \"Der Wagen\", verbunden durch einen Pfeil.",
        ["У меня тоже есть это приложение. Появилось три дня назад само."] = "Ich habe diese App auch. Sie ist vor drei Tagen von selbst erschienen.",
        ["И оно связало меня с кем-то. Видимо, с тобой."] = "Und sie hat mich mit jemandem verbunden. Offenbar mit dir.",
        ["Ты получил «Отшельника», когда сканировал что-то учебное?"] = "Hast du \"Der Eremit\" bekommen, als du etwas zum Lernen gescannt hast?",
        ["Да... конспект по матанализу. Откуда ты знаешь?"] = "Ja... meine Analysis-Notizen. Woher weisst du das?",
        ["Потому что я получила уведомление: «Ключ найден. Ожидайте инициативы»."] = "Weil ich eine Benachrichtigung bekommen habe: \"Schluessel gefunden. Initiative abwarten.\"",
        ["Я не думала, что инициатива будет от программиста."] = "Ich dachte nicht, dass die Initiative von einem Programmierer kommt.",
        ["Не верю в мистику, но это слишком конкретно, чтобы игнорировать."] = "Ich glaube nicht an Mystik, aber das ist zu konkret, um es zu ignorieren.",
        ["Тогда придёшь на канал?"] = "Dann kommst du zum Kanal?",
        ["Да. Приду."] = "Ja. Ich komme.",
        ["До встречи, Марк."] = "Bis dann, Mark.",
        ["Алиса? Меня зовут Марк. Приложение на телефоне выдало ваше имя и карту «Колесница»."] = "Alice? Ich heisse Mark. Die App auf meinem Telefon hat Ihren Namen und die Karte \"Der Wagen\" ausgegeben.",
        ["Можете объяснить, что это значит?"] = "Koennen Sie erklaeren, was das bedeutet?",
        ["Откуда у вас моё имя?"] = "Woher kennen Sie meinen Namen?",
        ["Я сканировал конспект, получил «Отшельника» и текст: «Объект привязан: Алиса С.»"] = "Ich habe meine Notizen gescannt, bekam \"Der Eremit\" und den Text: \"Objekt gebunden: Alice S.\"",
        ["Потом увидел вас, просканировал, и получил координаты встречи. Я программист, мне нужны факты."] = "Dann sah ich Sie, scannte Sie und bekam Treffpunktdaten. Ich bin Programmierer, ich brauche Fakten.",
        ["Алиса внимательно смотрит на него, затем показывает свой телефон с тем же приложением."] = "Alice sieht ihn aufmerksam an und zeigt dann ihr Telefon mit derselben App.",
        ["Я не скачивала его. И, похоже, оно связало меня с вами."] = "Ich habe sie nicht heruntergeladen. Und offenbar hat sie mich mit Ihnen verbunden.",
        ["Это может быть экспериментальным ПО. Нужно анализировать трафик и структуру данных."] = "Das koennte experimentelle Software sein. Wir muessen Traffic und Datenstruktur analysieren.",
        ["Нет. Это всё, что осталось от моего отца. Я не позволю ломать его работу."] = "Nein. Das ist alles, was mir von meinem Vater geblieben ist. Ich lasse nicht zu, dass jemand seine Arbeit zerstoert.",
        ["Он программист?"] = "Ist er Programmierer?",
        ["Да. И он пропал полгода назад."] = "Ja. Und er ist vor einem halben Jahr verschwunden.",
        ["Если хотите помочь, приходите сегодня на Судоходный канал в 17:00."] = "Wenn Sie helfen wollen, kommen Sie heute um 17:00 Uhr zum Schiffskanal.",
        ["Если нет, удалите приложение и забудьте меня."] = "Wenn nicht, loeschen Sie die App und vergessen Sie mich.",
        ["Я приду. Мне нужны данные."] = "Ich komme. Ich brauche Daten.",
        ["Алиса С.? Что это за игра и почему я в неё втянут? У тебя пять секунд, чтобы объяснить."] = "Alice S.? Was ist das fuer ein Spiel, und warum bin ich da hineingezogen? Du hast fuenf Sekunden, um es zu erklaeren.",
        ["Во-первых, сядь. Во-вторых, не дави на меня."] = "Erstens: Setz dich. Zweitens: Setz mich nicht unter Druck.",
        ["Марк нехотя садится, но продолжает смотреть в упор."] = "Mark setzt sich widerwillig, starrt sie aber weiter direkt an.",
        ["Объясняй."] = "Erklaer es.",
        ["Я ничего не знаю о твоём приложении. У меня своё, и оно появилось три дня назад само."] = "Ich weiss nichts ueber deine App. Ich habe meine eigene, und sie ist vor drei Tagen von selbst erschienen.",
        ["Я получила только уведомление: «Ключ найден». Всё."] = "Ich bekam nur eine Benachrichtigung: \"Schluessel gefunden.\" Das ist alles.",
        ["Но приложение привязало меня к твоему имени."] = "Aber die App hat mich an deinen Namen gebunden.",
        ["Возможно. Но это не я его создала."] = "Moeglich. Aber ich habe sie nicht erstellt.",
        ["Мой отец был программистом и пропал полгода назад."] = "Mein Vater war Programmierer und ist vor einem halben Jahr verschwunden.",
        ["Хочешь разобраться — приходи на Судоходный канал в 17:00."] = "Wenn du Antworten willst, komm um 17:00 Uhr zum Schiffskanal.",
        ["Не хочешь — удаляй приложение и забудь меня."] = "Wenn nicht, loesch die App und vergiss mich.",
        ["Ладно. Приду. Но если это ловушка — я это быстро выясню."] = "Gut. Ich komme. Aber wenn das eine Falle ist, finde ich es schnell heraus.",
        ["Я уже пожалела, что согласилась на эту встречу."] = "Ich bereue schon, dass ich diesem Treffen zugestimmt habe.",
        ["Сцена 5. Подготовка и размышления, 16:30."] = "Szene 5. Vorbereitung und Gedanken, 16:30 Uhr.",
        ["Марк нервно ходит по комнате. На ноутбуке поиск по Виктору С. — результатов нет."] = "Mark geht nervoes im Zimmer auf und ab. Die Suche nach Viktor S. auf dem Laptop bringt keine Ergebnisse.",
        ["Телефон рядом: «Отшельник» и «Колесница», соединённые стрелкой."] = "Das Telefon daneben zeigt \"Der Eremit\" und \"Der Wagen\", verbunden durch einen Pfeil.",
        ["Подпись на экране: «Уровень намерения: сформирован. Благосклонность звёзд: переменная»."] = "Text auf dem Bildschirm: \"Absichtsstufe: gebildet. Sternengunst: variabel.\"",
        ["Идиот. Встреча с незнакомкой по приказу странного приложения."] = "Idiot. Ein Treffen mit einer Fremden auf Befehl einer seltsamen App.",
        ["Классический сценарий для криминальной хроники."] = "Klassisches Szenario fuer die Kriminalchronik.",
        ["Но... она выглядела искренней. И ей правда нужна помощь."] = "Aber... sie wirkte ehrlich. Und sie braucht wirklich Hilfe.",
        ["Я не могу просто уйти."] = "Ich kann nicht einfach weggehen.",
        ["Идти на встречу из-за аномального ПО не научно."] = "Wegen anomaler Software zu einem Treffen zu gehen, ist nicht wissenschaftlich.",
        ["Но другого источника информации нет."] = "Aber es gibt keine andere Informationsquelle.",
        ["Если приложение связано с её отцом, это ценные данные."] = "Wenn die App mit ihrem Vater verbunden ist, sind das wertvolle Daten.",
        ["Значит, нужно идти и собирать факты."] = "Also muss ich hingehen und Fakten sammeln.",
        ["Возможно, меня водят за нос."] = "Vielleicht fuehrt mich jemand an der Nase herum.",
        ["Но если это ловушка, я выведу всё на чистую воду."] = "Aber wenn es eine Falle ist, bringe ich alles ans Licht.",
        ["Пойду, но буду начеку."] = "Ich gehe, aber ich bleibe wachsam.",
        ["Марк открывает ящик комода в поисках куртки и находит старую фотографию."] = "Mark oeffnet eine Kommodenschublade auf der Suche nach einer Jacke und findet ein altes Foto.",
        ["На ней он в детстве вместе с отцом собирает плюшевого робота."] = "Darauf baut er als Kind zusammen mit seinem Vater einen Plueschroboter.",
        ["Пап... Что бы ты сказал сейчас?"] = "Papa... Was wuerdest du jetzt sagen?",
        ["Марк вспоминает, как отец спорил о голографической Вселенной и о том, что код и символы могут описывать одно и то же."] = "Mark erinnert sich, wie sein Vater ueber das holografische Universum stritt und darueber, dass Code und Symbole dasselbe beschreiben koennen.",
        ["Ладно. Один раз можно сойти с ума. Научный эксперимент."] = "Gut. Einmal darf man verrueckt werden. Wissenschaftliches Experiment.",
        ["Сцена 6. Судоходный канал, 17:00."] = "Szene 6. Schiffskanal, 17:00 Uhr.",
        ["Заброшенный промышленный район: чёрная вода, ржавые краны, граффити на бетонных стенах."] = "Verlassenes Industriegebiet: schwarzes Wasser, rostige Kraene, Graffiti auf Betonwaenden.",
        ["Закат окрашивает небо в кроваво-золотой цвет, с воды тянет холодным ветром."] = "Der Sonnenuntergang faerbt den Himmel blutgolden, vom Wasser weht ein kalter Wind.",
        ["Алиса стоит у перил в тёмном пальто, выглядит уставшей, но собранной."] = "Alice steht in einem dunklen Mantel am Gelaender, muede, aber gefasst.",
        ["Я пришёл."] = "Ich bin gekommen.",
        ["Я вижу. Спасибо."] = "Ich sehe es. Danke.",
        ["Давай с начала. Что это за приложение и когда оно появилось?"] = "Fangen wir von vorn an. Was ist das fuer eine App, und wann ist sie erschienen?",
        ["Три дня назад. Я делала расклад на отца, и телефон завибрировал."] = "Vor drei Tagen. Ich legte Karten fuer meinen Vater, und das Telefon vibrierte.",
        ["Появилась эта иконка. Я её не устанавливала."] = "Dieses Symbol erschien. Ich habe es nicht installiert.",
        ["Отец пропал?"] = "Dein Vater ist verschwunden?",
        ["Полгода назад. Ушёл утром на работу и не вернулся."] = "Vor einem halben Jahr. Er ging morgens zur Arbeit und kam nicht zurueck.",
        ["Он был программистом. Увлекался Таро, символами и теорией паттернов."] = "Er war Programmierer. Er interessierte sich fuer Tarot, Symbole und Mustertheorie.",
        ["Говорил, что магия и код — это один принцип, только на разных языках."] = "Er sagte, Magie und Code seien dasselbe Prinzip, nur in verschiedenen Sprachen.",
        ["Ты думаешь, приложение связано с ним?"] = "Glaubst du, die App haengt mit ihm zusammen?",
        ["В день появления приложения я получила одно сообщение: «Извини»."] = "Am Tag, als die App erschien, bekam ich eine einzige Nachricht: \"Verzeih mir.\"",
        ["Поддержать Алису"] = "Alice unterstuetzen",
        ["Держаться фактов"] = "Bei den Fakten bleiben",
        ["Давить и подозревать"] = "Druck machen und misstrauisch bleiben",
        ["Должно быть, тебе очень тяжело. Я не обещаю чудес, но хочу помочь."] = "Das muss sehr schwer fuer dich sein. Ich verspreche keine Wunder, aber ich will helfen.",
        ["Давай разбираться вместе. Честно."] = "Lass es uns gemeinsam herausfinden. Ehrlich.",
        ["Ты правда хочешь помочь? Даже почти не зная меня?"] = "Du willst wirklich helfen? Obwohl du mich kaum kennst?",
        ["Я вижу, что ты не сдалась. Этого достаточно, чтобы не проходить мимо."] = "Ich sehe, dass du nicht aufgegeben hast. Das reicht, um nicht vorbeizugehen.",
        ["Алиса вытирает глаза рукавом и протягивает руку. Марк жмёт её."] = "Alice wischt sich mit dem Aermel die Augen und streckt die Hand aus. Mark drueckt sie.",
        ["Спасибо. Я уже почти никому не верю. Но тебе попробую."] = "Danke. Ich vertraue fast niemandem mehr. Aber bei dir versuche ich es.",
        ["Есть цепочка: приложение, твой отец, исчезновение."] = "Es gibt eine Kette: die App, dein Vater, das Verschwinden.",
        ["Нужны данные: документы, фото, его записи. Где это может быть?"] = "Wir brauchen Daten: Dokumente, Fotos, seine Notizen. Wo koennte das sein?",
        ["Дома. У него был кабинет с кодовым замком. Я не решалась вскрывать."] = "Zu Hause. Er hatte ein Arbeitszimmer mit Codeschloss. Ich habe mich nie getraut, es zu oeffnen.",
        ["Отлично. Это уже конкретика."] = "Gut. Das ist schon konkret.",
        ["Можем попробовать открыть кабинет с помощью подсказок приложения."] = "Wir koennen versuchen, das Arbeitszimmer mit den Hinweisen der App zu oeffnen.",
        ["Хорошо. Но без разрушений и самодеятельности."] = "Gut. Aber ohne Zerstoerung und ohne Alleingaenge.",
        ["Я программист, а не взломщик. Действуем аккуратно."] = "Ich bin Programmierer, kein Einbrecher. Wir gehen vorsichtig vor.",
        ["А если это ловушка? Кто-то мог использовать имя твоего отца."] = "Und wenn es eine Falle ist? Jemand koennte den Namen deines Vaters benutzt haben.",
        ["Или он сам исчез не случайно. Такой вариант ты рассматривала?"] = "Oder sein Verschwinden war kein Zufall. Hast du diese Moeglichkeit bedacht?",
        ["Каждый день. Но это всё, что у меня осталось."] = "Jeden Tag. Aber das ist alles, was mir geblieben ist.",
        ["Если не хочешь помогать, не помогай. Но не обесценивай это."] = "Wenn du nicht helfen willst, dann hilf nicht. Aber entwerte es nicht.",
        ["Я не обесцениваю. Я за осторожность."] = "Ich entwerte es nicht. Ich bin fuer Vorsicht.",
        ["Тогда идём к тебе, смотрим кабинет и проверяем факты."] = "Dann gehen wir zu dir, sehen uns das Arbeitszimmer an und pruefen die Fakten.",
        ["Договорились. Но без лишнего давления."] = "Einverstanden. Aber ohne unnoetigen Druck.",
        ["Из-за угла появляется Иван в спортивной куртке, с банкой колы."] = "Um die Ecke erscheint Ivan in einer Sportjacke, mit einer Dose Cola.",
        ["Марк! Я тебя ищу. Ты что, на свидание тут?"] = "Mark! Ich suche dich. Bist du hier auf einem Date?",
        ["Иван, прекрати. Это Алиса. Мы решаем личную проблему."] = "Ivan, hoer auf. Das ist Alice. Wir klaeren ein persoenliches Problem.",
        ["Объяснить по-человечески"] = "Es menschlich erklaeren",
        ["Изложить сухо и по делу"] = "Trocken und sachlich erklaeren",
        ["Оттолкнуть Ивана"] = "Ivan wegstossen",
        ["Иван, у Алисы пропал отец. И это связано с приложением на телефоне."] = "Ivan, Alices Vater ist verschwunden. Und es haengt mit einer App auf dem Telefon zusammen.",
        ["Извини, что не сказал раньше, не хотел тебя втягивать."] = "Tut mir leid, dass ich es nicht frueher gesagt habe. Ich wollte dich nicht hineinziehen.",
        ["Пропал? Понял."] = "Verschwunden? Verstanden.",
        ["Я не лезу, но если нужна помощь, звони."] = "Ich mische mich nicht ein, aber wenn du Hilfe brauchst, ruf an.",
        ["И ты сам будь осторожнее."] = "Und sei selbst vorsichtiger.",
        ["Полевой эксперимент: аномальное ПО, общий объект и исчезновение её отца."] = "Feldexperiment: anomale Software, ein gemeinsames Objekt und das Verschwinden ihres Vaters.",
        ["Мы собираем данные и проверяем гипотезы."] = "Wir sammeln Daten und pruefen Hypothesen.",
        ["Как обычно: ты и твои данные."] = "Wie immer: du und deine Daten.",
        ["Ладно, не мешаю. Если накопаете что-то полезное, скинь."] = "Gut, ich stoere nicht. Wenn ihr etwas Nuetzliches findet, schick es mir.",
        ["Не твоё дело, Ваня. Уходи."] = "Das geht dich nichts an, Wanja. Geh.",
        ["Как знаешь. Я просто хотел убедиться, что ты жив."] = "Wie du meinst. Ich wollte nur sicher sein, dass du lebst.",
        ["Сцена 7. Финальная синхронизация."] = "Szene 7. Finale Synchronisierung.",
        ["Алиса и Марк остаются одни. Телефоны одновременно вибрируют."] = "Alice und Mark bleiben allein. Ihre Telefone vibrieren gleichzeitig.",
        ["На экранах появляется аркан «Звезда»."] = "Auf den Bildschirmen erscheint das Arkanum \"Der Stern\".",
        ["Текст: «Надежда и духовные ориентиры. Следующая подсказка ждёт вас в месте, где хранится память о начале.»"] = "Text: \"Hoffnung und spirituelle Orientierung. Der naechste Hinweis wartet dort, wo die Erinnerung an den Anfang bewahrt wird.\"",
        ["«Память о начале»... Что это значит?"] = "\"Erinnerung an den Anfang\"... Was bedeutet das?",
        ["Фотоальбом отца. Самые первые снимки."] = "Das Fotoalbum meines Vaters. Die allerersten Aufnahmen.",
        ["Он говорил, что там зашифрованы «паттерны начала»."] = "Er sagte, dort seien die \"Muster des Anfangs\" verschluesselt.",
        ["Спасибо, что не ушёл. Многие бы ушли."] = "Danke, dass du nicht gegangen bist. Viele waeren gegangen.",
        ["Я не из таких. Пойдём, посмотрим этот альбом вместе."] = "Ich bin nicht so einer. Komm, wir sehen uns dieses Album gemeinsam an.",
        ["Хорошо. Завтра после пар — ко мне. Только без взлома, договорились?"] = "Gut. Morgen nach den Vorlesungen zu mir. Nur ohne Hacken, einverstanden?",
        ["Договорились. Я приду с блокнотом."] = "Einverstanden. Ich komme mit einem Notizbuch.",
        ["Ты уверен, что хочешь идти до конца? Это может быть опасно."] = "Bist du sicher, dass du bis zum Ende gehen willst? Es koennte gefaehrlich sein.",
        ["Я начал — я закончу. Но если это окажется пустышкой, я скажу это прямо."] = "Ich habe angefangen, also bringe ich es zu Ende. Aber wenn es sich als leer herausstellt, sage ich es direkt.",
        ["Марк уже уходит, когда на долю секунды вспыхивает карта «Башня»."] = "Mark geht schon, als fuer den Bruchteil einer Sekunde die Karte \"Der Turm\" aufblitzt.",
        ["Холодок пробегает по спине."] = "Ein Schauer laeuft ihm ueber den Ruecken.",
        ["Похоже, это только начало."] = "Sieht so aus, als waere das erst der Anfang.",
        ["КОНЕЦ ГЛАВЫ 1"] = "ENDE VON KAPITEL 1"
    };

    private static Dictionary<string, string> _enToRu;
    private static Dictionary<string, string> _deToRu;

    public static string CurrentLanguage => PlayerPrefs.GetString(LanguageKey, Russian);
    public static bool IsEnglish => CurrentLanguage == English;
    public static bool IsGerman => CurrentLanguage == German;

    public static void SetLanguage(string language)
    {
        string normalized = language == English || language == German ? language : Russian;
        if (CurrentLanguage == normalized)
        {
            return;
        }

        PlayerPrefs.SetString(LanguageKey, normalized);
        PlayerPrefs.Save();
        ApplyToScene();
        LanguageChanged?.Invoke();
    }

    public static string T(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        if (text.Contains("\n"))
        {
            string whole = TranslateByCurrentLanguage(text);
            if (whole != text)
            {
                return whole;
            }

            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = T(lines[i]);
            }

            return string.Join("\n", lines);
        }

        return TranslateByCurrentLanguage(text);
    }

    private static string TranslateByCurrentLanguage(string text)
    {
        if (CurrentLanguage == English)
        {
            return TranslateFromAnyTo(RuToEn, text);
        }

        if (CurrentLanguage == German)
        {
            string german = TranslateFromAnyTo(RuToDe, text);
            return german != text ? german : TranslateFromAnyTo(RuToEn, text);
        }

        return TranslateToRussian(text);
    }

    public static string Format(string key, params object[] args)
    {
        return string.Format(T(key), args);
    }

    public static string CharacterName(string characterId)
    {
        return characterId switch
        {
            "Dad" => T("Продавец"),
            "Alice" => T("Алиса"),
            "Mark" => T("Марк"),
            "Ivan" => T("Иван"),
            _ => characterId
        };
    }

    public static void ApplyToScene()
    {
        TMP_Text[] labels = UnityEngine.Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (TMP_Text label in labels)
        {
            if (label == null || string.IsNullOrWhiteSpace(label.text))
            {
                continue;
            }

            label.text = T(label.text);
        }
    }

    private static Dictionary<string, string> EnToRu
    {
        get
        {
            if (_enToRu != null)
            {
                return _enToRu;
            }

            _enToRu = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> pair in RuToEn)
            {
                if (!_enToRu.ContainsKey(pair.Value))
                {
                    _enToRu.Add(pair.Value, pair.Key);
                }
            }

            return _enToRu;
        }
    }

    private static Dictionary<string, string> DeToRu
    {
        get
        {
            if (_deToRu != null)
            {
                return _deToRu;
            }

            _deToRu = new Dictionary<string, string>();
            foreach (KeyValuePair<string, string> pair in RuToDe)
            {
                if (!_deToRu.ContainsKey(pair.Value))
                {
                    _deToRu.Add(pair.Value, pair.Key);
                }
            }

            return _deToRu;
        }
    }

    private static string TranslateFromAnyTo(Dictionary<string, string> targetDictionary, string text)
    {
        string translated = Translate(targetDictionary, text);
        if (translated != text)
        {
            return translated;
        }

        string russian = TranslateToRussian(text);
        return russian != text ? Translate(targetDictionary, russian) : text;
    }

    private static string TranslateToRussian(string text)
    {
        string translated = Translate(EnToRu, text);
        return translated != text ? translated : Translate(DeToRu, text);
    }

    private static string Translate(Dictionary<string, string> dictionary, string text)
    {
        string trimmed = text.Trim();
        if (dictionary.TryGetValue(trimmed, out string translated))
        {
            int leading = text.Length - text.TrimStart().Length;
            int trailing = text.Length - text.TrimEnd().Length;
            return new string(' ', leading) + translated + new string(' ', trailing);
        }

        string withoutParentheses = Unwrap(trimmed, '(', ')');
        if (withoutParentheses != null && dictionary.TryGetValue(withoutParentheses, out translated))
        {
            return PreserveOuter(text, "(" + translated + ")");
        }

        string withoutQuotes = Unwrap(trimmed, '«', '»') ?? Unwrap(trimmed, '"', '"') ?? Unwrap(trimmed, '“', '”');
        if (withoutQuotes != null && dictionary.TryGetValue(withoutQuotes, out translated))
        {
            return PreserveOuter(text, "\"" + translated + "\"");
        }

        return text;
    }

    private static string Unwrap(string text, char left, char right)
    {
        if (text.Length >= 2 && text[0] == left && text[text.Length - 1] == right)
        {
            return text.Substring(1, text.Length - 2).Trim();
        }

        return null;
    }

    private static string PreserveOuter(string original, string translated)
    {
        int leading = original.Length - original.TrimStart().Length;
        int trailing = original.Length - original.TrimEnd().Length;
        return new string(' ', leading) + translated + new string(' ', trailing);
    }
}
