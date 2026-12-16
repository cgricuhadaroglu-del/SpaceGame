"""Aggregate real Simulation.Update samples, checking state and release binaries."""
from pathlib import Path
import csv,sys,json,math,statistics as st
res=Path(__file__).resolve().parents[1]/'Results'
inputs=Path(sys.argv[1]) if len(sys.argv)>1 else res/'cpu'
out=Path(sys.argv[2]) if len(sys.argv)>2 else res/'cpu.json'
names=['rc5','rc6','rc6b','rc5b']
files={l[66:]:l[:64] for l in (res/'manifest.sha256').read_text().splitlines()}
for v in names:
    m=json.loads((inputs/v/'summary.json').read_text())
    assert m['matches'] and len(m['cases'])==6 and m['warm']==35 and m['frames']==175
    if 'rc6' in v:assert all(files['data_Uzay_windows_x86_64/'+k]==h for k,h in m['originals'].items())
def values(data,metric):
    return [float(t[metric]) for t in data]
def summarize(data):
    times=sorted(x/1000 for x in values(data,'sim_us'))
    return dict(n=len(times),medianMs=round(st.median(times),4),p95ms=round(times[math.ceil(.95*len(times))-1],4),
        medianBytes=st.median(values(data,'sim_bytes')))
scenes={}
for case in ['30','60','100','battle','200','500']:
    frames={v:list(csv.DictReader((inputs/v/(case+'.csv')).open())) for v in names}
    for v,f in frames.items():
        assert len(f)==175
        for i,row in enumerate(f):
            for k in ['frame','before','after','steps','shots','events','hash64']:
                assert frames['rc5'][i][k]==row[k],(case,i,k)
    scenes[case]={v:summarize(frames[v][35:]+frames[v+'b'][35:]) for v in ['rc5','rc6']}
    print(case,scenes[case])
out.write_text(json.dumps(dict(matchedPerPass=1050,orders=[['rc5','rc6'],['rc6b','rc5b']],cases=scenes),indent=2))
