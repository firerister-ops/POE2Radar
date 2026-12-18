using System.Text.Json;
using POE2Radar.Core.Game;
using V = System.Numerics.Vector2;

static class CampaignPersistenceChecks
{
    public static void Run(Action<bool, string> check)
    {
        var temporary = Directory.CreateTempSubdirectory("poe2-campaign-").FullName;
        var errorOutput = Console.Error;
        try
        {
            var directory = Path.Combine(temporary, "progress");
            static Poe2Live.Landmark Tile(string name, int x) =>
                new(name, "Metadata/Terrain/" + name + ".tdt", new V(x, 100), 1);
            var dreams = new[] { Tile("Transition_FromTrailOfWorship_01", 100),
                Tile("Transition_FromJadePalace_01", 160), Tile("Transition_FromRedRealm_01", 240),
                Tile("CathedralHeart_01", 101) };
            var here = new V(99, 100);
            var first = new CampaignGuide(directory);
            check(!first.SelectCharacter("", "League") && !first.SelectCharacter("Hero", ""),
                "persistence: incomplete identity stays unbound");
            first.Enter("G6_1", 1);
            check(first.Next(here, dreams, []) is null && !Directory.Exists(directory),
                "persistence: no anonymous progress file or route");
            first.SelectCharacter("Hero", "League");
            first.Enter("G6_1", 1);
            first.SetProgress("asala", true);
            check(first.Next(here, dreams, []) == "t:" + dreams[1].Key,
                "persistence: select and save the next dream");

            var file = Directory.GetFiles(directory).Single();
            using (var json = JsonDocument.Parse(File.ReadAllText(file)))
                check(json.RootElement.GetProperty("character").GetString() == "Hero" &&
                      json.RootElement.GetProperty("league").GetString() == "League",
                    "persistence: named serializer fields retain character identity");

            // A new guide reads only the file; all former instance/entity coordinates are gone.
            var restarted = new CampaignGuide(directory);
            restarted.SelectCharacter("Hero", "League");
            restarted.Enter("G6_1", 999);
            check(restarted.Next(new V(239, 100), [], []) is null,
                "persistence: restored goal waits for current landmarks");
            var regenerated = dreams.Select(m => m with { Center = m.Center + new V(400, 0) }).ToArray();
            check(restarted.Next(new V(639, 100), regenerated, []) == "t:" + regenerated[1].Key,
                "persistence: full restart resumes saved leg with fresh landmark identity");
            var unchangedFile = Directory.GetFiles(directory).Single();
            var oldTime = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            File.SetLastWriteTimeUtc(unchangedFile, oldTime);
            restarted.Next(new V(639, 100), regenerated, []);
            check(File.GetLastWriteTimeUtc(unchangedFile) == oldTime,
                "persistence: unchanged world ticks do not rewrite progress");

            check(!restarted.SelectCharacter("", "League") && !restarted.Active,
                "persistence: identity gap hides the former character route");
            restarted.SelectCharacter("Other", "League");
            restarted.Enter("G6_1", 999);
            check(restarted.Next(here, dreams, []) == "t:" + dreams[0].Key,
                "persistence: another character starts with its own progress");
            restarted.SetProgress("tavakai", true);
            restarted.SelectCharacter("Hero", "League");
            restarted.Enter("G6_1", 999);
            check(restarted.Next(here, dreams, []) == "t:" + dreams[1].Key,
                "persistence: switching back restores Hero without Other's flags");
            restarted.SelectCharacter("Hero", "Other league");
            restarted.Enter("G6_1", 999);
            check(restarted.Next(here, dreams, []) == "t:" + dreams[0].Key,
                "persistence: same name in another league has separate progress");
            restarted.SelectCharacter("Hero", "League");
            restarted.Enter("G6_1", 1);
            restarted.SetProgress("asala", false);
            var corrected = new CampaignGuide(directory);
            corrected.SelectCharacter("Hero", "League");
            corrected.Enter("G6_1", 1);
            check(corrected.Next(here, dreams, []) == "t:" + dreams[0].Key,
                "persistence: a progress correction survives restart");

            var inner = new[] { Tile("Arena_01", 100), Tile("MeatChamber_01", 150) };
            var branch = new CampaignGuide(directory);
            branch.SelectCharacter("Dream", "League");
            branch.Enter("G6_2", 2);
            branch.Next(here, [inner[0]], []);
            branch.Next(here, [inner[0]], []);
            var interrupted = new CampaignGuide(directory);
            interrupted.SelectCharacter("Dream", "League");
            interrupted.Enter("G6_1", 1);
            check(interrupted.Next(here, dreams, []) == "t:" + dreams[0].Key,
                "persistence: restart after arena alone does not close the dream");
            interrupted.Enter("G6_2", 3);
            check(interrupted.Next(here, inner, []) == "t:" + inner[1].Key,
                "persistence: unfinished dream resumes at its cocoon");
            var afterCocoon = new CampaignGuide(directory);
            afterCocoon.SelectCharacter("Dream", "League");
            afterCocoon.Enter("G6_1", 4);
            check(afterCocoon.Next(here, dreams, []) == "t:" + dreams[1].Key,
                "persistence: saved cocoon transition restores outer branch after restart");

            var objects = new CampaignGuide(directory);
            objects.SelectCharacter("Busts", "League");
            objects.Enter("G5_11", 1);
            objects.SetProgress("bust1", true);
            objects.SetProgress("bust2", true);
            objects.SetProgress("bust3", true);
            var lastBust = new Poe2Live.EntityDot(42, 0, here, default, default,
                "Metadata/Objects/KeyBustDispenser4", 0, 0, true, 0, default, false);
            objects.Next(here, [], [lastBust]);
            var newProcess = new CampaignGuide(directory);
            newProcess.SelectCharacter("Busts", "League");
            newProcess.Enter("G5_11", 200);
            check(newProcess.Next(here, [], [lastBust with { Id = 987 }]) == "e:987",
                "persistence: object goal resolves a new process's entity id");

            var international = new CampaignGuide(directory);
            international.SelectCharacter("Герой:测试/", "League");
            international.Enter("G6_1", 1);
            international.SetProgress("asala", true);
            var internationalRestart = new CampaignGuide(directory);
            internationalRestart.SelectCharacter("Герой:测试/", "League");
            internationalRestart.Enter("G6_1", 2);
            check(internationalRestart.Next(here, dreams, []) == "t:" + dreams[1].Key,
                "persistence: Unicode identity is independent of filename characters");

            var invalidDirectory = Path.Combine(temporary, "invalid");
            var invalid = new CampaignGuide(invalidDirectory);
            invalid.SelectCharacter("Broken", "League");
            invalid.Enter("G6_1", 1);
            File.WriteAllText(Directory.GetFiles(invalidDirectory).Single(), "{broken");
            using var errors = new StringWriter();
            Console.SetError(errors);
            var corrupted = new CampaignGuide(invalidDirectory);
            corrupted.SelectCharacter("Broken", "League");
            corrupted.Enter("G6_1", 1);
            check(corrupted.Next(here, dreams, []) == "t:" + dreams[0].Key &&
                  errors.ToString().Contains("Campaign progress load failed:"),
                "persistence: corrupt JSON reports its error and keeps directions usable");

            var blockedPath = Path.Combine(temporary, "regular-file");
            File.WriteAllText(blockedPath, "cannot be a directory");
            var unwritable = new CampaignGuide(blockedPath);
            unwritable.SelectCharacter("Blocked", "League");
            unwritable.Enter("G6_1", 1);
            check(unwritable.Next(here, dreams, []) == "t:" + dreams[0].Key &&
                  errors.ToString().Contains("Campaign progress save failed:"),
                "persistence: save failure reports the OS error without stopping directions");
            File.Delete(blockedPath);
            unwritable.Next(here, dreams, []);
            check(Directory.GetFiles(blockedPath, "*.json").Length == 1,
                "persistence: unchanged progress saves after the filesystem error clears");

            var lockedDirectory = Path.Combine(temporary, "locked");
            var locked = new CampaignGuide(lockedDirectory);
            locked.SelectCharacter("Locked", "League");
            locked.Enter("G6_1", 1);
            locked.Next(here, dreams, []);
            var lockedFile = Directory.GetFiles(lockedDirectory).Single();
            var original = File.ReadAllText(lockedFile);
            using (var handle = File.Open(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None))
                locked.SetProgress("asala", true);
            check(File.ReadAllText(lockedFile) == original,
                "persistence: failed replacement preserves the previous save");
            locked.Next(here, dreams, []);
            var unlockedRestart = new CampaignGuide(lockedDirectory);
            unlockedRestart.SelectCharacter("Locked", "League");
            unlockedRestart.Enter("G6_1", 2);
            check(unlockedRestart.Next(here, dreams, []) == "t:" + dreams[1].Key,
                "persistence: replacement succeeds after a transient sharing violation");
            using (var handle = File.Open(lockedFile, FileMode.Open, FileAccess.Read, FileShare.None))
                locked.SetProgress("asala", false);
            locked.SelectCharacter("Visitor", "League");
            locked.SelectCharacter("Locked", "League");
            locked.Enter("G6_1", 3);
            check(locked.Next(here, dreams, []) == "t:" + dreams[0].Key,
                "persistence: character switch saves outstanding changes before replacing memory");
            check(!Directory.EnumerateFiles(temporary, "*.tmp", SearchOption.AllDirectories).Any(),
                "persistence: atomic writes leave no temporary files");
        }
        finally
        {
            Console.SetError(errorOutput);
            Directory.Delete(temporary, recursive: true);
        }
    }
}
