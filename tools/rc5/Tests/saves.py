"""Linux Godot Mono runner, isolated clean profiles. Run in extracted companion's root."""
import hashlib,json,os,subprocess,sys,tempfile
from pathlib import Path
root=Path(__file__).resolve().parents[1]
game=Path(sys.argv[1]).resolve()
assert (game/'Uzay').is_file()
output=root/'Results'/'saves'
output.mkdir(parents=True,exist_ok=True)
def signature(p):
    d=json.loads(p.read_text())
    return {k:d[k] for k in ('version','seed','systemCount','worldRev','generatorVersion','credits')}
summary={}
with tempfile.TemporaryDirectory(prefix='SpaceA194-') as tmp:
    base=Path(tmp)
    for file in game.iterdir():
        if file.name in ('Uzay','Uzay.pck') or file.name.startswith('data_Uzay_linux'):
            (base/file.name).symlink_to(file)
    # Invoke the test runner from its own directory so adjacent override.cfg is found.
    import shutil
    (base/'Uzay').unlink()
    shutil.copy2(game/'Uzay',base/'Uzay')
    for key in ('A178','A184','broken','future','menu','flight','market','fleet'):
        name='A194_'+key
        profile=base/'ud'/'godot/app_userdata'/name
        save=profile/'saves'
        save.mkdir(parents=True)
        (profile/'settings.cfg').write_text('[game]\nlocale="tr"\n')
        (base/'override.cfg').write_text(f'[application]\nconfig/name="{name}"\nconfig/use_custom_user_dir=false\n[autoload]\nSpaceCheck="*{root}/Windows/Close.gd"\n')
        slot=save/'manual.json'
        if key.startswith('A'):
            before=(root/'Windows'/(key+'.json')).read_bytes()
            slot.write_bytes(before)
        elif key in ('broken','future'):
            before=b'{"version":2,' if key=='broken' else b'{"version":300}'
            slot.write_bytes(before)
        args={'flight':['--autopilot'],'market':['--autopilot','--services-demo=0'],'fleet':['--autopilot','--stress=55','--zoom=3']}
        p=subprocess.run(['./Uzay','--headless','--fixed-fps','24','--quit-after','5100','--',*args.get(key,[])],
            cwd=base,env=dict(os.environ,XDG_DATA_HOME=str(base/'ud')),timeout=90,stdout=subprocess.PIPE,stderr=subprocess.STDOUT)
        log=p.stdout.decode(errors='replace')
        (output/(key+'.log')).write_text(log)
        assert p.returncode==0 and 'REQUEST_CLOSE' in log and 'A194 RC5' in log and not any(v in log for v in ('ERROR:','TIMEOUT','Unhandled exception','leaked at exit','still in use at exit')),log[:1800]
        if key.startswith('A'):
            assert slot.read_bytes()==before and signature(slot)==signature(save/'auto.json')
            summary[key]=dict(manual=hashlib.sha256(before).hexdigest(),invariants=signature(slot))
        elif key in ('broken','future'):
            assert slot.read_bytes()==before and ('eksik veya bozuk' if key=='broken' else 'daha yeni') in log
            summary[key]='protected'
        else: summary[key]='clean close'
        print(key,summary[key],flush=True)
(output/'result.json').write_text(json.dumps(summary,indent=2))
