"""Re-run Linux RC5/RC6 comparisons in isolated copies, using a running display.
python Tests/lab.py path/to/linux-rc5 path/to/linux-rc6 new-output-directory
Needs the matching Godot 4.7.2 Mono Linux exports and .NET 8 SDK for grid mode.
The supplied Linux packs and assemblies must match the corresponding Win64 releases.
"""
import os,sys,subprocess,tempfile,shutil
from pathlib import Path
root=Path(__file__).resolve().parents[1]
if len(sys.argv)!=4:sys.exit(__doc__)
sources={'rc5':Path(sys.argv[1]).resolve(),'rc6':Path(sys.argv[2]).resolve()}
folder=Path(sys.argv[3]).resolve()
folder.mkdir(exist_ok=False,parents=True)
data='data_Uzay_linuxbsd_x86_64'
env=dict(os.environ,LP_NUM_THREADS='4',LIBGL_ALWAYS_SOFTWARE='1')
cmd=['taskset','-c','1-7','./Uzay','--locale','tr','--rendering-method','gl_compatibility','--audio-driver','Dummy',
     '--resolution','1280x720','--windowed','--disable-vsync','--fixed-fps','24','--quit-after','750','--','--autopilot']
def launch(game,name,args,**more):
    print('Running',name,flush=True)
    with (folder/(name+'.log')).open('wb') as log:
        subprocess.run(cmd+args+['--perf-log'],env=dict(env,**more),cwd=game,stdout=log,stderr=subprocess.STDOUT,timeout=360,check=True)
def buildgrid(game):
    # The injected recorder is not shipped with either production executable.
    for command in (['dotnet','build','Probe','-c','Release'],['dotnet','run','--project','Inject','-c','Release','--',str(game/data)]):
        subprocess.run(command,cwd=root/'Tests/Grid',check=True)
with tempfile.TemporaryDirectory(prefix='a195lab-') as t:
    p=Path(t)
    env['XDG_DATA_HOME']=str(p/'data')
    for v,src in sources.items():
        dst=p/v
        dst.mkdir()
        shutil.copy2(src/'Uzay',dst/'Uzay')
        (dst/'Uzay.pck').symlink_to(src/'Uzay.pck')
        shutil.copytree(src/data,dst/data)
        (dst/'override.cfg').write_text(f'[application]\nconfig/name="A195_{v}"\n[autoload]\nPerfProbe="*{root}/Tests/probe.gd"\n')
    for i,versions in enumerate((('rc5','rc6'),('rc6','rc5'))*2,1):
        for scene,count,args in [('flight',310,['--zoom=1']),('battle',140,['--bigbattle-demo','--bigbattle-cam','--zoom2=1'])]:
            for v in versions:launch(p/v,f'{scene}-{v}-{i}',args,COUNT=str(count),WARM='35')
    for v in sources:
        dst=p/v
        buildgrid(dst)
        (dst/'override.cfg').write_text(f'[application]\nconfig/name="GridA195{v}"\n')
    for i,versions in enumerate((('rc5','rc6'),('rc6','rc5')),1):
        for v in versions:
            name='grid-'+v+('' if i==1 else '-2')
            launch(p/v,name,['--zoom=3','--stress=55','--clean'],CROWD='60',FRAMEFILE=str(folder/(name+'.csv')))
subprocess.run([sys.executable,str(root/'Tests/analyze.py'),str(folder)],check=True)
