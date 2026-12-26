import importlib.util
import numpy as np
from scipy import ndimage

spec = importlib.util.spec_from_file_location('vp', 'varrer_parede.py')
vp = importlib.util.module_from_spec(spec)
spec.loader.exec_module(vp)

world, gx, gz = vp._sample_panels(vp.PANELS, vp.AUDIT)
doubt, _, _ = vp._sample_panels(vp.DOUBT_PANELS, vp.AUDIT)
doubt = doubt > 0
obstacles, regions, pois = vp.parse_layout()
GX, GZ = np.meshgrid(gx + vp.STEP / 2, gz + vp.STEP / 2)
playable = (GX >= -12.6) & (GX <= 12.6) & (GZ >= 1.2) & (GZ <= 72.5)
blocked = np.zeros(world.shape, bool)
for ob in obstacles:
    blocked |= (np.abs(GX - ob['cx']) <= ob['hw'] + 0.36) & (np.abs(GZ - ob['cz']) <= ob['hd'] + 0.36)
walk = ((world == 1) | doubt) & playable & ~blocked
print("centros caminhaveis por classe do pixel central:")
for cls, nm in ((1, 'CHAO'), (2, 'VEG'), (3, 'OBJ'), (4, 'AGUA'), (5, 'FUNDO')):
    m = walk & (world == cls)
    print(f"  {nm}: {int(m.sum())}")
    if cls in (3, 5) and m.sum():
        izs, ixs = np.where(m)
        pts = {}
        for iz, ix in zip(izs, ixs):
            x, z = round(float(gx[ix] + 0.025), 2), round(float(gz[iz] + 0.025), 2)
            pts.setdefault((round(z // 3 * 3), round(x // 3 * 3)), []).append((x, z))
        for k in sorted(pts):
            print('    faixa Z/X', k, 'n=', len(pts[k]), 'ex:', pts[k][:3])
m = walk & (world != 1)
print("centros nao-CHAO caminhaveis (via duvida):", int(m.sum()), "de", int(walk.sum()))
