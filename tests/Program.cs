using POE2Radar.Core.Game;
using V = System.Numerics.Vector2;

static Poe2Live.Landmark Tile(string name, int x, string? label = null) =>
    new(name, $"Metadata/Terrain/{name}.tdt", new V(x, 100), 1, label);

static void Check(bool ok, string detail)
{
    if (!ok) throw new Exception(detail);
    Console.WriteLine("OK " + detail);
}

var guide = new CampaignGuide();
var here = new V(99,100);
var dreams = new[] {Tile("Transition_FromTrailOfWorship_01",100),
    Tile("Transition_FromJadePalace_01",160), Tile("Transition_FromRedRealm_01",240), Tile("CathedralHeart_01",101)};
guide.Enter("G6_1",123);
Check(guide.Next(here,dreams,[])=="t:"+dreams[0].Key,"do not take nearby gated exit");
Check(guide.Next(new V(239,100),dreams,[])=="t:"+dreams[0].Key,"stable active leg");
guide.Enter("G6_2", 124);
guide.Enter("G6_1", 123);
Check(guide.Next(here,dreams,[])=="t:"+dreams[0].Key,"early return does not finish dream");
guide.Enter("G6_2",124);
var inner = new[]{Tile("Arena_01",100),Tile("MeatChamber_01",150)};
guide.Next(here,inner,[]);
Check(guide.Next(here,inner,[])=="t:"+inner[1].Key,"local arena to cocoon");
guide.Enter("G6_1",123);
Check(guide.Next(here,dreams,[])=="t:"+dreams[1].Key,"resume other dream");
guide.SetProgress("tavakai",true);
guide.SetProgress("thaumaturge",true);
Check(guide.Next(here,dreams,[])=="t:"+dreams[3].Key,"three branches open the last leg");
guide.Suppress();
Check(guide.Next(here,dreams,[]) is null,"F7");
guide.Enter("G5_3_1",100);
Check(guide.Next(here,dreams,[]) is null,"no Cisterns marker invented");
guide.Enter("G1_2",3);
var wood=Tile("ChangeOfLayout",35,"The Grelwood");
Check(guide.Next(here,[wood],[])=="t:"+wood.Key,"native label cluster");
guide.Enter("G2_6",11);
var seals = new[] {Tile("TitanQuest01",101),Tile("TitanQuest02",20),Tile("TitanQuest03",190),Tile("CentreTile_Larger",191)};
Check(guide.Next(here,seals,[])=="t:"+seals[1].Key,"shortest overall chain includes final exit");
guide.Enter("G5_11",22);
var busts=Enumerable.Range(1,4).Select(i=>new Poe2Live.EntityDot((uint)i,0, new V(100+i,100),default,default,
    "Metadata/Objects/KeyBustDispenser"+i,0,0,true,0,default,false,true)).ToArray();
var dining=Tile("DiningArena",10);
Check(guide.Next(here,[dining],[]) is null,"no busts seen means unknown");
Check(guide.Next(here,[dining],busts)=="t:"+dining.Key,"four completed interactables unlock next leg");
guide.Enter("MapTest",99);
Check(!guide.Active && guide.Next(here,dreams,[]) is null,"no endgame routes");

// December 17, 2026. Exit cells from research/campaign/exit-candidates.csv,
// first player position from the first G6_1 observation. No recorded position is used at runtime.
static Poe2Live.Landmark Replay(string name,int col,int row) =>
    new(name,$"Metadata/Terrain/Nightmare/Path/Features/{name}.tdt",new V(col*23+11.5f,row*23+11.5f),1);
var replay = new CampaignGuide();
var paths = new[] {Replay("Transition_FromTrailOfWorship_01",20,84),
    Replay("Transition_FromJadePalace_01",83,15), Replay("Transition_FromRedRealm_01",83,84),
    Replay("CathedralHeart_01",46,48)};
replay.Enter("G6_1",1);
Check(replay.Next(new V(324,321),paths,[])=="t:"+paths[1].Key,"replay: Tavakai first");
replay.SetProgress("tavakai",true);
Check(replay.Next(new V(1928,352),paths,[])=="t:"+paths[2].Key,"replay: Doryani second");
replay.SetProgress("thaumaturge",true);
Check(replay.Next(new V(1935,1942),paths,[])=="t:"+paths[0].Key,"replay: Asala third");
replay.SetProgress("asala",true);
Check(replay.Next(new V(462,1940),paths,[])=="t:"+paths[3].Key,"replay: Oriana last");
