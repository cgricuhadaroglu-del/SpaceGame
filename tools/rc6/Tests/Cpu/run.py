"""Run a separate headless, single-core Linux benchmark in a disposable Godot export."""
import argparse,csv,hashlib,json,math,os,shutil,statistics as st,subprocess,sys,tempfile,time,zipfile
from pathlib import Path
p=argparse.ArgumentParser()
p.add_argument("source",type=Path,help="Godot 4.7.2 Mono Linux export with Uzay, Uzay.pck and data_Uzay_linuxbsd_x86_64")
p.add_argument("output",type=Path,help="Path of a new results folder")
p.add_argument("--base",type=Path,help="Existing results folder for deterministic comparison")
p.add_argument("--cecil",type=Path,help="Path to Mono.Cecil.0.11.6.nupkg or Mono.Cecil.dll")
p.add_argument("--skipbuild",action='store_true')
p.add_argument("--frames",type=int,default=175)
p.add_argument("--cases",nargs='+',default=['battle','30','60','100','200','500'])
args=p.parse_args()
root=Path(__file__).resolve().parent
src=args.source.resolve()
out=args.output.resolve()
d='data_Uzay_linuxbsd_x86_64'
srcdata=src/d
def filehash(path):
    h=hashlib.sha256()
    with path.open('rb') as f:
        for b in iter(lambda:f.read(1048576),b''):h.update(b)
    return h.hexdigest()
def run(cmd,**kw):return subprocess.run(cmd,check=True,**kw)
warm=35
assert args.frames>warm
if not args.skipbuild:
    ref=root/'ref'
    ref.mkdir(exist_ok=True)
    cecil=args.cecil or next((folder/'Source/Mono.Cecil.0.11.6.nupkg' for folder in [root.parent,root.parent.parent] if (folder/'Source/Mono.Cecil.0.11.6.nupkg').is_file()))
    if cecil.suffix=='.nupkg':
        assert filehash(cecil)=='d2a23832aaa948ba9a01acc42b5726e34c5f995958f1b30d45c0e7c70b3a72d5'
        with zipfile.ZipFile(cecil) as z:(ref/'Mono.Cecil.dll').write_bytes(z.read('lib/netstandard2.0/Mono.Cecil.dll'))
    else:shutil.copyfile(cecil,ref/'Mono.Cecil.dll')
    for f in ('Uzay.dll','GodotSharp.dll','Uzay.Sim.dll'):shutil.copyfile(srcdata/f,ref/f)
    for part in ['Probe','Inject']:run(['dotnet','build',part,'-c','Release','-p:UseSharedCompilation=false','-v:q'],cwd=root)
out.mkdir(parents=True,exist_ok=False)
results={}
metadata={'frames':args.frames,'warm':warm,'matches':True,'cpus':sorted(os.sched_getaffinity(0)),'originals':{f:filehash(srcdata/f) for f in ('Uzay.dll','SpaceNext.dll','Uzay.Sim.dll')},'cases':results}
def read(path):
    with path.open() as f:return list(csv.DictReader(f))
def calc(nums):
    a=sorted(nums)
    return {k:round(x,4) for k,x in {'mean':st.mean(a),'median':st.median(a),'p95':a[math.ceil(.95*len(a))-1],'max':a[-1]}.items()}
with tempfile.TemporaryDirectory(dir=root,prefix='.cpu-') as tmp:
    base=Path(tmp)
    game=base/'game'
    game.mkdir()
    shutil.copy2(src/'Uzay',game/'Uzay')
    (game/'Uzay.pck').symlink_to(src/'Uzay.pck')
    shutil.copytree(srcdata,game/d)
    run(['dotnet','Inject/bin/Release/net8.0/Build.dll',game/d],cwd=root)
    for scene in args.cases:
        extra=['--bigbattle-demo','--bigbattle-cam','--zoom2=1'] if scene=='battle' else ['--stress='+str(int(scene)-5),'--zoom=1']
        path=out/f'{scene}.csv'
        command=['./Uzay','--headless','--fixed-fps','24','--quit-after',str(args.frames+1500),'--','--autopilot']+extra
        env={**os.environ,**{f'XDG_{k}_HOME':str(base/k) for k in ['DATA','CONFIG','CACHE']},'CPU_OUT':str(path),'CPU_TOTAL':str(args.frames)}
        (game/'override.cfg').write_text(f'[application]\nconfig/name="SpaceCPU{scene}"\nconfig/use_custom_user_dir=false\n')
        start=time.time()
        r=subprocess.run(command,cwd=game,env=env,stdout=subprocess.PIPE,stderr=subprocess.STDOUT,timeout=320)
        log=r.stdout.decode(errors='replace')
        (out/f'{scene}.log').write_text(log)
        if r.returncode or 'CPU_DONE' not in log or any(s in log for s in ['ERROR:','Unhandled exception','leaked at exit']):
            raise RuntimeError(log[:1600])
        rows=read(path)
        assert len(rows)==args.frames and all(int(r['frame'])==i for i,r in enumerate(rows,1))
        measured=rows[warm:]
        counts=[int(r['after']) for r in rows]
        result=results[scene]={'first':int(rows[0]['before']),'min':min(counts),'max':max(counts),'last':counts[-1],'steps':sum(int(r['steps']) for r in rows),'hash':hashlib.sha256(''.join(r['hash64'] for r in rows).encode()).hexdigest(),'milliseconds':{k:calc([float(r[k+'_us'])/1000 for r in measured]) for k in ['sim','frame','hash']},'bytes':{k:calc([int(r[k+'_bytes']) for r in measured]) for k in ['sim','main']}}
        if args.base:
            prev=read(args.base/path.name)
            assert len(prev)==len(rows)
            keys=['before','after','steps','shots','events','hash64']
            differences=[i for i,(a,b) in enumerate(zip(rows,prev),1) if any(a[k]!=b[k] for k in keys)]
            result['differentFrames']=len(differences)
            if differences:
                result['firstDifferentFrame']=differences[0]
                metadata['matches']=False
        print(scene,round(time.time()-start,1),result['first'],result['last'],result['milliseconds']['sim'],'diff',result.get('differentFrames','baseline'),flush=True)
        (out/'summary.json').write_text(json.dumps(metadata,indent=2))
assert all(filehash(srcdata/f)==h for f,h in metadata['originals'].items())
if not metadata['matches']:sys.exit('State mismatch, see summary.json')
