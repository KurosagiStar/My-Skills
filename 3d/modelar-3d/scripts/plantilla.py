# <Nombre>, según conceptos/<nombre>-elegido.webp. Origen en el suelo, en el centro; el frente es +z:
#   blender -b --factory-startup -P <nombre>.py [-- --vistas]   -> <nombre>.blend y <nombre>.png
import sys, os; AQUI = os.path.dirname(os.path.abspath(__file__)); NOMBRE = os.path.splitext(os.path.basename(__file__))[0]
sys.path[:0] = [os.path.expanduser('~/.claude/skills/modelar-3d/lib'), AQUI]
from puesto import *
Z = lambda z: T((0, 0, z)); SUELO = lambda y: plano((0, y, 0), (1, 0, 0), (0, 0, -1)) # en SUELO, la y del dibujo es -z
COLOR.update(cuerpo='FFEFD6', banda='F7A8D0', base='6FD2D4', rotulo='D3269F', suelo='A9A29B')
def redondo(x0, x1, y0, y1, r, n=6):
    """Rectángulo de esquinas redondas, en sentido antihorario."""
    return [(cx + r * math.cos(a), cy + r * math.sin(a)) for cx, cy, g in ((x1 - r, y1 - r, 0), (x0 + r, y1 - r, 90), (x0 + r, y0 + r, 180), (x1 - r, y0 + r, 270)) for k in range(n + 1) for a in [math.radians(g + 90 * k / n)]]
def losa(c, hx, z0, z1, y0, y1, r, bis=.1): return cara_plana(plancha(c, redondo(-hx + bis, hx - bis, -z1 + bis, -z0 - bis, r), y1 - y0, SUELO(y0), bis, 3))

with carpeta('Base'): losa('base', 4.5, -3, 3, 0, .8, .35, .13)
with carpeta('Cuerpo'):
    losa('banda', 3.55, -2.1, 2.1, .75, 1.7, .22); losa('cuerpo', 3.4, -2, 2, 1.6, 5.6, .18, .06); losa('blanco', 3.9, -2.5, 2.5, 5.5, 6.3, .3, .12)
with carpeta('Rotulo'):
    cara_plana(plancha('rotulo', redondo(-3.2, 3.2, 3.9, 5.4, .3), .5, Z(2), .1, 3)); PALABRA = 'SHOP'
    with fundido(.026, 5000, 'blanco', suave=3): # voxel, triángulos
        o = texto('blanco', PALABRA, 2, Matrix.Identity(4), FUENTE, .14, 1.16, .05); letras_bien(o, len(PALABRA)); v = [EJES.inverted() @ w.co for w in o.data.vertices]
        x0, x1, y0, y1 = min(p.x for p in v), max(p.x for p in v), min(p.y for p in v), max(p.y for p in v)
        o.data.transform(EJES @ T((0, 4.65, 2.6)) @ Matrix.Diagonal((4.4 / (x1 - x0), 1 / (y1 - y0), .7, 1)) @ T((-(x0 + x1) / 2, -(y0 + y1) / 2, 0)) @ EJES.inverted())

with carpeta('Suelo (solo referencia)'): caja('suelo', -200, 200, -1, -.01, -200, 200, 0, ref=True)
tot = {}
for c in bpy.data.collections:
    for o in c.objects: o.data.calc_loop_triangles(); tot[c.name] = tot.get(c.name, 0) + len(o.data.loop_triangles)
print('TRIANGULOS', tot)
bpy.ops.wm.save_as_mainfile(filepath=f'{AQUI}/{NOMBRE}.blend')
imagen(f'{AQUI}/{NOMBRE}.png', (-25, 37, 41), (0, 3.5, 0), 15.5, (1200, 1200), 48) # ajústala a la del concepto antes de tocar nada más
if '--vistas' in sys.argv:
    for n, ojo in (('frente', (0, 6.5, 24)), ('lado', (17, 9, 15)), ('atras', (12, 12, -20))): imagen(f'{AQUI}/vista-{n}.png', ojo, (0, 4, 0), 30, (900, 900), 32)
