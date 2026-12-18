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

// Reaching the arena alone must not finish the outer dream branch.
var interrupted = new CampaignGuide();
interrupted.Enter("G6_1",1);
interrupted.Next(here,dreams,[]);
interrupted.Enter("G6_2",2);
interrupted.Next(here,[inner[0]],[]);
Check(interrupted.Next(here,[inner[0]],[]) is null,"unseen cocoon leaves no invented goal");
interrupted.Enter("G6_1",1);
Check(interrupted.Next(here,dreams,[])=="t:"+dreams[0].Key,"arena-only return keeps dream unfinished");
interrupted.Enter("G6_2",2);
Check(interrupted.Next(here,inner,[])=="t:"+inner[1].Key,"return resumes at cocoon");
interrupted.Enter("G6_1",1);
Check(interrupted.Next(here,dreams,[])=="t:"+dreams[1].Key,"cocoon return finishes only its branch");

var sanctum = new CampaignGuide();
var sanctumDoor=Tile("sanctum",100,"Jiquani's Sanctum");
var barrens=Tile("barrens",100,"Infested Barrens");
var canal=Tile("Jungle_Waterway_Ramp_02",200);
sanctum.Enter("G3_3",1);
sanctum.Next(here,[barrens,canal],[]);
sanctum.Enter("G3_2_1",2);
sanctum.Enter("G3_6_1",3);
sanctum.Next(here,[sanctumDoor],[]);
sanctum.Enter("G3_6_2",4);
sanctum.Enter("G3_town",5);
sanctum.Enter("G3_3",1);
Check(sanctum.Next(here,[barrens,canal],[]) is null,"entering Sanctum alone does not open waterways");
sanctum.Enter("G3_6_2",4);
var core=Tile("core",100,"Boss");
sanctum.Next(here,[core],[]);
sanctum.Next(here,[core],[]);
sanctum.Enter("G3_town",5);
sanctum.Enter("G3_3",1);
Check(sanctum.Next(here,[barrens,canal],[])=="t:"+canal.Key,"core traversal resumes waterways through town");

var spikes = new CampaignGuide();
var redvale=Tile("redvale_transition_02_oldforest",100);
var tree=Tile("GrimtangleTransitionDown_02",200);
spikes.Enter("G1_4",1);
spikes.Next(here,[redvale,tree],[]);
spikes.Enter("G1_5",2);
spikes.Enter("G1_town",3);
spikes.Enter("G1_4",1);
Check(spikes.Next(here,[redvale,tree],[])=="t:"+redvale.Key,"early Red Vale return does not skip spikes");
spikes.Enter("G1_5",2);
spikes.SetProgress("rust",true);
spikes.Enter("G1_town",3);
spikes.Enter("G1_4",1);
Check(spikes.Next(here,[redvale,tree],[])=="t:"+tree.Key,"observed Rust objective and town resume tree");

foreach (bool reverse in new[]{false,true})
{
    var cemetery=new CampaignGuide();
    var graves=new[]{Tile("mausoleum_01",100),Tile("tomb_01",200),Tile("GraveyardArena",300)};
    int[] order=reverse ? [1,0] : [0,1];
    cemetery.Enter("G1_7",1);
    foreach(int i in order)
    {
        cemetery.Next(new V(graves[i].Center.X,100),graves,[]);
        cemetery.Enter(i==0 ? "G1_8" : "G1_9",(uint)(i+2));
        var boss=Tile("boss",100,i==0 ? "MausoleumBoss_ArenaFloor" : "Asinia");
        cemetery.Next(here,[boss],[]);
        cemetery.Next(here,[boss],[]);
        cemetery.Enter("G1_town",10);
        cemetery.Enter("G1_7",1);
    }
    Check(cemetery.Next(here,graves,[])=="t:"+graves[2].Key,"cemetery joins both branches through town reverse="+reverse);
}

// Simulated game relog; the overlay and this character's provisional history stay alive.
var relog = new CampaignGuide();
relog.Enter("G6_1",1);
relog.SetProgress("asala",true);
relog.SetProgress("tavakai",true);
Check(relog.Next(here,dreams,[])=="t:"+dreams[2].Key,"pre-relog remaining dream");
relog.Enter("",0);
Check(relog.Next(here,dreams,[]) is null,"login screen hides old target");
relog.Enter("G6_1",99);
Check(relog.Next(here,[],[]) is null,"relog waits for new zone landmarks");
var regenerated=dreams.Select(m=>m with {Center=m.Center+new V(300,0)}).ToArray();
Check(relog.Next(here,regenerated,[])=="t:"+regenerated[2].Key,"relog restores remaining branch with fresh landmark id");
relog.Enter("G6_1",100);
Check(relog.Next(here,regenerated,[])=="t:"+regenerated[2].Key,"new instance discards stale current goal");
var restarted = new CampaignGuide();
restarted.Enter("G6_1",100);
Check(restarted.Next(here,dreams,[])=="t:"+dreams[0].Key,"in-memory-only guide has no saved character progress");

var fourth = new CampaignGuide();
fourth.Enter("G4_8b",1);
var arastas=Tile("arastas",500,"Boss");
var excavation=Tile("TwilightExit_03",100);
Check(fourth.Next(here,[arastas,excavation],[])=="t:"+arastas.Key,"act IV keeps arena before excavation exit");
Check(fourth.Next(arastas.Center,[arastas,excavation],[])=="t:"+excavation.Key,"act IV arena traversal exposes excavation exit");

var fifth = new CampaignGuide();
fifth.Enter("G5_11",1);
Check(fifth.Next(here,[dining],busts[..3]) is null,"three bust observations cannot skip the fourth");
var unopened=busts[3] with {Id=40,IconComplete=false};
Check(fifth.Next(here,[dining],[unopened])=="e:40","fourth bust remains the local goal");
fifth.Enter("",0);
fifth.Enter("G5_11",2);
Check(fifth.Next(here,[dining],[]) is null,"entity relog does not invent the missing interactable");
Check(fifth.Next(here,[dining],[unopened with {Id=99}])=="e:99","entity relog acquires new entity id");
Check(fifth.Next(here,[dining],[unopened with {Id=99,IconComplete=true}])=="t:"+dining.Key,"entity relog retains earlier provisional observations");

var loading = new CampaignGuide();
loading.Enter("G6_1",1);
loading.Next(here,dreams,[]);
loading.Enter("",0);
Check(!loading.Active && loading.Next(here,dreams,[]) is null,"loading hides provisional line");
loading.Enter("G6_2",2);
loading.Next(here,inner,[]);
loading.Next(here,inner,[]);
loading.Enter("",0);
loading.Enter("G6_1",1);
Check(loading.Next(here,dreams,[])=="t:"+dreams[1].Key,"loading gap preserves the cocoon return transition");
loading.Enter("",0);
loading.Enter("G6_1",1);
Check(loading.Next(here,dreams,[])=="t:"+dreams[1].Key,"same-instance relog reactivates remaining route");
var coreRelog = new CampaignGuide();
coreRelog.Enter("G3_3",1);
coreRelog.Next(here,[barrens,canal],[]);
coreRelog.Enter("G3_2_1",2);
coreRelog.Enter("G3_6_2",3);
coreRelog.Next(here,[core],[]);
coreRelog.Next(here,[core],[]);
coreRelog.Enter("",0);
coreRelog.Enter("G3_3",1);
Check(coreRelog.Next(here,[barrens,canal],[])=="t:"+canal.Key,"core return survives login/loading gap");

CampaignPersistenceChecks.Run(Check);
