namespace DexterType.Services;

public static class WordBank
{
    static readonly char[] Sep = { ' ', '\n', '\r', '\t' };

    public static IReadOnlyList<string> Words(string layoutId) => layoutId == "en" ? EnWords : RuWords;
    public static IReadOnlyList<string> Sentences(string layoutId) => layoutId == "en" ? EnSentences : RuSentences;

    static readonly string[] RuWords = RuWordsRaw.Split(Sep, StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();
    static readonly string[] EnWords = EnWordsRaw.Split(Sep, StringSplitOptions.RemoveEmptyEntries).Distinct().ToArray();

    const string RuWordsRaw = @"
вал дар пар ров лов вор лад пол дол вол ода рад ад плов плод вода двор ложа жар рожа ржа дыра пыл выл
выпад парад довод дрова лава фара арфа эра овал орал выдра выпал выдал вылов правда право оправа фал
лавр аврал пожар пропал прорва дрожа
дом кот мир сад лес сон год час день ночь рука нога глаз голова город дорога вода хлеб молоко сыр
масло чай кофе сахар соль река озеро море гора поле лето зима весна осень небо солнце луна звезда
ветер дождь снег огонь земля трава цветок дерево птица рыба собака кошка лошадь корова волк лиса заяц
медведь книга школа урок друг семья брат сестра мама папа дочь сын жена муж врач учитель студент
работа дело время место жизнь слово язык память мысль идея мечта сила воля счастье радость любовь
свобода стол стул окно дверь стена потолок комната кухня лампа часы ключ замок письмо газета журнал
музыка песня танец театр кино фильм картина история наука природа машина поезд самолет корабль
улица площадь мост парк магазин рынок вокзал деревня страна народ власть закон порядок вопрос ответ
задача решение пример правило система программа компьютер клавиатура мышь экран файл папка сеть сайт
текст буква цифра знак строка таблица
чай май край мой твой свой строй покой герой дай рай бой слой стой музей линия война
хорошо цель центр цена щека щука вещь площадь товарищ щит хата хозяин хвост хор ход ходить
это эхо этаж энергия эксперт эпоха
объект объем подъезд съезд въезд
ёж её всё мёд ещё идёт живёт ёлка
быстро медленно высокий низкий большой маленький красный синий зеленый белый черный новый старый
добрый светлый холодный тихий громкий теплый
читать писать говорить слушать думать знать видеть любить ждать идти бежать играть работать учиться
печатать смотреть понимать помнить решать открывать закрывать
сегодня завтра вчера всегда никогда иногда здесь там далеко близко вместе потом сначала теперь очень
почти уже
";

    const string EnWordsRaw = @"
dad sad ask fall hall half flag glad flash flask lass alas salad shall dash gash hash lash sash all
add gas has had lad ash sag lag jag hag fad falls halls flags glass asks alfalfa
the and you that was for are with his they this have from one had word but not what all were when
your can said there use each which she how their will other about out many then them these some her
would make like him into time has look two more write see number way could people than first water
been call who oil its now find long down day did get come made may part over new sound take only
little work know place year live back give most very after thing our just name good sentence man
think say great where help through much before line right too mean old any same tell boy follow came
want show also around form three small set put end does another well large must big even such
because turn here why ask went men read need land different home us move try kind hand picture
again change off play spell air away animal house point page letter mother answer found study still
learn should world high every near add food between own below country plant last school father keep
tree never start city earth eye light thought head under story saw left few while along might close
something seem next hard open example begin life always those both paper together got group often
run important until children side feet car mile night walk white sea began grow took river four
carry state once book hear stop without second later miss idea enough eat face watch far real almost
let above girl sometimes mountain cut young talk soon list song being leave family body music color
stand sun questions fish area mark dog horse birds problem complete room knew since ever piece told
usually friends easy heard order red door sure become top ship across today during short better best
however low hours black products happened whole measure remember early waves reached listen wind
rock space covered fast several hold himself toward five step morning passed vowel true hundred
against pattern numeral table north slowly money map farm pulled draw voice seen cold cried plan
notice south sing war ground fall king town
";

    static readonly string[] RuSentences =
    {
        "Утро началось с чашки горячего чая и свежего хлеба.",
        "Лучше один раз увидеть, чем сто раз услышать.",
        "Без труда не вытянешь и рыбку из пруда.",
        "Повторение - мать учения.",
        "Волков бояться - в лес не ходить.",
        "Семь раз отмерь, один раз отрежь.",
        "Что посеешь, то и пожнешь.",
        "Не откладывай на завтра то, что можно сделать сегодня.",
        "Чтобы научиться быстро печатать, нужно заниматься каждый день.",
        "Смотрите на экран, а не на клавиатуру.",
        "Пальцы сами находят нужные клавиши.",
        "Точность важнее скорости, скорость придет с опытом.",
        "Сегодня на улице светит яркое солнце, и птицы поют в саду.",
        "Река медленно течет между зелеными холмами.",
        "Кто рано встает, тому бог подает.",
        "Хорошо там, где нас нет.",
        "Дорогу осилит идущий.",
        "Зимой в лесу тихо, и снег скрипит под ногами.",
        "Мы вместе пошли в магазин за хлебом и молоком.",
        "Как тебя зовут и откуда ты приехал?",
        "Книга - лучший подарок для друга!",
        "Каждый день я учусь чему-то новому.",
        "Весной просыпается природа, и вокруг расцветают цветы.",
        "Ночью небо покрыто яркими звездами.",
        "Программа работает быстро, когда код написан аккуратно.",
        "Ошибки - это часть пути, главное - не останавливаться.",
        "Тише едешь, дальше будешь.",
        "В здоровом теле - здоровый дух.",
        "Мой друг живет в большом городе у моря.",
        "После дождя на траве блестят капли воды.",
        "Сначала научись делать правильно, потом делай быстро.",
        "Старый дом стоит на краю поля около реки.",
        "Что ты сегодня узнал нового?",
        "Не торопись, держи ровный ритм и дыши спокойно.",
    };

    static readonly string[] EnSentences =
    {
        "The quick brown fox jumps over the lazy dog.",
        "Practice makes perfect, so keep going every day.",
        "Look at the screen, not at the keyboard.",
        "Accuracy comes first, and speed will follow.",
        "A journey of a thousand miles begins with a single step.",
        "Where there is a will, there is a way.",
        "The early bird catches the worm.",
        "Better late than never.",
        "She sells sea shells by the sea shore.",
        "Good things come to those who wait.",
        "We walked along the quiet river after lunch.",
        "Every mistake is a chance to learn something new.",
        "Winter mornings are cold, but the sky is clear and bright.",
        "My friend lives in a small town near the mountains.",
        "Please send me the report before Friday afternoon.",
        "Reading books every night helps you relax and sleep well.",
        "The train arrives at the station in ten minutes.",
        "Fresh bread and hot coffee make a perfect breakfast.",
        "Why do you always leave your keys on the table?",
        "What a wonderful day for a long walk in the park!",
        "Typing without looking is a skill that saves a lot of time.",
        "The program runs fast when the code is clean and simple.",
        "Birds sing in the garden while the sun rises slowly.",
        "Keep your wrists straight and your fingers relaxed.",
        "Small steps every day lead to big results.",
        "He said that nothing is impossible if you try hard enough.",
        "Our team finished the project ahead of schedule.",
        "Stars shine brightly over the quiet sea at night.",
        "Learning something new is always a little difficult at first.",
        "Try again, and do not give up.",
    };
}
