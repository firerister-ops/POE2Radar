"""Acceptance checks for the saved manual campaign replay and its exported radar rules."""
from pathlib import Path
import csv
import argparse
import math
from graphlib import TopologicalSorter
from itertools import permutations
import sqlite3
import sys
import unittest

ROOT=Path(__file__).resolve().parents[2]
DATA=ROOT/'research/campaign'
RADAR=ROOT


class CampaignReplay(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        path=ROOT/'artifacts/poe2-campaign/campaign.sqlite'
        cls.db=sqlite3.connect(path.as_uri()+'?mode=ro',uri=True)
        cls.addClassCleanup(cls.db.close)

    def test_graph(self):
        self.assertEqual(self.db.execute("pragma foreign_key_check").fetchall(),[])
        for table in ('dependency','route_edge'):
            graph=TopologicalSorter()
            for parent,child in self.db.execute('select parent,child from '+table):
                graph.add(child,parent)
            self.assertTrue(list(graph.static_order()))
        for child,n in [('Q022',2),('Q071',3),('Q118',3),('Q150',3)]:
            self.assertEqual(self.db.execute('select count(*) from dependency where child=?',(child,)).fetchone()[0],n)
        self.assertFalse(self.db.execute("select 1 from dependency join step on parent=id where kind<>'required' and relation='guide-order'").fetchall())

    def test_bonus(self):
        rows=list(self.db.execute("select area,kind from step where quest='Restoring the Supply' order by id"))
        self.assertEqual(rows,[('G5_3_1','bonus'),('G5_town','bonus'),('G5_town','bonus')])
        self.assertEqual(self.db.execute("select limitation from gap where area='G5_3_1'").fetchone()[0],'client-only')
        self.assertFalse(self.db.execute("select 1 from route where area='G5_3_1'").fetchall())
        self.assertEqual(self.db.execute("select parent,child,relation from dependency where child in ('Q129','Q130') order by child").fetchall(),
                         [('Q128','Q129','side'),('Q129','Q130','side')])
        self.assertFalse(self.db.execute("select 1 from dependency where parent in ('Q128','Q129','Q130') and relation='guide-order'").fetchall())

    def test_recording_break(self):
        self.assertFalse(self.db.execute("""select 1 from exit_candidates where
              (src='G5_1' and dst='G5_7') or (src='G2_7' and dst='G2_12')""").fetchall())
        self.assertEqual(self.db.execute("select count(*) from gap where limitation='client-only'").fetchone()[0],7)
        self.assertEqual(self.db.execute("select count(*) from area where visits>0").fetchone()[0],89)
        self.assertEqual(self.db.execute('select sum(tracker_ok) from gap').fetchone()[0],0)

    def test_catalog(self):
        self.assertFalse(self.db.execute("select 1 from route where visits=0 and origin<>'radar-only'").fetchall())
        with (DATA/'routes.csv').open(encoding='utf8') as f:
            rules=list(csv.reader(f))
        self.assertTrue(all(len(r)==7 and all('"' not in x and ',' not in x for x in r) for r in rules))
        package=RADAR/'src/POE2Radar.Core/Game/campaign.csv'
        self.assertEqual(package.read_text(encoding='utf8'),(DATA/'routes.csv').read_text(encoding='utf8'))

    def test_dream_order(self):
        exits={a:(23*x+11.5,23*y+11.5) for a,x,y in self.db.execute(
            "select dst,col,row from exit_candidates where src='G6_1'")}
        def cost(order):
            pts=[(324,321),*(exits[a] for a in order),exits['G6_5']]
            return sum(map(math.dist,pts,pts[1:]))
        actual=('G6_2','G6_4','G6_3')
        best=min(permutations(actual),key=cost)
        self.assertEqual(best,('G6_4','G6_3','G6_2'))
        self.assertEqual((round(cost(actual)),round(cost(best))),(6553,5654))


if __name__=='__main__':
    parser=argparse.ArgumentParser(add_help=False)
    parser.add_argument('--radar',type=Path,default=RADAR)
    args,remaining=parser.parse_known_args()
    RADAR=args.radar
    unittest.main(argv=[sys.argv[0],*remaining])
