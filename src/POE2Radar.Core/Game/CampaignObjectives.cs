namespace POE2Radar.Core.Game;

public sealed partial class CampaignGuide
{
    // Display in the existing objective field. A hint without a measured target has no route ID.
    public string? ObjectiveText { get; private set; }
    private readonly HashSet<string> _held = new();

    public void ObserveItems(IEnumerable<string> items)
    {
        if (!_inArea) return;
        _held.Clear();
        _held.UnionWith(items);
        _items.UnionWith(_held);
        // Reaching Kaimana on the island does not prove a hand-in. An actual fin in
        // Kingsmarch reopens this leg once per visit, including after a saved approach.
        if (_area == "G4_town" && _held.Contains("GreatWhiteOneDrop") && _legs.Add("local/fin"))
            _reached.Remove("kaimana");
        // The heart can leave the bag before the dagger appears. Retire only
        // the direction after seeing both items and then neither, never grant +2.
        if (_area == "G3_16" && _items.Contains("SacrificialHeart") && _items.Contains("AggoratDagger"))
        {
            if (_held.Contains("SacrificialHeart") || _held.Contains("AggoratDagger"))
            {
                if (_reached.Remove("sacrifice") && _current?.Rule.Key == "chambers") _current = null;
            }
            else
            {
                _reached.Add("sacrifice");
                if (_nearby?.Rule.Key is "dagger" or "sacrifice") _nearby = null;
            }
        }
        if (_held.Contains("MastodonTusks")) _passed.Add("tusks");
        if (_held.Contains("EssenceOfTheWaterGod")) _passed.UnionWith(["keth", "water"]);
        if (_held.Contains("VaalSoulGem")) _passed.UnionWith(["core", "sanctum", "barrens"]);
        for (int i = 1; i <= 4; i++)
            if (_held.Contains("DominusBust" + i)) _passed.Add("bust" + i);
        if (_current is { } goal && !goal.Rule.Needs.All(Eligible)) _current = null;
        SaveProgress();
    }

    private string? Describe(Rule? rule)
    {
        var hint = rule?.Hint ?? AreaHint(rule?.Key);
        string? use = null;
        foreach (var item in _held)
        {
            use = item switch
            {
                "ManorGargoyleDrop" => "Применить награду +20 HP",
                "QuadrillaSkillBook" or "BlindBeastSkillBook" or "DwarvenPipeBossSkillBook" => "Использовать книгу +2",
                "SnakeLadyPotionConsumable" => "Выпить снадобье Серви",
                "SpiritDraught2" => "Разбить череп +30 духа",
                "SpiritDraught3" => "Разбить череп +40 духа",
                "KaomTotem" => "Применить урок Каома",
                _ => null
            };
            if (use != null) break;
        }
        return use == null ? hint : hint == null ? use : use + " · " + hint;
    }

    private string? AreaHint(string? key) => _area switch
    {
        "G1_town" when Known("count") => "Незнакомец → акт II",
        "G1_town" when Known("Lute") && !Known("una") => "Уна · отдать лютню → книга +2",
        "G1_town" when Known("rust") && !Known("tree") => "Ренли → Уна → дерево в Грелвуде",
        "G1_town" when Known("G1_15") => "После Графа → Незнакомец → акт II",
        "G1_town" when Known("G1_13_1") => "Огам → деревня → поместье",
        "G1_town" when Known("mists") => "Охотничьи угодья → фермы Огама",
        "G1_town" when Known("G1_11") => "Охотничьи угодья → Freythorn · +30 духа",
        "G1_town" when Known("draven") && !Known("asinia") => "Кладбище → гробница Азинии → ворота",
        "G1_town" when Known("asinia") && !Known("draven") => "Кладбище → мавзолей Дрейвена → ворота",
        "G1_town" when Known("G1_7") => "Кладбище → мавзолей и гробница → ворота",
        "G1_town" when Known("tree") => "Грелвуд → Мрачная чаща",
        "G1_town" when Known("G1_4") => "Грелвуд → Красная долина → Ржавый король",
        "G1_town" => "Выйти в Clearfell",
        "G1_5" when Known("rust") => "Забрать шипы → Ренли в лагере",
        "G1_5" when key == null => "Найти квестовые объекты → Ржавый король",
        "G1_8" when Known("draven") => "Выход из мавзолея → кладбище",
        "G1_9" when Known("asinia") => "Выход из гробницы → кладбище",
        "G1_8" or "G1_9" when key == null => "Победить босса и вернуться через выход",
        "G1_12" => "Три ритуала → Король → череп +30 духа",
        "G2_town" => Caravan(),
        "G2_3a" => "Вернуться в караван → каменоломня Маудун",
        "G2_10_2" when _passed.Contains("rudja") => "Освободить Рису → караван",
        "G2_10_2" when key == null => "Руджа → освободить Рису → караван",
        "G2_3" when key == null => "Ворота Халани → караван → Земли мастодонтов",
        "G2_13" => "Испытание Сехем · барья Балбалы для восхождения",
        "G2_7" when _passed.Contains("ruby") => "Забрать огненный рубин → караван",
        "G2_7" when key == null => "Залмарат → забрать огненный рубин",
        "G2_5_2" => "Бивни и реликвия солнечного клана",
        "G2_4_1" => "Взять реликвию Кабалы → Затерянный город",
        "G2_6" when !Known("relics") => "Печати · обе реликвии на алтарь",
        "G2_8" when !Known("letter") => "Письмо для Шамбрин → Путь скорби",
        "G2_9_2" when !Known("sisters") => "Сёстры Гарухан +10% молнии → Торгул",
        "G3_10_Airlock" or "G3_10" => "Испытание Хаоса · ультиматум для восхождения",
        "G3_town" when Known("doryani") => "Дориани → врата в акт IV",
        "G3_town" when Known("kopec") => "Временной портал → Утзаал",
        "G3_town" when Known("ZigguratDoorKey") || Known("queen") => "Идол → Альва → храм Копек",
        "G3_town" when Known("drain") => "Затопленный город → Вершина скверны",
        "G3_town" when Known("sanctum") => "Большое ядро → каналы Матлана",
        "G3_town" when _origin == "G3_6_1" => "Вернуться в Машинариум Джиквани",
        "G3_town" when _origin == "G3_4" && !Known("SnakeLadyPotion") => "Вернуться в склепы за ядом для Серви",
        "G3_town" when Known("G3_6_2") => "Вернуться за большим ядром в святилище",
        "G3_town" => "Руины в джунглях → Заражённые пустоши",
        "G3_2_1" when Known("sanctum") => "Вернуться в руины к каналам Матлана",
        "G3_3" when key == "barrens" && !Known("silver") && !Known("QuadrillaSkillBook") => "Silverfist · книга +2 → пустоши",
        "G3_4" when !Known("SnakeLadyPotion") => "Забрать яд из сундука для Серви",
        "G3_6_1" when !Known("blackjaw") => "Ядра для дверей · лишнее → Blackjaw",
        "G3_6_2" when !Known("sanctum") => "Два генератора → Зикоатль → большое ядро",
        "G3_16" when !Known("sacrifice") => "Сердце и кинжал → жертвенный алтарь +2",
        "G4_town" when !Known("G_Endgame_Town") => Kingsmarch(),
        "G4_1_1" or "G4_1_2" => "Необязательная ветка · Кингсмарш → " + Kingsmarch(),
        "G4_2_1" when Known("G4_2_2") => Kingsmarch(),
        "G4_3_2" when _passed.Contains("siren") => "Вернуться в Кингсмарш",
        "G4_3_2" when key == null => "Сирена → вернуться в Кингсмарш",
        "G4_4_1" when Known("navali") && Known("G4_4_3") => Kingsmarch(),
        "G4_11_2" when Known("tribe") => "После боя → Кингсмарш → Ориат",
        "G4_2_2" when Known("BlindBeastSkillBook") || Known("tujen") => Kingsmarch(),
        "G4_2_2" when Known("JourneyEndAfflictionDemonBoss") => "Туджен · забрать и применить книгу +2",
        "G4_2_2" => "Dark Mists → Омнифобия → Туджен",
        "G4_4_1" when !Known("navali") => "Дар Навали +5% маны → Залы мёртвых",
        "G4_4_2" => "Три татуировки → Яма → испытание предков",
        "G4_4_3" => "Завершить испытание → применить книгу +2",
        "G4_5_1" or "G4_5_2" when !Known("chapel") => "Ключ от часовни → Богиня правосудия +30%",
        "G4_8a" => "Три компонента → открыть проход Арастас",
        "G5_town" => Hideaway(),
        "G5_2" => "Пройти трущобы к цистернам",
        "G5_3_1" => "Уничтожить гнёзда на колесе → Elwynian · +5% HP",
        "G5_5" when !Known("G5_6") => "Большая арена → Тракс → Вероника",
        "G5_5" => "Пантеон → храм Иннокентия",
        "G5_6" => "Тракс → забрать Веронику для Cedrus",
        "G5_8_2" => "Сердце → босс → разбить череп +40 духа",
        "G5_4" => "Армандо → использовать книгу +2",
        "G5_11" when key == "dining" => "Установить четыре бюста → Сиро",
        "G5_11" when key == null => "Найти бюсты · осталось " + Enumerable.Range(1,4).Count(i => !Known("bust" + i)),
        "G6_town" when Known("G6_6_1") => "Вернуться к Зверю через портал или путевую точку",
        "G6_town" when _legs.Contains("dreamMentor") => "Выход в Corrupted Expanse",
        "G6_town" => "Незнакомец → Corrupted Expanse",
        "G6_1" when key == "oriana" => "Незнакомец → сон Орианы",
        "G6_2" or "G6_3" or "G6_4" when key == null => "Открыть кокон → поговорить → вернуться",
        "G6_2" or "G6_3" or "G6_4" when key?.StartsWith("cocoon") == true => "Победить босса → открыть кокон → поговорить",
        "G6_5" when Known("fractured") => "Ориана · поднять и использовать книгу +2 → выход",
        "G6_6_2" when _passed.Contains("beast") => "Убежище Зиккурата → Дориани · книга +2",
        "G6_6_2" when Known("beast") => "После Зверя → убежище Зиккурата → Дориани",
        "G_Endgame_Town" when Known("G6_6_2") && !Known("finalBook") => "Дориани · взять и использовать книгу +2",
        _ => null
    };

    private string Caravan()
    {
        var next = Known("jamanra") ? "Незнакомец → Асала → акт III"
            : Known("torgul") ? "Дредноут"
            : Known("ruby") ? "Зарка → рог → Дешар"
            : Known("water") ? "Зарка → Долина титанов"
            : Known("tusks") ? "Кет"
            : Known("tower") ? "Земли мастодонтов"
            : Known("rudja") ? "Рису → Путь предателя"
            : "Асала → каменоломня Маудун";
        return Known("G2_8") && !Known("G2_12") ? "Письмо → Шамбрин · книга +2 → " + next : next;
    }

    private string Kingsmarch()
    {
        if (Known("tribe")) return Known("GreatWhiteOneDrop") && !Known("kaimana") && !Known("KaomTotem")
            ? "Каймана · обменять плавник → Ориат" : "Отплыть в Ориат";
        if (Known("benedictus")) return "Нгакану → Сердце племени";
        if (!Known("G4_2_2")) return "Kedge Bay → Journey’s End · Dark Mists";
        if (DarkMistsPending) return "Вернуться в Journey’s End → Dark Mists → Туджен";
        if (!Known("tujen") && !Known("BlindBeastSkillBook")) return "Туджен · книга +2 → Око Хинекоры";
        if (!Known("G4_4_3")) return "Око Хинекоры → испытание предков";
        if (!Known("siren")) return "Whakapanu · акула и сирена";
        if (!Known("prisoner")) return "Тюрьма → одиночное заключение";
        return Known("shrike") ? "Арастас → раскопки" : "Остров Шрайк";
    }

    private string? Hideaway()
    {
        // A recording may start beyond the missing Cisterns and Grand Arena segment.
        // Remind on a natural return, without claiming either reward or targeting an NPC.
        bool late = _visited.Overlaps(["G5_7", "G5_8_1", "G5_8_2", "G5_9", "G5_10", "G5_11",
            "G5_12", "G5_13", "G5_14", "G5_15", "G5_16"]);
        if (late && !Known("G5_3_1") && !Known("G5_6"))
            return "Проверить колесо в цистернах · флакон +5% HP и книгу +2 за Веронику";
        bool life = Known("G5_3_1") && !Known("vial");
        bool book = Known("G5_6") && !Known("veronica");
        if (life && book) return "Elwynian · флакон +5% HP → Cedrus · книга +2";
        if (life) return "Elwynian → выпить Mysterious Vial · +5% HP";
        if (book) return "Вероника → Cedrus → использовать книгу +2";
        if (late && !Known("G5_3_1")) return "Проверить колесо в цистернах · флакон +5% HP";
        if (late && !Known("G5_6")) return "Проверить Веронику · книга +2 у Cedrus";
        return !late && !Known("G5_2") ? "Cedrus → трущобы Теополиса" : null;
    }
}
