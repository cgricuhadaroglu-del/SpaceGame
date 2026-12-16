"""Check every measured frame and calculate pooled, per-run and relative metrics. Python 3.10+."""
import sys,json,statistics as st,math,csv
from pathlib import Path
base=Path(__file__).resolve().parents[1]/'Results'
folder=Path(sys.argv[1]) if len(sys.argv)>1 else base/'frames'
def stats(rows):
    us=sorted(row[0] for row in rows)
    assert all(x>0 for x in us)
    def pct(q):return us[math.ceil(q*len(us))-1]/1000
    return dict(frames=len(us),fps=1_000_000/st.mean(us),low1fps=1_000_000/st.mean(us[-math.ceil(len(us)/100):]),
        medianMs=st.median(us)/1000,p95ms=pct(.95),p99ms=pct(.99),maxMs=max(us)/1000,
        gt100ms=sum(t>100000 for t in us),avgDraws=st.mean(row[1] for row in rows))
def check(path):
    s=path.read_text()
    assert 'llvmpipe' in s and not any(text in s for text in ['ERROR:','Exception','leaked at exit','still in use at exit']),path
    if 'rc6' in path.name:assert 'A195 RC6' in s and 'level=2' in s,path
    else:assert 'A194 RC5' in s,path
    return s
runs={}; total={}
for scene in ('flight','battle','grid'):
    if scene=='grid' and not (folder/'grid-rc6.csv').exists():continue
    pair={}
    for v in ('rc5','rc6'):
        data=[]
        if scene=='grid':
            count=2 if (folder/'grid-rc5-2.log').is_file() else 1
        else:
            count=4 if (folder/'flight-rc5-3.log').is_file() else 2
        for i in range(1,count+1):
            name=scene+'-'+v+('' if scene=='grid' and i==1 else '-'+str(i))
            s=check(folder/(name+'.log'))
            if scene=='grid':
                assert 'GRID_END' in s
                csvrows=list(csv.reader((folder/(name+'.csv')).open()))
                assert len(csvrows)==160 and all(int(t[0])==idx+1 and int(t[2])==60 for idx,t in enumerate(csvrows))
                rows=[[int(t[1]),float(t[4])] for t in csvrows]
            else:
                assert 'SIZE (1280, 720)' in s and 'STATUS ships=' in s,s[:500]
                if scene=='battle':assert 'STATUS ships=94 visible=53' in s,s[-140:]
                samples=[json.loads(l[5:]) for l in s.splitlines() if l.startswith('DATA ')]
                assert len(samples)==1
                rows=samples[0]
                assert len(rows)==(310 if scene=='flight' else 140)
            runs[name]=stats(rows)
            data+=rows
        pair[v]=stats(data)
    pair['changePercent']={k:100*(pair['rc6'][k]/pair['rc5'][k]-1) for k in ('fps','low1fps','p95ms','avgDraws','maxMs')}
    total[scene]=pair
def rounded(d):return {k:(rounded(v) if isinstance(v,dict) else round(v,3)) for k,v in d.items()}
record={'summary':rounded(total),'runs':rounded(runs)}
print(json.dumps(record['summary'],indent=2))
if len(total)==3:
    output=(folder/'benchmark.json') if len(sys.argv)>1 else (base/'benchmark.json')
    output.write_text(json.dumps(record,indent=2))
