"""Build the December 2026 manual campaign corpus. No game or network access."""
from pathlib import Path
import argparse, csv, json, re, sqlite3
from datetime import datetime, timedelta, timezone
from collections import defaultdict

ROOT = Path(__file__).resolve().parents[2]
DATA = ROOT / 'research/campaign'
SESSION = ('manual-20261215-231301-64704','manual-20261215-232753-36788',
           'manual-20261216-111853-57660','manual-20261217-045114-36512')
CAMPAIGN = re.compile('^G[1-6]_')
SCHEMA = """
create table visit(id text primary key, area text, name text, utc text, session text, timeline text, line int, end_utc text, x real,y real, samples int, truncated int);
create table generation(line integer primary key, utc text, pid int, area text, name text);
create table change_visit(src text references visit, dst text references visit, evidence text, gap_s real, primary key(src,dst));
create table sample(visit text references visit,line int,utc text,kind text,error text,items_json text, primary key(visit,line));
create table poi(visit text references visit, line int,kind text, entity int, path text, x real,y real,primary key(visit,entity,path));
create table layout(visit text references visit,line int, hash text,cols int,rows int,primary key(visit,line));
create table tile(id integer primary key, tgt text,tdt text,detail text,unique(tgt,tdt,detail));
create table grid(id integer primary key, hash text unique);
create table cell(grid int references grid,col int,row int,tile int references tile, primary key(grid,col,row)) without rowid;
create index layout_by_visit on layout(visit);
create table landmark(area text,tdt text,label text,primary key(area,tdt,label));
create table step(id text primary key,act int,area text,quest text,action text,kind text,source text);
create table dependency(parent text references step,child text references step,relation text,primary key(parent,child));
create view evidence as select v.area,l.visit,l.line,l.hash,c.col,c.row,t.tgt,t.tdt,t.detail,m.label
 from layout l join visit v on v.id=l.visit join grid g on g.hash=l.hash join cell c on c.grid=g.id join tile t on t.id=c.tile
 left join landmark m on m.area=v.area and m.tdt=t.tdt;
create view area as with names as (select area,name from visit union all select area,name from generation union all select area,case area when 'G1_3' then 'The Mud Burrow' when 'G3_9' then 'The Molten Vault' end from step)
select area,max(name) name,(select count(*) from visit where area=n.area) visits,
(select count(*) from generation where area=n.area) generations,
(select count(distinct hash) from layout join visit on visit.id=layout.visit where area=n.area) layouts,
(select count(*) from poi join visit on visit.id=poi.visit where area=n.area) points
from names n where area glob 'G[1-6]_*' group by area;
"""
def export(db, file, sql):
    cur=db.execute(sql)
    with (DATA/file).open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow([d[0] for d in cur.description])
        w.writerows(cur)

def client(db,path):
    # Client.txt records local Kyiv winter time. Include the missing lead-ins before Start.
    current=None
    with path.open(encoding='utf8',errors='replace') as f:
        for i,s in enumerate(f,1):
            if not '2026/12/15 23:05:00'<=s[:19]<'2026/12/17 08:45:00': continue
            if 'Generating level' in s:
                current=None
                m=re.search(r'Client (\d+)\] Generating level \d+ area "([^"]+)"',s)
                if not m or not CAMPAIGN.match(m[2]) or m[1] not in {x.split('-')[-1] for x in SESSION}:continue
                dt=datetime.strptime(s[:19],'%Y/%m/%d %H:%M:%S').replace(tzinfo=timezone(timedelta(hours=2)))
                db.execute("insert into generation values(?,?,?,?,null)",(i,dt.astimezone(timezone.utc).isoformat(),m[1],m[2]))
                current=i
            elif current and '[SCENE] Set Source [' in s and '(null)' not in s:
                db.execute('update generation set name=? where line=?',(s.split('Set Source [')[1].split(']')[0],current))
                current=None

def timelines(db,base):
    tiles={}
    layouts=set()
    for folder in SESSION:
        files=sorted((base/folder).glob('*/timeline.jsonl'))
        if not files:raise FileNotFoundError(folder)
        for p in files:
            with p.open(encoding='utf-8-sig') as f:
                for i,s in enumerate(f,1):
                    # Movement and input rows are irrelevant to the graph.
                    if not any(k in s[:550] for k in ('"visit-start"','"observation"','"tiles"','"campaign-quest')):continue
                    x=json.loads(s)
                    v=x.get('visitId')
                    if not v:continue
                    k=x['kind']
                    if k=='visit-start':
                        db.execute('insert into visit values(?,?,?,?,?,?,?,null,null,null,0,0)',(v,x['areaId'],x['areaName'],x['utc'],folder,p.parent.name,i))
                    elif k=='observation':
                        db.execute('update visit set end_utc=?,x=?,y=?,samples=samples+1,truncated=truncated+? where id=?',
                                   (x['utc'],x.get('x'),x.get('y'),bool(x.get('objectsTruncated')),v))
                        pois=[]
                        for o in x.get('pointsOfInterest',[]):
                            pos=o.get('Position') or {}
                            pois.append((v,i,str(o['Kind']),o['EntityId'],o.get('Metadata',''),pos.get('X'),pos.get('Y')))
                        for o in x.get('objects',[]):
                            if o['kind'] in ('Door','Portal','ArenaMarker') or (o['kind']=='Monster' and (str(o.get('rarity')) in ('3','Unique') or 'boss' in o.get('metadata','').lower())):
                                pois.append((v,i,o['kind'],o.get('entityId'),o.get('metadata',''),o.get('x'),o.get('y')))
                        db.executemany('insert or ignore into poi values(?,?,?,?,?,?,?)',pois)
                    elif k.startswith('campaign-quest'):
                        db.execute('insert into sample values(?,?,?,?,?,?)',(v,i,x['utc'],k,x.get('error'),json.dumps(x.get('campaignQuestItems',x.get('campaignQuests')),ensure_ascii=False)))
                    elif k=='tiles' and x.get('tileCells'):
                        h=x['tileHash']
                        db.execute('insert into layout values(?,?,?,?,?)',(v,i,h,x['tileColumns'],x['tileRows']))
                        if h in layouts:continue
                        layouts.add(h)
                        names={t['id']:t for t in x['tileNames']}
                        cells=[]
                        for c in x['tileCells']:
                            a,b=(names.get(c.get(k),{}) for k in ('tgt','tdt'))
                            key=(a.get('name',''),b.get('name',''),a.get('detail') or b.get('detail') or '')
                            if key not in tiles:tiles[key]=db.execute('insert into tile(tgt,tdt,detail) values(?,?,?)',key).lastrowid
                            cells.append((len(layouts),c['col'],c['row'],tiles[key]))
                        db.execute('insert into grid values(?,?)',(len(layouts),h))
                        db.executemany('insert into cell values(?,?,?,?)',cells)
    rows=list(db.execute('select id,area,utc,end_utc,timeline from visit order by utc'))
    for (a,src,start,end,run),(b,dst,utc,_,run2) in zip(rows,rows[1:]):
        gap=(datetime.fromisoformat(utc)-datetime.fromisoformat(end or start)).total_seconds()
        between=db.execute('select 1 from generation where utc>? and utc<? and area not in (?,?) limit 1',(end or start,utc,src,dst)).fetchone()
        kind='recording-break' if run!=run2 or not end or between or gap>90 else ('repeat' if src==dst else 'sequence')
        db.execute('insert into change_visit values(?,?,?,?)',(a,b,kind,round(gap,2)))

def build():
    ap=argparse.ArgumentParser()
    ap.add_argument('--base',type=Path,default=ROOT.parent/'PoeScope/artifacts/runtime/map-telemetry')
    ap.add_argument('--client',type=Path,default=Path('E:/Games/PathofExile2/logs/Client.txt'))
    ap.add_argument('--radar',type=Path,default=ROOT)
    ap.add_argument('--output',type=Path,default=ROOT/'artifacts/poe2-campaign/campaign.sqlite')
    args=ap.parse_args()
    args.output.parent.mkdir(exist_ok=True,parents=True)
    db=sqlite3.connect(':memory:')
    db.execute('pragma foreign_keys=on')
    db.executescript(SCHEMA)
    client(db,args.client)
    timelines(db,args.base)
    lm=json.loads((args.radar/'src/POE2Radar.Core/Game/CustomLandmarks.json').read_text(encoding='utf-8-sig'))
    for area,marks in lm.items():
        if CAMPAIGN.match(area):
            unique={path.split(':')[0].replace('.tdtx','.tdt'):name for path,name in marks.items()}
            db.executemany('insert into landmark values(?,?,?)',[(area,path,name) for path,name in unique.items()])
    include_steps(db)
    export(db,'visits.csv','select utc,area area_id,name area_name,id visit_id,session,timeline,line from visit order by utc')
    export(db,'areas.csv','select * from area order by area')
    export(db,'client.csv','select * from generation order by line')
    export(db,'changes.csv','select a.area from_area,b.area to_area,c.* from change_visit c join visit a on a.id=c.src join visit b on b.id=c.dst order by a.utc')
    export(db,'graph.csv','select * from dependency order by child,parent')
    export(db,'matches.csv','select * from route order by area,stage,key')
    export(db,'steps.csv','select * from step order by id')
    export(db,'gaps.csv','select * from gap order by area')
    export(db,'markers.csv',"""select area,tdt,tgt,detail,label,count(distinct hash) layouts,count(distinct visit) visits from evidence
      where area glob 'G[1-6]_*' and (label is not null or detail<>'' or tdt like '%exit%' or tdt like '%transition%' or tdt like '%arena%')
      group by area,tgt,tdt,detail,label order by area,tdt,tgt""")
    db.commit()
    assert db.execute('pragma integrity_check').fetchone()==('ok',)
    with sqlite3.connect(args.output) as out:db.backup(out)
    print({t:db.execute('select count(*) from '+t).fetchone()[0] for t in 'visit generation layout area tile cell poi sample step dependency'.split()})
    db.close()

def include_steps(db):
    def read(name):
        with (DATA/name).open(encoding='utf-8-sig') as f:
            return list(csv.DictReader(f))
    # Dependencies are guide policy. A visit never satisfies a quest predicate.
    # Each join waits for the full frontier. Side branches cannot block the story.
    rows=read('early.csv')+read('late.csv')
    def sid(i):return f'Q{i:03}'
    def edge(parent,child,relation):
        db.execute('insert into dependency values(?,?,?)',(sid(parent),sid(child),relation))
    branches={18:[17],20:[17],22:[18,20],60:[54],67:[54],71:[59,66,69],
              113:[105],115:[105],117:[105],
              118:[114,116,117],147:[146],148:[146],149:[146],150:[147,148,149]}
    side={129:128,130:129,107:106,109:108,111:110,112:111,34:28,38:36,62:61,76:72}
    last=None
    for i,r in enumerate(rows,1):
        db.execute('insert into step values(?,?,?,?,?,?,?)',(sid(i),r['act'],r['area_id'],r['quest'],r['action'],r['kind'],r['source']))
        if r['kind']=='required':
            for p in branches.get(i,[last] if last else []):edge(p,i,'guide-order')
            last=i
        elif last:edge(side.get(i,last),i,'side')
    db.execute('create table route(area text,destination text,stage int,requires text,key text primary key,selector text,match text,layouts int,visits int,origin text)')
    db.execute('create table route_edge(parent text references route(key),child text references route(key),primary key(parent,child))')
    matches=defaultdict(lambda:(set(),set()))
    for a,h,v,t,label in db.execute("select distinct area,hash,visit,tdt,label from evidence where area glob 'G[1-6]_*'"):
        for how,value in [('tile',Path(t).stem),('label',label)]:
            if value:
                hs,vs=matches[a,how,value]
                hs.add(h);vs.add(v)
    for a,v,p in db.execute('select area,visit,path from poi join visit on id=visit'):
        matches[a,'entity',p.split('/')[-1].split('@')[0]][1].add(v)
    for r in read('routes.csv'):
        a,s,m=r['area'],r['selector'],r['match']
        hs,vs=matches[a,s,m]
        if not vs and not (s=='label' and db.execute('select 1 from landmark where area=? and label=?',(a,m)).fetchone()):
            raise ValueError(f'No source for {a} {m}')
        origin='radar-only' if not vs else 'seen'
        db.execute('insert into route values(?,?,?,?,?,?,?,?,?,?)',(*r.values(),len(hs),len(vs),origin))
    for key,needs in db.execute('select key,requires from route'):
        for parent in needs.split():db.execute('insert into route_edge values(?,?)',(parent,key))
    db.execute("""create view gap as select a.area,a.name,a.visits,a.generations,a.layouts,
      (select count(*) from route where area=a.area) directions,
      case when a.visits=0 and a.generations=0 then 'guide-only'
      when a.visits=0 then 'client-only'
      when not exists(select 1 from route where area=a.area) then 'no-direction'
      when a.layouts=1 then 'single-layout'
      else 'verify-other-layouts' end limitation,
      (select count(*) from sample s join visit v on v.id=s.visit where v.area=a.area and s.kind='campaign-quests' and error is null) tracker_ok
      from area a""")
    db.execute("""create view item_evidence as
      select v.area,s.visit,s.line,s.utc,json_extract(j.value,'$.metadata') metadata,
      json_extract(j.value,'$.count') quantity from sample s join visit v on v.id=s.visit,json_each(s.items_json) j
      where s.kind='campaign-quest-items' and s.error is null""")
    export(db,'items.csv','select * from item_evidence order by utc,metadata')
    db.execute("""create view exit_candidates as
        select a.area src,b.area dst,a.id visit,e.line,e.hash,e.col,e.row,e.tdt,e.tgt,e.detail,
        ((a.x-e.col*23-11.5)*(a.x-e.col*23-11.5)+(a.y-e.row*23-11.5)*(a.y-e.row*23-11.5)) d2
        from change_visit c join visit a on a.id=c.src join visit b on b.id=c.dst join evidence e on e.visit=a.id
        where c.evidence='sequence' and a.area glob 'G[1-6]_*' and b.area glob 'G[1-6]_*'
        and e.col=cast(a.x/23 as int) and e.row=cast(a.y/23 as int)""")
    export(db,'exit-candidates.csv','select * from exit_candidates order by src,dst,visit')

if __name__=='__main__':build()
