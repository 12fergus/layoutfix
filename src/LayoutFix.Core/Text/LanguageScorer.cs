using LayoutFix.Core.Layouts;

namespace LayoutFix.Core.Text;

/// <summary>
/// Scores how plausible a text is in a given language. Fully offline: letter frequencies, script rules
/// (Hebrew final letters, Russian soft/hard signs) and a small list of very common words.
/// Higher is better; the value is per letter so texts of different length compare fairly.
/// </summary>
public static class LanguageScorer
{
    private const double ForeignLetterPenalty = -3.0;
    private const double DictionaryBonusPerLetter = 2.0;
    private const double CommonBigramBonus = 0.8;

    private static readonly Dictionary<KeyboardLayoutId, HashSet<string>> CommonBigrams = new()
    {
        [KeyboardLayoutId.English] = Words(
            "th he in er an re on at en nd ti es or te of ed is it al ar st to nt ng se ha as ou io le ve co me de " +
            "hi ri ro ic ne ea ra ce li ch ll be ma si om ur"),
        [KeyboardLayoutId.Russian] = Words(
            "ст но то на ен ов ни ра во ко ал ро по ер ос ка ре пр не го ет ли ле ол ла ва ан ит ел ор ть ом ак ой " +
            "от ес од ат ве им ам ин ед ас мо де ло за ди та ми ри ви ск об тв ль ся ем бо ия ег ру сл"),
        [KeyboardLayoutId.Hebrew] = Words(
            "ים ות של את וה הו ית יה לה מה אנ נו הי ול וי ני בי רי ור יו לי תי ונ מי כי אל על הא יש שה בה לא כל " +
            "ומ הם ער יל דו תו רו מו נה וב עו קו לו שי חו שו הת המ הל הש הב בל דה רה תה"),
    };

    private static readonly Dictionary<KeyboardLayoutId, Dictionary<char, double>> LogOdds = new()
    {
        [KeyboardLayoutId.English] = BuildLogOdds(new Dictionary<char, double>
        {
            ['e'] = 12.7, ['t'] = 9.1, ['a'] = 8.2, ['o'] = 7.5, ['i'] = 7.0, ['n'] = 6.7, ['s'] = 6.3, ['h'] = 6.1,
            ['r'] = 6.0, ['d'] = 4.3, ['l'] = 4.0, ['c'] = 2.8, ['u'] = 2.8, ['m'] = 2.4, ['w'] = 2.4, ['f'] = 2.2,
            ['g'] = 2.0, ['y'] = 2.0, ['p'] = 1.9, ['b'] = 1.5, ['v'] = 1.0, ['k'] = 0.8, ['j'] = 0.15, ['x'] = 0.15,
            ['q'] = 0.1, ['z'] = 0.07,
        }),
        [KeyboardLayoutId.Russian] = BuildLogOdds(new Dictionary<char, double>
        {
            ['о'] = 10.97, ['е'] = 8.45, ['а'] = 8.01, ['и'] = 7.35, ['н'] = 6.70, ['т'] = 6.26, ['с'] = 5.47,
            ['р'] = 4.73, ['в'] = 4.54, ['л'] = 4.40, ['к'] = 3.49, ['м'] = 3.21, ['д'] = 2.98, ['п'] = 2.81,
            ['у'] = 2.62, ['я'] = 2.01, ['ы'] = 1.90, ['ь'] = 1.74, ['г'] = 1.70, ['з'] = 1.65, ['б'] = 1.59,
            ['ч'] = 1.44, ['й'] = 1.21, ['х'] = 0.97, ['ж'] = 0.94, ['ш'] = 0.73, ['ю'] = 0.64, ['ц'] = 0.48,
            ['щ'] = 0.36, ['э'] = 0.32, ['ф'] = 0.26, ['ъ'] = 0.04, ['ё'] = 0.04,
        }),
        [KeyboardLayoutId.Hebrew] = BuildLogOdds(new Dictionary<char, double>
        {
            ['י'] = 11.1, ['ו'] = 10.4, ['ה'] = 9.1, ['ל'] = 7.4, ['א'] = 6.3, ['ר'] = 5.6, ['מ'] = 5.0, ['ת'] = 5.0,
            ['ב'] = 4.7, ['ש'] = 4.2, ['נ'] = 3.9, ['ע'] = 2.9, ['ם'] = 2.8, ['ד'] = 2.6, ['כ'] = 2.4, ['ח'] = 2.3,
            ['ק'] = 1.9, ['פ'] = 1.6, ['ן'] = 1.4, ['ט'] = 1.2, ['ג'] = 1.1, ['צ'] = 1.0, ['ס'] = 1.0, ['ז'] = 0.8,
            ['ך'] = 0.5, ['ף'] = 0.2, ['ץ'] = 0.2,
        }),
    };

    private static readonly Dictionary<KeyboardLayoutId, HashSet<string>> CommonWords = new()
    {
        [KeyboardLayoutId.English] = Words(
            "the be to of and a in that have i it for not on with he as you do at this but his by from they we say " +
            "her she or an will my one all would there their what so up out if about who get which go me when make " +
            "can like time no just him know take people into year your good some could them see other than then now " +
            "look only come its over think also back after use two how our work first well way even new want because " +
            "any these give day most us is are was were has had been am hello hi thanks thank please yes ok okay great " +
            "price free client ad ads campaign today tomorrow meeting call send email report budget project audience " +
            "leads lead target landing page offer"),
        [KeyboardLayoutId.Russian] = Words(
            "и в не на я что он с как а то все она так его но да ты к у же вы за бы по только ее мне было вот от меня " +
            "еще нет о из ему теперь когда даже ну ли если уже или ни быть был него до вас опять вам ведь там потом " +
            "себя ничего ей может они тут где есть надо ней для мы тебя их чем была сам без чего раз тоже себе под " +
            "будет тогда кто этот того потому этого какой совсем здесь этом один почти мой тем чтобы сейчас были " +
            "куда зачем всех никогда можно при два другой хоть после над больше тот через эти нас про всего них " +
            "какая много три эту моя хорошо свою этой перед лучше чуть том нельзя такой более всегда конечно между " +
            "привет пока спасибо пожалуйста дела слово день время работа клиент реклама цена сегодня завтра вчера " +
            "предложение текст бюджет кампания отчет таргет лид лиды звонок встреча договор оплата счет " +
            "сайт заявка заявки"),
        [KeyboardLayoutId.Hebrew] = Words(
            "של את על לא זה הוא היא אני אתה אנחנו הם הן יש אין כל גם מה מי איך למה כי אם או עם אבל רק עוד כמו היה " +
            "הייתה להיות אחד אחת שלום תודה בבקשה כן טוב יום היום מחר אתמול עכשיו פה שם זאת אלה הזה הזאת לך לי לו לה " +
            "לנו לכם שלי שלך שלו שלה אותו אותה יותר פחות מאוד הרבה קצת אפשר צריך רוצה יודע חושב אומר עושה בית עבודה " +
            "מחיר לקוח לקוחות פרסום קמפיין מודעה תור רופא דירה עורך דין חינם הנחה כולם לכולם ערב בוקר לילה נשמע בסדר " +
            "סבבה מתי איפה שבוע חודש שנה תקציב דוח פגישה שיחה קהל מודעות לידים ליד פרויקט אתר דף נחיתה " +
            "הצעה"),
    };

    private const string HebrewPrefixes = "הובלמשכ";
    private const string HebrewFinals = "םןץףך";
    private const string HebrewNonFinalsWithFinalForm = "מנצפכ";

    public static double Score(string text, KeyboardLayoutId language)
    {
        var odds = LogOdds[language];
        var words = CommonWords[language];
        var total = 0.0;
        var letters = 0;

        foreach (var token in Tokenize(text))
        {
            var lower = token.ToLowerInvariant();
            foreach (var c in lower)
            {
                letters++;
                total += odds.TryGetValue(c, out var value) ? value : ForeignLetterPenalty;
            }

            total += RulePenalty(lower, language);

            var bigrams = CommonBigrams[language];
            for (var i = 0; i < lower.Length - 1; i++)
            {
                if (bigrams.Contains(lower.Substring(i, 2)))
                {
                    total += CommonBigramBonus;
                }
            }

            if (IsCommonWord(lower, language, words))
            {
                total += DictionaryBonusPerLetter * lower.Length;
            }
        }

        return letters == 0 ? double.NegativeInfinity : total / letters;
    }

    private static double RulePenalty(string token, KeyboardLayoutId language)
    {
        var penalty = 0.0;
        switch (language)
        {
            case KeyboardLayoutId.Hebrew:
                for (var i = 0; i < token.Length - 1; i++)
                {
                    if (HebrewFinals.Contains(token[i]))
                    {
                        penalty -= 4.0;
                    }
                }

                if (token.Length > 1 && HebrewNonFinalsWithFinalForm.Contains(token[^1]))
                {
                    penalty -= 2.5;
                }

                break;
            case KeyboardLayoutId.Russian:
                if (token.Length >= 3 && !token.Any(c => "аеёиоуыэюя".Contains(c)))
                {
                    penalty -= 3.0;
                }

                if (token[0] is 'ь' or 'ъ' or 'ы')
                {
                    penalty -= 4.0;
                }

                for (var i = 0; i < token.Length - 1; i++)
                {
                    if (token[i] is 'ь' or 'ъ' && token[i + 1] is 'ь' or 'ъ' or 'ы')
                    {
                        penalty -= 3.0;
                    }
                }

                break;
            case KeyboardLayoutId.English:
                if (token.Length >= 3 && !token.Any(c => "aeiouy".Contains(c)))
                {
                    penalty -= 3.0;
                }

                break;
        }

        return penalty;
    }

    private static bool IsCommonWord(string token, KeyboardLayoutId language, HashSet<string> words)
    {
        if (words.Contains(token))
        {
            return true;
        }

        // Hebrew attaches prepositions/articles to the word: ה, ו, ב, ל, מ, ש, כ.
        return language == KeyboardLayoutId.Hebrew
            && token.Length > 2
            && HebrewPrefixes.Contains(token[0])
            && words.Contains(token[1..]);
    }

    private static IEnumerable<string> Tokenize(string text)
    {
        var start = -1;
        for (var i = 0; i <= text.Length; i++)
        {
            var isLetter = i < text.Length && char.IsLetter(text[i]);
            if (isLetter && start < 0)
            {
                start = i;
            }
            else if (!isLetter && start >= 0)
            {
                yield return text[start..i];
                start = -1;
            }
        }
    }

    private static Dictionary<char, double> BuildLogOdds(Dictionary<char, double> percentages)
    {
        var sum = percentages.Values.Sum();
        var uniform = 1.0 / percentages.Count;
        return percentages.ToDictionary(kv => kv.Key, kv => Math.Log(kv.Value / sum / uniform));
    }

    private static HashSet<string> Words(string list) =>
        new(list.Split(' ', StringSplitOptions.RemoveEmptyEntries), StringComparer.Ordinal);
}
