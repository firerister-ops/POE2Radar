using Vec = System.Numerics.Vector2;

namespace POE2Radar.Core.Game;

/// <summary>Session-local directions only. Reaching a waypoint is not proof of quest completion.</summary>
public sealed class CampaignGuide
{
    private sealed record Rule(string Area, string Destination, int Stage, string[] Needs,
        string Key, string Selector, string Match);
    private sealed record Goal(Rule Rule, string Id, Vec Grid, uint EntityId = 0);
    private readonly Dictionary<string, Rule[]> _areas;
    private readonly HashSet<string> _passed = new();
    private readonly HashSet<string> _tileNames = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<Goal> _choices = new();
    private string _area = "";
    private uint _instance;
    private bool _inArea;
    private Rule[] _rules = [];
    private Goal? _current;
    private volatile bool _suppressed;
    private const float Near = 17; // half diagonal of a 23x23 tile, in grid cells

    public CampaignGuide()
    {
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
        _areas = rules.GroupBy(r => r.Area).ToDictionary(g => g.Key, g => g.ToArray());
    }

    public bool Active => _inArea && _rules.Length > 0;
    public void Suppress() => _suppressed = true;
    public bool WantsTile(string path) => _tileNames.Contains(Path.GetFileNameWithoutExtension(path));

    // Explicit objective observations can override the provisional traversal history.
    public void SetProgress(string key, bool passed)
    {
        if (passed) _passed.Add(key);
        else _passed.Remove(key);
        _current = null;
    }

    public void Enter(string area, uint instance)
    {
        // A loading/login snapshot hides the line but preserves the previous leg until
        // the next real area establishes whether its intended transition was traversed.
        if (string.IsNullOrEmpty(area)) { _inArea = false; _tileNames.Clear(); return; }
        if (_inArea && _area == area && _instance == instance) return;
        if (_area == area) _current = null;
        // Barrens records entry; Sanctum records the later core traversal. Other
        // branch keys with dependents wait for their inner return goal, including town detours.
        if (_current is { } old && old.Rule.Destination == area && old.Rule.Area != area && old.Rule.Key != "sanctum" &&
            (!_rules.Any(next => next.Needs.Contains(old.Rule.Key)) || old.Rule.Key == "barrens"))
            _passed.Add(old.Rule.Key);
        if (_area == "G1_5" && area == "G1_town" && _passed.Contains("rust")) _passed.Add("spikes");
        if (_area == "G3_6_2" && _passed.Contains("core")) _passed.Add("sanctum");
        if (_areas.TryGetValue(area, out var returning))
        {
            foreach (var r in returning)
                if (r.Destination != area && _areas.TryGetValue(r.Destination, out var innerRules) &&
                    innerRules.Any(inner => _passed.Contains(inner.Key) && inner.Destination == area))
                    _passed.Add(r.Key);
        }
        _area = area;
        _instance = instance;
        _inArea = true;
        _rules = returning ?? [];
        _suppressed = false;
        _current = null;
        _tileNames.Clear();
        foreach (var r in _rules)
            if (r.Selector == "tile") _tileNames.Add(r.Match);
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
        if (!Active || _suppressed || player == Vec.Zero) return null;
        // Freeze the chosen cluster until reached. Do not select by distance every tick.
        if (_current is { } current)
        {
            if (current.Rule.Selector == "entity")
            {
                var found = false;
                foreach (var e in entities)
                {
                    if (e.Id != current.EntityId || !Matches(current.Rule, e)) continue;
                    if (e.IconComplete || e.Opened) _passed.Add(current.Rule.Key);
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
                _passed.Add(current.Rule.Key);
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
            if (r.Selector != "entity" || _passed.Contains(r.Key)) continue;
            foreach (var e in entities)
                if ((e.Opened || e.IconComplete) && Matches(r, e)) { _passed.Add(r.Key); break; }
        }
        _choices.Clear();
        int stage = int.MaxValue;
        foreach (var r in _rules)
        {
            if (_passed.Contains(r.Key) || r.Stage > stage || !r.Needs.All(_passed.Contains)) continue;
            if (r.Stage < stage) { _choices.Clear(); stage = r.Stage; }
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
                foreach (var m in marks)
                    if (TileMatches(r,m)) _choices.Add(new(r, "t:" + m.Key, m.Center));
            }
        }
        _current = ChooseFirst(player, marks);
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
            r.Needs.Any(keys.Contains) && r.Needs.All(k => keys.Contains(k) || _passed.Contains(k)));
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
        => e.Metadata.Length > r.Match.Length && e.Metadata[^(r.Match.Length + 1)] == '/' &&
           e.Metadata.EndsWith(r.Match, StringComparison.OrdinalIgnoreCase);
}
