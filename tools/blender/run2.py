import sys, os
sys.path.insert(0, os.path.dirname(__file__))
import models2, render2
args = sys.argv[1:]
out = args[0]; which = args[1:]
S = int(os.environ.get('S', 3)); smp = int(os.environ.get('SMP', 64))
TABLE = {
  'hull_frigate': ('hulls/hull_frigate', 'frigate_kehribar'),
  'kul/hull_frigate': ('variants/kul/hulls/hull_frigate', 'frigate_kul'),
  'hull_dreadnought': ('hulls/hull_dreadnought', 'dreadnought'),
  'station_trade': ('stations/station_trade', 'station_trade'),
}
for k in which:
    vit = k.endswith('+vitrin'); k = k.replace('+vitrin', '')
    rel, fn = TABLE[k]
    models2.VITRIN['on'] = vit
    base = os.path.join(out, rel + ('_vitrin' if vit else ''))
    t1, t2 = render2.render(getattr(models2, fn), base, S, smp)
    print(f'{k}{" vitrin" if vit else ""}: {t1:.1f} sn + hasar {t2:.1f} sn', flush=True)
