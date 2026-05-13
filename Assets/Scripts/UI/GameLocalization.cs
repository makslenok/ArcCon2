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

    public static event Action LanguageChanged;

    private static readonly Dictionary<string, string> RuToEn = new Dictionary<string, string>
    {
        ["Пауза"] = "Pause",
        ["ПАУЗА"] = "PAUSE",
        ["Настройки"] = "Settings",
        ["Вернуться в игру"] = "Return to game",
        ["Продолжить игру"] = "Continue game",
        ["Назад"] = "Back",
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
        ["Отшельник"] = "The Hermit",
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
        ["Откройте телефон и завершите сканирование, чтобы продолжить сюжет."] = "Open the phone and finish the scan to continue the story.",
        ["Ждать"] = "Wait",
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
        ["Табличка: «15.08.1987 — дата основания лавки»."] = "Plate: \"15.08.1987 - the shop's founding date.\"",
        ["Подпись: Введи меня в нужном объекте и откроется частичка тайны"] = "Inscription: Enter me into the right object, and a piece of the mystery will open.",
        ["Хм какой-то чек и записка? Ладно разберусь с этим дома"] = "Hm, some receipt and a note? Fine, I will figure it out at home.",
        ["Не тратить время и сразу уйти домой"] = "Do not waste time and go straight home",
        ["Сцена 2. Комната Марка, утро воскресенья."] = "Scene 2. Mark's room, Sunday morning.",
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

    private static Dictionary<string, string> _enToRu;

    public static string CurrentLanguage => PlayerPrefs.GetString(LanguageKey, Russian);
    public static bool IsEnglish => CurrentLanguage == English;

    public static void SetLanguage(string language)
    {
        string normalized = language == English ? English : Russian;
        if (CurrentLanguage == normalized)
        {
            return;
        }

        PlayerPrefs.SetString(LanguageKey, normalized);
        PlayerPrefs.Save();
        LanguageChanged?.Invoke();
        ApplyToScene();
    }

    public static string T(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return text;
        }

        if (text.Contains("\n"))
        {
            string[] lines = text.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                lines[i] = T(lines[i]);
            }

            return string.Join("\n", lines);
        }

        return IsEnglish ? Translate(RuToEn, text) : Translate(EnToRu, text);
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

        string withoutQuotes = Unwrap(trimmed, '«', '»');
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
