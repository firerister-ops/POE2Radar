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
        "G1_town" when !Known("G1_2") => "Выйти в Clearfell",
        "G1_8" or "G1_9" when key == null => "Победить босса и вернуться через выход",
        "G1_12" => "Три ритуала → Король → череп +30 духа",
        "G2_town" => Caravan(),
        "G2_5_2" => "Бивни и реликвия солнечного клана",
        "G2_4_1" => "Взять реликвию Кабалы → Затерянный город",
        "G2_6" when !Known("relics") => "Печати · обе реликвии на алтарь",
        "G2_8" when !Known("letter") => "Письмо для Шамбрин → Путь скорби",
        "G2_9_2" when !Known("sisters") => "Сёстры Гарухан +10% молнии → Торгул",
        "G3_town" when Known("doryani") => "Дориани → врата в акт IV",
        "G3_town" when Known("kopec") => "Временной портал → Утзаал",
        "G3_town" when Known("ZigguratDoorKey") || Known("queen") => "Идол → Альва → храм Копек",
        "G3_town" when Known("drain") => "Затопленный город → Вершина скверны",
        "G3_town" when Known("sanctum") => "Большое ядро → каналы Матлана",
        "G3_town" when Known("G3_6_2") => "Вернуться за большим ядром в святилище",
        "G3_town" => "Руины в джунглях → Заражённые пустоши",
        "G3_2_1" when Known("sanctum") => "Вернуться в руины к каналам Матлана",
        "G3_3" when key == "barrens" && !Known("silver") && !Known("QuadrillaSkillBook") => "Silverfist · книга +2 → пустоши",
        "G3_4" when !Known("SnakeLadyPotion") => "Забрать яд из сундука для Серви",
        "G3_6_1" when !Known("blackjaw") => "Ядра для дверей · лишнее → Blackjaw",
        "G3_6_2" when !Known("sanctum") => "Два генератора → Зикоатль → большое ядро",
        "G3_16" when !Known("sacrifice") => "Сердце и кинжал → жертвенный алтарь +2",
        "G4_town" => Kingsmarch(),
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
        "G6_town" => "Незнакомец → Corrupted Expanse",
        "G6_1" when key == "oriana" => "Незнакомец → сон Орианы",
        "G6_2" or "G6_3" or "G6_4" when key == null => "Открыть кокон → поговорить → вернуться",
        "G6_2" or "G6_3" or "G6_4" when key?.StartsWith("cocoon") == true => "Победить босса → открыть кокон → поговорить",
        "G6_5" when Known("fractured") => "Ориана · поднять и использовать книгу +2 → выход",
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
        if (!Known("tujen") && !Known("BlindBeastSkillBook")) return "Туджен · книга +2 → Око Хинекоры";
        if (!Known("G4_4_3")) return "Око Хинекоры → испытание предков";
        if (!Known("siren")) return "Whakapanu · акула и сирена";
        if (!Known("prisoner")) return "Тюрьма → одиночное заключение";
        return Known("shrike") ? "Арастас → раскопки" : "Остров Шрайк";
    }

    private string? Hideaway()
    {
        bool life = Known("G5_3_1") && !Known("vial");
        bool book = Known("G5_6") && !Known("veronica");
        if (life && book) return "Elwynian · флакон +5% HP → Cedrus · книга +2";
        if (life) return "Elwynian → выпить Mysterious Vial · +5% HP";
        if (book) return "Вероника → Cedrus → использовать книгу +2";
        return !Known("G5_2") ? "Cedrus → трущобы Теополиса" : null;
    }
}
