using Vec = System.Numerics.Vector2;

namespace POE2Radar.Core.Game;

/// <summary>Provisional directions. Reaching a waypoint is not proof of quest completion.</summary>
public sealed partial class CampaignGuide
{
    private sealed record Rule(string Area, string Destination, int Stage, string[] Needs,
        string Key, string Selector, string Match, string? Hint = null);
    private sealed record Goal(Rule Rule, string Id, Vec Grid, uint EntityId = 0);
    private readonly Dictionary<string, Rule[]> _areas;
    private readonly HashSet<string> _passed = new();
    private readonly HashSet<string> _reached = new();
    private readonly HashSet<string> _visited = new();
    private readonly HashSet<string> _items = new();
    private bool Known(string key) => _passed.Contains(key) || _reached.Contains(key)
        || _visited.Contains(key) || _items.Contains(key);
    private readonly HashSet<string> _tileNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Goal> _choices = new();
    private string _area = "";
    private uint _instance;
    private bool _inArea;
    private Rule[] _rules = [];
    private Goal? _current;
    private Goal? _nearby;
    private Rule? _pendingTransition;
    private readonly string? _progressDirectory;
    private string _character = "", _league = "";
    private CampaignProgressFile? _progressFile;
    private volatile bool _suppressed;
    private const float Near = 17; // half diagonal of a 23x23 tile, in grid cells

    public CampaignGuide(string? progressDirectory = null)
    {
        _progressDirectory = progressDirectory;
        var asm = typeof(CampaignGuide).Assembly;
        using var stream = asm.GetManifestResourceStream(asm.GetManifestResourceNames()
            .Single(s => s.EndsWith(".campaign.csv", StringComparison.Ordinal)))!;
        using var reader = new StreamReader(stream);
        var rules = new List<Rule>();
        reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            // Generated simple table. No commas or quotes in the seven tokens.
            var f = line.Split(',');
            if (f.Length != 7 || line.Contains('"')) throw new InvalidDataException(line);
            rules.Add(new(f[0], f[1], int.Parse(f[2]), f[3].Split(' ', StringSplitOptions.RemoveEmptyEntries),
                f[4], f[5], f[6]));
        }
        using var bonus = new StreamReader(asm.GetManifestResourceStream(asm.GetManifestResourceNames()
            .Single(s => s.EndsWith(".objectives.csv", StringComparison.Ordinal)))!);
        bonus.ReadLine();
        while (bonus.ReadLine() is { } line)
        {
            var f = line.Split(',');
            if (f.Length != 7) throw new InvalidDataException(line);
            rules.Add(new(f[0], f[1], 0, f[3].Split(' ', StringSplitOptions.RemoveEmptyEntries),
                f[2], f[4], f[5], f[6]));
        }
        _areas = rules.GroupBy(r => r.Area).ToDictionary(g => g.Key, g => g.ToArray());
    }

    internal string Character => _character;
    public bool IsCampaign => _inArea && CampaignArea(_area);
    private static bool CampaignArea(string area) => area is "G_Endgame_Town" or ['G', >= '1' and <= '6', '_', ..];

    public bool Active => _inArea && _rules.Length > 0 && (_progressDirectory is null || _character.Length > 0);
    private string? Rescue => _area switch
    {
        "G6_2" => "AsalaDreamRescue", "G6_3" => "DoryaniDreamRescue",
        "G6_4" => "TavakaiDreamRescue", _ => null
    };
    public bool UsesEntities => Active && (Rescue != null || _rules.Any(r => r.Selector == "entity"));
    public bool WantsEntity(string metadata)
    {
        foreach (var rule in _rules)
            if (rule.Selector == "entity" && MetadataMatches(rule, metadata)) return true;
        return Rescue is { } rescue && NameMatches(metadata, rescue);
    }

    public void Suppress() => _suppressed = true;
    public bool WantsTile(string path) => _tileNames.Contains(Path.GetFileNameWithoutExtension(path));

    // Called with the live character identity before entering/advancing a zone.
    public bool SelectCharacter(string character, string league)
    {
        if (string.IsNullOrEmpty(character) || string.IsNullOrEmpty(league))
        {
            Enter("", 0);
            return false;
        }
        if (_character == character && _league == league) return true;
        SaveProgress();
        _character = character;
        _league = league;
        _passed.Clear();
        _reached.Clear();
        _visited.Clear();
        _items.Clear();
        _held.Clear();
        ObjectiveText = null;
        _nearby = null;
        _area = "";
        _instance = 0;
        _inArea = false;
        _rules = [];
        _current = null;
        _pendingTransition = null;
        _choices.Clear();
        _tileNames.Clear();
        _suppressed = false;
        _progressFile = _progressDirectory is null ? null : new(_progressDirectory, character, league);
        try
        {
            if (_progressFile?.Load() is { } saved)
            {
                _passed.UnionWith(saved.Passed);
                if (saved.Reached is null)
                {
                    if (saved.Area is "G3_3" or "G3_2_1" or "G3_6_1" or "G3_6_2" or "G3_town")
                        _passed.ExceptWith(["core", "sanctum"]);
                    if (saved.Area is "G1_7" or "G1_8" or "G1_9" or "G1_town" && !_passed.Contains("gate"))
                        _passed.ExceptWith(["mausoleum", "tomb", "draven", "asinia"]);
                    // Legacy saves inferred rescues from a selected exit. Recheck ambiguous dreams.
                    if (saved.Area is not ("G6_5" or "G6_6_1" or "G6_6_2" or "G_Endgame_Town"))
                        _passed.ExceptWith(["asala", "tavakai", "thaumaturge", "cocoon1", "cocoon2", "cocoon3"]);
                }
                _reached.UnionWith(saved.Reached ?? []);
                _visited.UnionWith(saved.Visited ?? []);
                _items.UnionWith(saved.Items ?? []);
                _area = saved.Area;
                _rules = _areas.GetValueOrDefault(_area) ?? [];
                if (saved.Reached != null || _area != "G6_1")
                    _pendingTransition = _rules.FirstOrDefault(r => r.Key == saved.Pending);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            Console.Error.WriteLine($"Campaign progress load failed: {ex.Message}");
        }
        return true;
    }

    private void SaveProgress()
    {
        if (_progressFile is null) return;
        try
        {
            _progressFile.Save(new CampaignProgress
            {
                Character = _character, League = _league, Area = _area,
                Pending = (_current?.Rule ?? _pendingTransition)?.Key,
                Passed = _passed.Order(StringComparer.Ordinal).ToArray(),
                Reached = _reached.Order(StringComparer.Ordinal).ToArray(),
                Visited = _visited.Order(StringComparer.Ordinal).ToArray(),
                Items = _items.Order(StringComparer.Ordinal).ToArray()
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Campaign progress save failed: {ex.Message}");
        }
    }

    // Explicit objective observations can override the provisional traversal history.
    public void SetProgress(string key, bool passed)
    {
        if (passed) _passed.Add(key);
        else { _passed.Remove(key); _reached.Remove(key); }
        _current = null;
        _pendingTransition = null;
        SaveProgress();
    }

    public void Enter(string area, uint instance)
    {
        // A loading/login snapshot hides the line but preserves the previous leg until
        // the next real area establishes whether its intended transition was traversed.
        if (string.IsNullOrEmpty(area)) { _inArea = false; _tileNames.Clear(); return; }
        if (_inArea && _area == area && _instance == instance) return;
        var previous = _current?.Rule ?? _pendingTransition;
        if (_area == area) _current = null;
        // An ordinary exit is reusable. Choosing a transition never proves a rescue.
        // Old saves may still contain permanent flags for these one-way directions.
        _areas.TryGetValue(area, out var returning);
        if (returning != null)
            foreach (var r in returning)
                if (r.Hint == null && r.Destination != area && !returning.Any(next => next.Needs.Contains(r.Key))
                    && r.Key is not ("mausoleum" or "tomb" or "cocoon1" or "cocoon2" or "cocoon3" or "sanctum"))
                    _passed.Remove(r.Key);

        if (CampaignArea(area)) _visited.Add(area);
        if (area == "G1_town" && Known("rust")) _passed.Add("spikes");
        if (area == "G1_7")
        {
            if (Known("mausoleumExit")) _passed.Add("draven");
            if (Known("tombExit")) _passed.Add("asinia");
        }
        if (area == "G1_8" && !Known("mausoleumExit")) _reached.Remove("mausoleum");
        if (area == "G1_9" && !Known("tombExit")) _reached.Remove("tomb");
        if (area == "G3_2_1") _passed.Add("barrens");
        if (area == "G3_6_2" && !Known("sanctum")) _reached.Remove("core");
        if (area == "G3_2_2" || Known("VaalSoulGem") || _passed.Contains("core"))
            _passed.UnionWith(["barrens", "sanctum"]);
        if (area == "G6_1")
        {
            if (Known("cocoon1")) _passed.Add("asala");
            if (Known("cocoon2")) _passed.Add("thaumaturge");
            if (Known("cocoon3")) _passed.Add("tavakai");
        }
        if (area is "G6_5" or "G6_6_1" or "G6_6_2" or "G_Endgame_Town")
            _passed.UnionWith(["asala", "thaumaturge", "tavakai"]);
        _held.Clear();
        _nearby = null;
        _area = area;
        _instance = instance;
        _inArea = true;
        _rules = returning ?? [];
        _suppressed = false;
        _current = null;
        _pendingTransition = previous?.Area == area && !_passed.Contains(previous.Key) ? previous : null;
        _tileNames.Clear();
        foreach (var r in _rules)
            if (r.Selector == "tile") _tileNames.Add(r.Match);
        SaveProgress();
    }

    private static bool TileMatches(Rule rule, Poe2Live.Landmark mark) => rule.Selector switch
    {
        "tile" => string.Equals(Path.GetFileNameWithoutExtension(mark.Path), rule.Match, StringComparison.OrdinalIgnoreCase),
        "label" => string.Equals(mark.CuratedName, rule.Match, StringComparison.OrdinalIgnoreCase),
        _ => false
    };

    public string? Next(Vec player, IReadOnlyList<Poe2Live.Landmark> marks,
                        IReadOnlyList<Poe2Live.EntityDot> entities)
    {
        ObjectiveText = null;
        if (!IsCampaign || _suppressed || player == Vec.Zero || (_progressDirectory != null && _character.Length == 0))
            return null;
        if (Rescue is { } rescue && entities.Any(e => NameMatches(e.Metadata, rescue)
                && Vec.DistanceSquared(e.Grid, player) <= Near * Near))
        {
            _passed.Add(_rules.Single(r => r.Destination == "G6_1").Key);
            _reached.Add(_rules.Single(r => r.Destination == _area).Key);
            _current = null;
        }
        var result = NextGoal(player, marks, entities);
        if (_nearby != null && (Vec.DistanceSquared(_nearby.Grid, player) > Near * Near ||
            !_nearby.Rule.Needs.All(Eligible))) _nearby = null;
        ObjectiveText = Describe(_nearby?.Rule ?? _current?.Rule);
        SaveProgress();
        return result;
    }

    private string? NextGoal(Vec player, IReadOnlyList<Poe2Live.Landmark> marks,
                             IReadOnlyList<Poe2Live.EntityDot> entities)
    {
        if (_rules.Length == 0) return null;
        // Freeze the chosen cluster until reached. Do not select by distance every tick.
        if (_current is { } selected && (Done(selected.Rule) || !selected.Rule.Needs.All(Eligible)))
            _current = null;
        if (_current != null && _current.Rule.Hint == null && entities.Count != 0 &&
            _rules.Any(r => r.Hint != null && r.Selector == "entity" && !Done(r)
                && r.Needs.All(Eligible) && entities.Any(e => Matches(r, e))))
            _current = null;
        if (_current is { } current)
        {
            if (current.Rule.Selector == "entity")
            {
                var found = false;
                foreach (var e in entities)
                {
                    if (e.Id != current.EntityId || !Matches(current.Rule, e)) continue;
                    if (current.Rule.Hint != null && Vec.DistanceSquared(e.Grid, player) <= Near * Near)
                    {
                        _reached.Add(current.Rule.Key);
                        _nearby = current with { Grid = e.Grid };
                    }
                    else if (current.Rule.Hint == null && (e.IconComplete || e.Opened)) _passed.Add(current.Rule.Key);
                    else found = true;
                    break;
                }
                if (found) return current.Id;
                _current = null;
            }
            else if ((current.Rule.Area == current.Rule.Destination || current.Rule.Key is "mausoleum" or "tomb") &&
                     Vec.DistanceSquared(player, current.Grid) <= Near * Near)
            {
                // Local waypoint reached. Quest/reward state remains unknown.
                _reached.Add(current.Rule.Key);
                if (current.Rule.Hint != null) _nearby = current;
                if (current.Rule.Key.StartsWith("totems/") && TrialsVisited()) _reached.Add("totems");
                _current = null;
            }
            else
            {
                foreach (var m in marks)
                    if (m.Center == current.Grid && TileMatches(current.Rule, m)) return current.Id;
                _current = null;
            }
        }

        // Resolve completed objects first so the final interaction can expose the next stage on this tick.
        foreach (var r in _rules)
        {
            if (r.Hint != null || r.Selector != "entity" || _passed.Contains(r.Key)) continue;
            foreach (var e in entities)
                if ((e.Opened || e.IconComplete) && Matches(r, e)) { _passed.Add(r.Key); break; }
        }
        _choices.Clear();
        int stage = int.MaxValue;
        foreach (var r in _rules)
        {
            if (Done(r) || r.Stage > stage || !r.Needs.All(Eligible)) continue;
            // An unobserved bonus must never mask a real story target.
            int before = _choices.Count;
            if (r.Selector == "entity")
            {
                foreach (var e in entities)
                {
                    if (!Matches(r,e)) continue;
                    _choices.Add(new(r, "e:" + e.Id, e.Grid, e.Id));
                }
            }
            else
            {
                if (r.Key == "totems")
                {
                    // All three Halls entrances share a label. Rebind by ordinal only within this instance.
                    var trials = marks.Where(m => TileMatches(r, m)).OrderBy(m => m.Center.X)
                        .ThenBy(m => m.Center.Y).ToArray();
                    if (trials.Length == 3)
                        for (int i = 0; i < trials.Length; i++)
                        {
                            var trial = r with { Key = TrialKey(i) };
                            if (!Done(trial)) _choices.Add(new(trial, "t:" + trials[i].Key, trials[i].Center));
                        }
                }
                else foreach (var m in marks)
                    if (TileMatches(r,m)) _choices.Add(new(r, "t:" + m.Key, m.Center));
            }
            if (_choices.Count == before)
            {
                if (r.Hint == null && r.Stage < stage) { _choices.Clear(); stage = r.Stage; }
                continue;
            }
            if (r.Stage < stage) { _choices.RemoveRange(0, before); stage = r.Stage; }
        }
        _current = _choices.Where(g => g.Rule.Key == _pendingTransition?.Key)
            .MinBy(g => Vec.DistanceSquared(player, g.Grid)) ?? ChooseFirst(player, marks);
        if (_current is not null) _pendingTransition = null;
        return _current?.Id;
    }

    // At most four parallel objectives in the catalog. For a complete local set,
    // enumerate orders through the remaining goals and on to the next exit.
    // These are grid distances; only the chosen leg is sent to the native A* worker.
    private Goal? ChooseFirst(Vec player, IReadOnlyList<Poe2Live.Landmark> marks)
    {
        if (_choices.Count == 0) return null;
        if (_choices.Count == 1) return _choices[0];
        var keys = _choices.Select(g => g.Rule.Key).ToHashSet();
        if (keys.Count != _choices.Count || keys.Count > 4)
            return _choices.MinBy(c => Vec.DistanceSquared(player, c.Grid));
        var exit = _rules.FirstOrDefault(r => r.Needs.Length > 0 &&
            r.Needs.Any(keys.Contains) && r.Needs.All(k => keys.Contains(k) || Known(k)));
        if (exit == null && _choices.All(g => g.Rule.Hint != null))
            exit = _rules.FirstOrDefault(r => r.Hint == null && !Done(r) && r.Needs.All(Eligible));
        Vec? end = null;
        if (exit != null)
            foreach (var m in marks)
                if (TileMatches(exit, m)) { end = m.Center; break; }
        float Cost(Vec from, int remaining)
        {
            if (remaining == 0) return end is Vec last ? Vec.Distance(from, last) : 0;
            var best = float.PositiveInfinity;
            for (int i = 0; i < _choices.Count; i++)
            {
                if ((remaining & (1 << i)) == 0) continue;
                Vec next = _choices[i].Grid;
                best = Math.Min(best, Vec.Distance(from, next) + Cost(next, remaining ^ (1 << i)));
            }
            return best;
        }
        int mask = (1 << _choices.Count) - 1;
        return _choices[Enumerable.Range(0, _choices.Count).MinBy(i =>
            (Vec.Distance(player, _choices[i].Grid) + Cost(_choices[i].Grid, mask ^ (1 << i)),
             Vec.DistanceSquared(player, _choices[i].Grid)))];
    }

    private static bool Matches(Rule r, Poe2Live.EntityDot e)
        => MetadataMatches(r, e.Metadata);

    private string TrialKey(int i) => $"totems/{_instance}/{i}";
    private bool TrialsVisited() => Enumerable.Range(0, 3).All(i => Known(TrialKey(i)));

    private bool Done(Rule rule) => rule.Key switch
    {
        "barrens" or "wetlands" => Known("sanctum"),
        _ => Known(rule.Key)
    };
    private bool Eligible(string key) => key.StartsWith('!') ? !Known(key[1..]) : Known(key);

    private static bool MetadataMatches(Rule r, string metadata)
        => r.Match.Contains('|') ? r.Match.Split('|').Any(name => NameMatches(metadata, name))
            : NameMatches(metadata, r.Match);

    private static bool NameMatches(string metadata, string name)
    {
        var stem = Path.GetFileName(metadata.AsSpan());
        int instance = stem.IndexOf('@');
        if (instance >= 0) stem = stem[..instance];
        return stem.Equals(name.AsSpan(), StringComparison.OrdinalIgnoreCase);
    }
}
