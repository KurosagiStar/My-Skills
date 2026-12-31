"""Edificio común de los puestos del lobby (UPGRADE, MASCOTAS): estructura, toldo, tejado con crema y rótulo. Lo usan upgrade.py y mascotas.py; gacha.py, solo sus ayudantes."""
import os, glob
from dulce import *
FUENTE = sorted(glob.glob(os.environ['LOCALAPPDATA'] + '/Roblox/Versions/*/content/fonts/FredokaOne-Regular.ttf'))[-1]
COLOR.update(agua='7ECBC4')
T = Matrix.Translation; giro = lambda g, e: Matrix.Rotation(math.radians(g), 4, e)
def mueve(o, m): o.data.transform(EJES @ m @ EJES.inverted()); return o
def bola(c, x, y, z, a, b=None, d=None, n=14):
    """Elipsoide de semiejes a, b, d."""
    return mueve(torno(c, (0, 0, 0), [(math.sin(t), -math.cos(t)) for k in range(n // 2 + 1) for t in [max(.05, min(math.pi - .05, k * math.pi / (n // 2)))]], n), T((x, y, z)) @ Matrix.Diagonal((a, b or a, d or a, 1)))
@contextmanager
def carpeta(nombre):
    """Lo que se cree dentro va a una carpeta de Blender: así se edita y se le da presupuesto al unir."""
    yield
    c = bpy.data.collections.new(nombre); S.collection.children.link(c)
    for o in list(S.collection.objects): S.collection.objects.unlink(o); c.objects.link(o)
def solido(c, splines, grueso, m, bis=.2, res=2):
    """Como plancha, pero con agujeros: el primer contorno es el de fuera."""
    cv = bpy.data.curves.new('t', 'CURVE'); cv.dimensions = '2D'; cv.fill_mode = 'BOTH'; cv.extrude = grueso / 2 - bis; cv.bevel_depth = bis; cv.bevel_resolution = res; cv.offset = -bis
    for pts in splines:
        s = cv.splines.new('POLY'); s.points.add(len(pts) - 1); s.use_cyclic_u = True
        for p, q in zip(s.points, pts): p.co = (*q, 0, 1)
    return curva(c, cv, m)
def suaviza(pts, n=6, cierra=True):
    """Curva que pasa por los puntos (Catmull-Rom)."""
    N = len(pts); g = (lambda i: Vector(pts[i % N])) if cierra else (lambda i: Vector(pts[max(0, min(N - 1, i))])); r = []
    for i in range(N if cierra else N - 1):
        a, b, c, d = g(i - 1), g(i), g(i + 1), g(i + 2)
        for k in range(n): t = k / n; r.append(.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return [tuple(p) for p in r] + ([] if cierra else [tuple(pts[-1])])

def cara_plana(o):
    """Las caras grandes mandan en el sombreado: sin manchas en las piezas planas de canto redondo."""
    bpy.context.view_layer.objects.active = o; m = o.modifiers.new('n', 'WEIGHTED_NORMAL'); m.keep_sharp = True; m.weight = 100; bpy.ops.object.modifier_apply(modifier='n')
def letras_bien(o, n):
    """Al afinar la letra Blender puede comerse alguna: tiene que haber n islas de tamaño parecido."""
    padre = list(range(len(o.data.vertices)))
    def raiz(i):
        while padre[i] != i: padre[i] = padre[padre[i]]; i = padre[i]
        return i
    for e in o.data.edges: padre[raiz(e.vertices[0])] = raiz(e.vertices[1])
    islas = {}
    for v in o.data.vertices: islas.setdefault(raiz(v.index), []).append(v.co)
    altos = [max(max(c) - min(c) for c in zip(*l)) for l in islas.values()]; assert len(altos) == n and min(altos) > .7 * max(altos), f'letras rotas: {altos}'
def puesto(panel, letrero, ancho, centro, junta={}):
    """panel: el de la Hoja del edificio, que debe tener la celda 'barquillo'. ancho y centro: los de las letras."""
    with carpeta('Estructura'):
        caja('barquillo', -16, 16, .3, 13.4, -9, -8.4, 0); caja('crema', -13.7, 13.7, 3, 13.4, -3.4, -2.9, 0) # fondo exterior y pared de dentro
        with fundido(.11, 3200, 'crema', suave=5):
            caja('crema', -13.9, 13.9, 3.45, 4.1, -3, 1.3, .2)
            for s in (-1, 1):
                a, b = sorted((13.6 * s, 16.4 * s)); caja('crema', a, b, 1.6, 13.5, -1.6, 1.6, .22); caja('crema', a, b, 1.6, 13.5, -9.2, -7.4, .22)
                a, b = sorted((13.6 * s, 14.2 * s)); caja('crema', a, b, 3, 13.5, -3.4, -1, 0)
        for s in (-1, 1):
            a, b = sorted((13.25 * s, 16.75 * s)); caja('rosa', a, b, 0, 2.6, -1.95, 1.95, .45, 4); caja('rosa', a, b, 0, 2.6, -9.5, -7.1, .45, 4)
            a, b = sorted((15 * s, 15.9 * s)); caja('barquillo', a, b, .3, 13.4, -7.6, -1.4, 0)
            panel('barquillo', plano((15.93 * s, 0, -4.5), (0, 0, -s), (0, 1, 0)), -3, 3, .6, 13.4)
            a, b = sorted((15.8 * s, 16.45 * s)); caja('agua', a, b, 0, .75, -7.4, -1.6, .1)
        caja('agua', -13.6, 13.6, 0, .75, .4, 1.35, .1)
        caja('barquillo', -13.7, 13.7, .3, 3.5, .1, .75, 0); panel('barquillo', plano((0, 0, .95), (1, 0, 0), (0, 1, 0)), -13.65, 13.65, .7, 3.5)
    with carpeta('Toldo y cornisa'):
        caja('menta', -17.4, 17.4, 13.4, 14.65, -10, 2.2, .3)
        for c in ('rosa', 'menta'):
            with fundido(.08, 2100 if c == 'rosa' else 1900, c, suave=5): toldo(-14.5, 14.5, 13.6, 1.4, 12.1, 4.7, ('rosa', 'menta'), paso=29 / 17, solo=c)
        for s in (-1, 1): tubo('crema', [(14.3 * s, 12.6, 1.5), (14.3 * s, 11.9, 4.2)], .13, 8)

    # pretil de barquillo con la crema derretida por encima
    F = plano((0, 14.6, 1.2), (1, 0, 0), (0, 1, 0)); lados = {s: plano((16.5 * s, 14.6, -4), (0, 0, -s), (0, 1, 0)) for s in (-1, 1)}; ATRAS = plano((0, 14.6, -9.2), (-1, 0, 0), (0, 1, 0))
    with carpeta('Tejado'):
        caja('barquillo', -16.45, 16.45, 14.5, 17.2, -9.2, 1.2, 0)
        panel('barquillo', T((0, 0, .1)) @ F, -16.4, 16.4, -.05, 2.25)
        for s in (-1, 1): panel('barquillo', T((.03 * s, 0, 0)) @ lados[s], -5.1, 5.1, -.05, 2.25)
        for s in (-1, 1):
            for z in (1.2, -9.2): caja('barquillo', 16.5 * s - .38, 16.5 * s + .38, 14.5, 17.2, z - .38, z + .38, .12)
    with carpeta('Crema del tejado'):
        with fundido(.12, 5200, 'crema', suave=9):
            caja('crema', -17.05, 17.05, 16.95, 18, -9.85, 1.8, .5, 4)
            for i in range(9): # lomos bajos: la crema no queda plana
                x = -13 + 3.25 * i; torno('crema', (x, 17.2, -4 + 1.4 * math.sin(2.1 * i)), [(3.4, 0), (3.2, .45), (2.2, .82), (1, .95), (.05, 1)], 20)
            manto('crema', F, -17.1, 17.1, 2.4, 2.35, [(-15.9, .3, .7), (-13.3, .75, 1), (12.6, 1.6, .85), (15.9, .5, .8)], .8, -.1, 14, hueco=-.75)
            for s in (-1, 1): manto('crema', lados[s], -5.9, 5.9, 2.4, 2.35, [(-4.2 * s, 1.35, .75), (-.6, .7, 1.1), (3 * s, 1.5, .8)], .8, -.1, 7, hueco=-.75)
            manto('crema', ATRAS, -17.1, 17.1, 2.4, 2.35, [(-11, 1, 1.2), (-3, .7, 1.5), (6, 1.3, 1), (13, .8, 1.4)], .85, -.1, 0)
        with fundido(.1, 700, 'rosa', suave=6):
            for x, z, r in ((12.6, -3.6, 3), (-13.4, -5, 2.2)):
                pts = [((r + .28 * math.sin(3 * a + x)) * math.cos(a), (r * .75 + .25 * math.sin(2 * a)) * math.sin(a)) for k in range(40) for a in [k * math.tau / 40]]; plancha('rosa', pts, .75, plano((x, 17.68, z), (1, 0, 0), (0, 0, -1)), .3)
        for i in range(26):
            x, z = azar.uniform(-16, 16), azar.uniform(-8.8, .9)
            if abs(x) > 10.6 or z < -4: confite(plano((x, 18.2 if abs(x) < 15 else 18.05, z), (1, 0, 0), (0, 0, -1)), 0, 0, .05)

    with carpeta('Rotulo'):
        caja('rosa', -10, 10, 14.65, 19.75, .5, 2.55, .32, 3); caja('turquesa', -9.25, 9.25, 15.4, 19, 2.2, 2.8, .08, 1)
        with fundido(.06, 3600, 'blanco', suave=4):
            o = texto('blanco', letrero, 3.4, Matrix.Identity(4), FUENTE, .55, 1.25, .07, junta); letras_bien(o, len(letrero)); v = [EJES.inverted() @ w.co for w in o.data.vertices]; x0, x1, y0, y1 = min(p.x for p in v), max(p.x for p in v), min(p.y for p in v), max(p.y for p in v)
            o.data.transform(EJES @ T((centro, 17.1, 3.02)) @ Matrix.Diagonal((ancho / (x1 - x0), 2.55 / (y1 - y0), 1, 1)) @ T((-(x0 + x1) / 2, -(y0 + y1) / 2, 0)) @ EJES.inverted())
        rot = T((0, 0, 2.35))
        for x0, x1, gotas in ((-10.3, -4.9, [(-9.8, 2, .3), (-8.1, 1.95, .27)]), (4.9, 10.4, [(7.95, 1.3, .36), (9.7, 2.55, .42)])):
            with fundido(.08, 1500, 'crema', suave=7):
                caja('crema', x0, x1, 19.4, 20.05, .25, 2.9, .34, 4); manto('crema', rot, x0, x1, 19.25, 19.24, gotas, .55, .2, 4, .75, hueco=-.6)
            for i in range(3): confite(plano((x0 + .8 + (x1 - x0 - 1.6) * i / 2, 20.09, azar.uniform(.7, 2.3)), (1, 0, 0), (0, 0, -1)), 0, 0, .04, .75)
