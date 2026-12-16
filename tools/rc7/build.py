"""Build A196 RC7 from the exact A195 RC6 Windows export, without modifying it.

Requirements: .NET 8 SDK, Python 3, Pillow and NumPy, existing Mono.Cecil 0.11.6 package.
Example: python build.py A195.zip A196.zip --cecil Mono.Cecil.0.11.6.nupkg
"""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED
import argparse, hashlib, json, shutil, subprocess, sys, tempfile
HERE=Path(__file__).resolve().parent
SOURCE=HERE/'Source'
BASE_SHA='e973287fe45ba8ec39800c8d971fe4dba10041ea0cbb7f72c86f13484356078d'
DATA='data_Uzay_windows_x86_64/'
def digest(p):
    h=hashlib.sha256()
    with Path(p).open('rb') as f:
        for block in iter(lambda:f.read(1024**2),b''):h.update(block)
    return h.hexdigest()
def create_release(base, pck, dlls, target):
    if target.exists():raise FileExistsError(target)
    replacements={'Uzay.pck':pck, DATA+'Uzay.dll':dlls/'Uzay.dll',
                  DATA+'SpaceNext.dll':dlls/'SpaceNext.dll', 'BASLAT.txt':HERE/'BASLAT.txt'}
    with tempfile.NamedTemporaryFile(dir=target.parent,suffix='.partial',delete=False) as tmp:
        staging=Path(tmp.name)
    try:
        with ZipFile(base) as z, ZipFile(staging,'w',ZIP_DEFLATED,compresslevel=5,allowZip64=True) as out:
            names=[i.filename for i in z.infolist() if not i.is_dir()]
            if len(names)!=len(set(names)) or not set(replacements)<=set(names):raise ValueError('Unexpected A195 entries')
            for n in names:
                if n in replacements:
                    out.write(replacements[n],n)
                else:
                    with z.open(n) as inp, out.open(n,'w',force_zip64=True) as dst:
                        shutil.copyfileobj(inp,dst,1024**2)
        with ZipFile(staging) as out, ZipFile(base) as z:
            if out.testzip() is not None or set(out.namelist())!=set(names):raise ValueError('ZIP verification failed')
            def hash_entry(z,n):
                h=hashlib.sha256()
                with z.open(n) as x:
                    for b in iter(lambda:x.read(1024**2),b''):h.update(b)
                return h.hexdigest()
            for n in names:
                expected=digest(replacements[n]) if n in replacements else hash_entry(z,n)
                if hash_entry(out,n)!=expected:raise ValueError('File mismatch: '+n)
            if hash_entry(out,DATA+'Uzay.Sim.dll')!=hash_entry(z,DATA+'Uzay.Sim.dll'):
                raise ValueError('Simulation changed')
        staging.replace(target)
    finally:
        staging.unlink(missing_ok=True)
    print(f'Verified {target.name} ({len(names)} files), SHA256 {digest(target)}')
def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('base',type=Path);parser.add_argument('output',type=Path)
    parser.add_argument('--cecil',type=Path,required=True)
    a=parser.parse_args();a.base=a.base.resolve();a.output=a.output.resolve();a.cecil=a.cecil.resolve()
    if digest(a.base)!=BASE_SHA:raise ValueError('Wrong A195 RC6 base archive')
    if a.output.exists():raise FileExistsError(a.output)
    ref=SOURCE/'ref';ref.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory() as work:
        work=Path(work);original=work/'old.pck';pck=work/'Uzay.pck';dlls=work/'patched';dlls.mkdir()
        with ZipFile(a.base) as z:
            for name in ('Uzay.dll','Uzay.Sim.dll','GodotSharp.dll'):
                (ref/name).write_bytes(z.read(DATA+name))
            with z.open('Uzay.pck') as inp, original.open('wb') as dest:shutil.copyfileobj(inp,dest)
        with ZipFile(a.cecil) as z:(ref/'Mono.Cecil.dll').write_bytes(z.read('lib/netstandard2.0/Mono.Cecil.dll'))
        subprocess.run([sys.executable,str(SOURCE/'slice_atlases.py')],check=True,cwd=HERE)
        subprocess.run(['dotnet','build','Hooks','-c','Release','-p:UseSharedCompilation=false'],check=True,cwd=SOURCE)
        subprocess.run(['dotnet','run','--project','Build','-c','Release','-p:UseSharedCompilation=false','--',str(dlls)],check=True,cwd=SOURCE)
        subprocess.run([sys.executable,str(SOURCE/'pack.py'),str(original),str(HERE/'assets196'),str(pck)],check=True)
        create_release(a.base,pck,dlls,a.output)
if __name__=='__main__':main()
