# Piezas comunes de los edificios del lobby: barquillo, crema derretida, helados y toldos, en colores planos.
# Se trabaja con los ejes de Roblox (x derecha, y arriba, z hacia el frente), en studs; al guardar cada pieza pasa a los de Blender.
import bpy, bmesh, math, random
from contextlib import contextmanager
from mathutils import Vector, Matrix
from detalle import EJES, plano
bpy.ops.wm.read_homefile(use_empty=True)
S = bpy.context.scene
COLOR = dict(barquillo='DDA35C', tejado='DDA35C', relieve='E6B470', crema='FFEBD2', rosa='F2A3BC', fresa='EA74A2', menta='A6DDCC', turquesa='3DB8AC', cereza='CE1F2E',
    rabillo='7A3B22', blanco='FFFFFF', pared='F6BDB6', acero='B9BFCA', oscuro='3A3F55', choco='7A4A2E', amarillo='EFCB66', metal='EDE4DE', luz='A6ECFA', calida='FFE3AE')
piezas = {}
@contextmanager
def fundido(voxel, caras, *colores, suave=6):
    """Lo que se cree dentro con esos colores acaba en una sola malla del primer color: Voxel Remesh, suavizado y unas 'caras' triángulos."""
    antes = {c: len(piezas.get(c, [])) for c in colores}; yield
    l = [o for c in colores for o in piezas.get(c, [])[antes[c]:]]
    for c in colores: piezas[c] = piezas.get(c, [])[:antes[c]]
    bpy.ops.object.select_all(action='DESELECT')
    for o in l: o.select_set(True)
    bpy.context.view_layer.objects.active = l[0]
    if len(l) > 1: bpy.ops.object.join()
    o = bpy.context.object
    def aplica(tipo, **k):
        m = o.modifiers.new('m', tipo)
        for a, v in k.items(): setattr(m, a, v)
        bpy.ops.object.modifier_apply(modifier='m')
    aplica('REMESH', mode='VOXEL', voxel_size=voxel); aplica('SMOOTH', factor=.5, iterations=suave)
    o.data.calc_loop_triangles(); aplica('DECIMATE', ratio=min(1, caras / len(o.data.loop_triangles)))
    o.data.materials.clear(); o.data.materials.append(material(colores[0])); o.data.shade_smooth(); piezas[colores[0]].append(o)
def lineal(h): return [((c / 255 + .055) / 1.055) ** 2.4 if c > 10 else c / 3294.6 for c in bytes.fromhex(h)] + [1]
def material(c):
    m = bpy.data.materials.get(c)
    if not m:
        m = bpy.data.materials.new(c); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
        b.inputs['Base Color'].default_value = lineal(COLOR[c]); b.inputs['Roughness'].default_value = .25 if c == 'cereza' else .55
        if c == 'metal': b.inputs['Metallic'].default_value = .55; b.inputs['Roughness'].default_value = .32
        if c in ('luz', 'calida'): b.inputs['Emission Color'].default_value = lineal(COLOR[c]); b.inputs['Emission Strength'].default_value = .3 if c == 'luz' else 1 # en Roblox, material Neon
    return m
def guarda(c, bm, ref=False, angulo=40):
    """ref: solo sale en la imagen, no se exporta."""
    bm.transform(EJES); bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if not any(e.is_boundary for e in bm.edges) and bm.calc_volume(signed=True) < 0: bmesh.ops.reverse_faces(bm, faces=bm.faces) # Blender a veces las deja hacia dentro, y Roblox no las dibuja
    me = bpy.data.meshes.new(c); bm.to_mesh(me); bm.free(); me.materials.append(material(c))
    o = bpy.data.objects.new(c, me); S.collection.objects.link(o)
    me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(angulo))
    if not ref: piezas.setdefault(c, []).append(o)
    return o
def caja(c, x0, x1, y0, y1, z0, z1, bis=.15, seg=2, mat=None, ref=False):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    for v in bm.verts: v.co = Vector(((x0 + x1) / 2 + v.co.x * (x1 - x0), (y0 + y1) / 2 + v.co.y * (y1 - y0), (z0 + z1) / 2 + v.co.z * (z1 - z0)))
    if bis: bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bis, segments=seg, profile=.5, affect='EDGES', clamp_overlap=True)
    if mat: bm.transform(mat)
    return guarda(c, bm, ref)
def anillos(bm, an, tapas=True):
    n = len(an[0])
    for p, q in zip(an, an[1:]):
        for k in range(n): bm.faces.new((p[k], p[(k + 1) % n], q[(k + 1) % n], q[k]))
    if tapas: bm.faces.new(an[0]); bm.faces.new(an[-1])
def torno(c, centro, perfil, n=20, mat=None, ref=False):
    """perfil: (radio, altura) de abajo arriba."""
    bm = bmesh.new()
    anillos(bm, [[bm.verts.new((r * math.cos(k * math.tau / n), y, r * math.sin(k * math.tau / n))) for k in range(n)] for r, y in perfil])
    if mat: bm.transform(mat)
    bm.transform(Matrix.Translation(centro)); return guarda(c, bm, ref)
def aro(c, centro, perfil, n=48):
    """Anillo de una pieza: perfil cerrado (radio, altura) girado alrededor del eje."""
    bm = bmesh.new(); an = [[bm.verts.new((r * math.cos(k * math.tau / n), y, r * math.sin(k * math.tau / n))) for k in range(n)] for r, y in perfil]
    anillos(bm, an + an[:1], False); bm.transform(Matrix.Translation(centro)); return guarda(c, bm, angulo=50)
def tubo(c, pts, r, n=8, r1=None):
    bm = bmesh.new(); P = [Vector(p) for p in pts]; an = []
    for i, p in enumerate(P):
        d = (P[min(i + 1, len(P) - 1)] - P[max(i - 1, 0)]).normalized(); u = d.orthogonal().normalized() if i == 0 else (u - d * u.dot(d)).normalized(); v = d.cross(u)
        q = r + ((r1 or r) - r) * i / (len(P) - 1); an.append([bm.verts.new(p + q * (u * math.cos(k * math.tau / n) + v * math.sin(k * math.tau / n))) for k in range(n)])
    anillos(bm, an); return guarda(c, bm)
def entre(tabla, t):
    """Curva suave que pasa por los puntos (t, valor) de la tabla."""
    i = max(0, min(len(tabla) - 2, sum(t >= q[0] for q in tabla) - 1)); g = lambda k: tabla[max(0, min(len(tabla) - 1, k))]
    (t0, p0), (t1, p1), (t2, p2), (t3, p3) = g(i - 1), g(i), g(i + 1), g(i + 2); h = t2 - t1; u = (t - t1) / h; m1 = (p2 - p0) / max(1e-6, t2 - t0) * h; m2 = (p3 - p1) / max(1e-6, t3 - t1) * h
    return (2 * u**3 - 3 * u**2 + 1) * p1 + (u**3 - 2 * u**2 + u) * m1 + (3 * u**2 - 2 * u**3) * p2 + (u**3 - u**2) * m2
GRANDE = [(0, .86), (.05, .98), (.14, 1), (.3, .93), (.45, .82), (.58, .67), (.7, .5), (.8, .34), (.9, .16), (1, .012)] # silueta: radio según la altura
BAJO = [(0, .82), (.08, .98), (.2, 1), (.4, .9), (.6, .74), (.76, .58), (.89, .42), (1, .26)] # el de los cucuruchos, chato para llevar la cereza
def remolino(c, centro, R, H, silueta=GRANDE, bandas=3, vueltas=1.2, hondo=.3, gancho=.15, giro=0., niveles=44):
    """Helado de máquina: pocas bandas anchas que suben hacia la derecha, con canto marcado, escalón entre una y otra y punta en gancho."""
    fases = [0, .06, .16, .3, .42, .6, .8, .93]; bm = bmesh.new(); an = []
    def canto(f): return math.sin(f / .3 * math.pi / 2) ** .8 if f < .3 else math.cos((f - .3) / .7 * math.pi / 2) ** .75
    for i in range(niveles + 1):
        t = i / niveles; q = entre(silueta, t) * R; w = giro - vueltas * math.tau * (1 - (1 - t) ** 1.5); f = max(0, t - .5) / .5
        dx = R * gancho * (2.6 * f * f * (1 - f) * 2.2 - 1.15 * f ** 5) # el cuello se va a un lado y la punta vuelve
        an.append([bm.verts.new((dx + e * math.cos(a), H * t, e * math.sin(a))) for b in range(bandas) for u in fases for e in [q * (1 - hondo + hondo * canto(u))] for a in [(b + u) * math.tau / bandas + w]])
    anillos(bm, an); bm.transform(Matrix.Translation(centro)); return guarda(c, bm, angulo=33)
def lomo(c, x0, x1, y, z, ry, rz, ola, confites=0, e=1.):
    """Capa de crema tumbada a lo largo de x, de sección ovalada, que sube y baja según ola(x)."""
    bm = bmesh.new(); an = []; n = max(12, int((x1 - x0) / .5)); pot = lambda v, e: math.copysign(abs(v) ** e, v)
    for i in range(n + 1):
        u = i / n; x = x0 + (x1 - x0) * u; k = max(.05, math.sqrt(max(0, 1 - max(0, 1 - min(x - x0, x1 - x) / 1.1) ** 2)))
        an.append([bm.verts.new((x, y + ola(x) + ry * k * pot(math.sin(a), .7), z + (rz - .9 * (1 - k)) * pot(math.cos(a), .5))) for j in range(28) for a in [j * math.tau / 28]])
    for i in range(confites): # repartidos a lo largo, por el frente y el canto de arriba
        g = lambda a: Vector((0, ry * pot(math.sin(a), .7), rz * pot(math.cos(a), .5))); a = azar.uniform(.35, 1.15); x = x0 + 1.2 + (x1 - x0 - 2.4) * (i + azar.uniform(.2, .8)) / confites
        t = g(a + .02) - g(a - .02); confite(Matrix.Translation((x, y + ola(x) + g(a).y, z + g(a).z)) @ Matrix.Rotation(-math.atan2(-t.z, t.y), 4, 'X'), 0, 0, .06, e)
    anillos(bm, an); return guarda(c, bm)
def cereza(centro, r, giro=0):
    x, y, z = centro
    torno('cereza', (x, y, z), [(r * math.sin(a) * (1 - .1 * math.cos(a)), r - r * .92 * math.cos(a) - (.22 * r if k == 12 else 0)) for k in range(13) for a in [max(.12, min(math.pi - .2, k * math.pi / 12))]], 28)
    g = Matrix.Rotation(giro, 3, 'Y')
    tubo('rabillo', [Vector(centro) + g @ Vector((.55 * r * t * t, r * 1.65 + 1.5 * r * t, 0)) for t in (0, .2, .4, .6, .8, 1)], .09 * r + .03, 8)
def cucurucho(centro, e, sabor):
    """Barquillo con helado y cereza; centro es la punta de abajo."""
    x, y, z = centro
    n = 7; paso = 1.45; W = n * paso * math.sqrt(2) # la vuelta entera lleva un número justo de rombos
    def enrolla(u, v, h):
        t = v / 5.8; r = (.3 + 1.7 * t) * e + h * e * (.35 + .65 * t); a = u * math.tau / W; return Vector((r * math.cos(a), 5 * e * t, r * math.sin(a)))
    barquillo(Matrix.Translation(centro), [(0, 0), (W, 0), (W, 5.3), (0, 5.3)], paso, .6, .32, 0, enrolla)
    torno('barquillo', centro, [(.02, -.12 * e), (.2 * e, -.08 * e), (.33 * e, .02 * e)], 16)
    torno('barquillo', (x, y + 4.45 * e, z), [(1.7 * e, 0), (2.2 * e, .02 * e), (2.32 * e, .14 * e), (2.32 * e, .36 * e), (2.2 * e, .48 * e), (2.2 * e, .54 * e), (2.42 * e, 1.5 * e), (2.4 * e, 1.64 * e), (2.2 * e, 1.7 * e)], 32)
    remolino(sabor, (x, y + 5.75 * e, z), 2.75 * e, 4.9 * e, BAJO, 3, 1.3, .23, 0, 1.)
    cereza((x, y + 10.2 * e, z), .95 * e)
def barquillo(m, esquinas, paso=3., ancho=1.1, alto=.45, fondo=.6, dobla=None, fino=True, angulo=70):
    """Rejilla de barquillo en una sola superficie: los lomos nacen de la base con curva suave y la malla sigue sus diagonales.
    Se recorta al polígono convexo de esquinas (sentido antihorario) y se cierra por detrás. dobla(x, y, h) la enrolla en otra forma."""
    q = [f * ancho for f in ((-.5, -.33, -.16, 0, .16, .33, .5) if fino else (-.5, -.2, .2, .5))]; lomo = lambda d: .5 + .5 * math.cos(math.pi * min(1, abs(d) / (ancho / 2)))
    xs = [p[0] for p in esquinas]; ys = [p[1] for p in esquinas]; k0 = int((abs(min(xs)) + abs(max(xs)) + max(ys) - min(ys)) / paso) + 2
    pts = [(k * paso + d, lomo(d)) for k in range(-k0, k0 + 1) for d in q]; bm = bmesh.new(); R = math.sqrt(.5); vale = {}
    dentro = lambda x, y: min(xs) - paso <= x <= max(xs) + paso and min(ys) - paso <= y <= max(ys) + paso
    def v(i, j):
        if (i, j) not in vale:
            (a, ha), (b, hb) = pts[i], pts[j]; vale[i, j] = bm.verts.new(((a - b) * R, (a + b) * R, alto * (ha + hb - ha * hb)))
        return vale[i, j]
    for i in range(len(pts) - 1):
        for j in range(len(pts) - 1):
            if dentro((pts[i][0] - pts[j][0]) * R, (pts[i][0] + pts[j][0]) * R): bm.faces.new((v(i, j), v(i + 1, j), v(i + 1, j + 1), v(i, j + 1)))
    for a, b in zip(esquinas, esquinas[1:] + esquinas[:1]):
        e = Vector((b[0] - a[0], b[1] - a[1], 0)); bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], plane_co=(*a, 0), plane_no=(e.y, -e.x, 0), clear_outer=True)
    if fondo: # cierra el volumen para poder fundirlo con lo demás
        g = bmesh.ops.extrude_edge_only(bm, edges=[x for x in bm.edges if x.is_boundary])
        for x in g['geom']:
            if isinstance(x, bmesh.types.BMVert): x.co.z = -fondo
        bmesh.ops.holes_fill(bm, edges=[x for x in bm.edges if x.is_boundary])
    if dobla:
        for x in bm.verts: x.co = dobla(*x.co)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.01)
    bm.transform(m); return guarda('barquillo', bm, angulo=angulo)
def curva(c, cv, m):
    o = bpy.data.objects.new('t', cv); S.collection.objects.link(o); dg = bpy.context.evaluated_depsgraph_get(); me = bpy.data.meshes.new_from_object(o.evaluated_get(dg))
    bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.005); bmesh.ops.dissolve_limit(bm, angle_limit=.03, verts=bm.verts, edges=bm.edges); bm.transform(m); bpy.data.objects.remove(o); return guarda(c, bm, angulo=50)
def plancha(c, pts, grueso, m, bis=.3, res=2):
    """Silueta 2D rellena con los cantos redondeados."""
    cv = bpy.data.curves.new('t', 'CURVE'); cv.dimensions = '2D'; cv.fill_mode = 'BOTH'; cv.extrude = max(0, grueso / 2 - bis); cv.bevel_depth = bis; cv.bevel_resolution = res
    s = cv.splines.new('POLY'); s.points.add(len(pts) - 1); s.use_cyclic_u = True
    for p, q in zip(s.points, pts): p.co = (*q, 0, 1)
    return curva(c, cv, m @ Matrix.Translation((0, 0, grueso / 2)))
def texto(c, t, alto, m, fuente, grueso=.7, espacio=1.08, fino=0., junta={}):
    cv = bpy.data.curves.new('t', 'FONT'); cv.body = t; cv.font = bpy.data.fonts.load(fuente); cv.size = alto; cv.align_x = 'CENTER'; cv.align_y = 'CENTER'; cv.extrude = grueso / 2; cv.bevel_depth = .1; cv.bevel_resolution = 1; cv.resolution_u = 10; cv.space_character = espacio; cv.offset = -fino
    for i, k in junta.items(): cv.body_format[i].kerning = k # acerca (negativo) la letra i a la siguiente
    return curva(c, cv, m)
azar = random.Random(4)
def confite(m, x, y, z, e=1.):
    a = azar.uniform(0, math.pi); g = m @ Matrix.Translation((x, y, z)) @ Matrix.Rotation(a, 4, 'Z')
    torno(azar.choice(['fresa', 'turquesa', 'amarillo']), (0, 0, 0), [(.07 * e, -.5 * e), (.17 * e, -.38 * e), (.17 * e, .38 * e), (.07 * e, .5 * e)], 6, g)
def manto(c, m, x0, x1, arriba, base, gotas, grueso=.8, sube=0., confites=0, e=1., hueco=0.):
    """Crema derretida sobre un plano: cuelga desde 'arriba' hasta 'base' y cada gota es (x, largo, media anchura)."""
    def bajo(x):
        y = base + .2 * math.sin(x * 1.3 + x0)
        for g, l, w in gotas:
            t = abs(x - g) / w; k = min(w, l)
            if t < 1: y = min(y, base - l + k - k * math.sqrt(1 - t * t)) # costados rectos y punta redonda
            q = min(1.1 * w, .7 * l); d = abs(x - g) - w
            if 0 <= d < q: y = min(y, base - q + math.sqrt(q * q - (q - d) ** 2)) # arranque en curva
        lado = min(1, max(0, min(x - x0, x1 - x)) / .9); return arriba - (arriba - y) * math.sqrt(1 - (1 - lado) ** 2)
    n = max(24, int((x1 - x0) / .16)); X = [x0 + (x1 - x0) * i / n for i in range(n + 1)]; Y = [bajo(x) for x in X]
    P = [Vector(q) for q in zip(X, Y)]; Q = [P[0]]; paso = .17 # puntos a igual distancia por el contorno: al suavizar, los costados siguen rectos
    for a, b in zip(P, P[1:]):
        k = max(1, round((b - a).length / paso)); Q += [a.lerp(b, h / k) for h in range(1, k + 1)]
    for _ in range(10): Q = [Q[0]] + [(a + 2 * b + c_) / 4 for a, b, c_ in zip(Q, Q[1:], Q[2:])] + [Q[-1]]
    pts = [tuple(q) for q in Q]; plancha(c, pts[1:-1] + [(x1 - .9 + .9 * math.cos(a), arriba + .9 * math.sin(a)) for k in range(6) for a in [k * math.pi / 10]] + [(x0 + .9 - .9 * math.cos(a), arriba + .9 * math.sin(a)) for k in range(5, -1, -1) for a in [k * math.pi / 10]], grueso, m @ Matrix.Translation((0, 0, sube)), min(.36, grueso * .45))
    for i in range(confites): # repartidos, sin montones
        x = x0 + .9 + (x1 - x0 - 1.8) * (i + azar.uniform(.2, .8)) / confites; y0 = bajo(x) + .5 * e
        if y0 < arriba - .3 - hueco: confite(m, x, azar.uniform(y0, max(y0, arriba - .3 - hueco)), sube + grueso + .06, e)
def toldo(x0, x1, y0, z0, y1, z1, colores, paso=2., solo=None):
    """Rayas que bajan de (y0, z0) a (y1, z1) con un poco de panza y terminan en ondas."""
    n = round((x1 - x0) / paso); perfil = [(y0 + (y1 - y0) * t + .35 * math.sin(math.pi * t), z0 + (z1 - z0) * t) for t in (0, .25, .5, .75, 1)]
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; c = colores[i % len(colores)]
        if solo not in (None, c): continue
        bm = bmesh.new()
        anillos(bm, [[bm.verts.new(p) for p in ((a, y, z), (b, y, z), (b, y - .35, z - .1), (a, y - .35, z - .1))] for y, z in perfil]); guarda(c, bm)
        r = (b - a) / 2; plancha(c, [((r - .12) * math.cos(t), (r - .1) * 1.25 * math.sin(t)) for k in range(11) for t in [-math.pi * k / 10]] , .4, Matrix.Translation(((a + b) / 2, y1 - .05, z1 - .2)), .1, 1)
def exporta(nombre, carpeta):
    """Une por color y guarda un .glb con una malla por color. Devuelve triángulos y medidas."""
    datos = {}
    for c, l in piezas.items():
        bpy.ops.object.select_all(action='DESELECT')
        for o in l: o.select_set(True)
        bpy.context.view_layer.objects.active = l[0]
        if len(l) > 1: bpy.ops.object.join()
        o = bpy.context.object; o.name = o.data.name = f'{nombre}_{c}'; piezas[c] = [o]; o.data.calc_loop_triangles(); datos[c] = len(o.data.loop_triangles)
    bpy.ops.object.select_all(action='DESELECT')
    for l in piezas.values(): l[0].select_set(True)
    bpy.ops.export_scene.gltf(filepath=f'{carpeta}/{nombre}.glb', export_format='GLB', use_selection=True, export_apply=True)
    assert max(datos.values()) <= 20000, f'Roblox no acepta mallas de más de 20.000 triángulos: {datos}'
    return datos
def imagen(ruta, ojo, mira, fov=70, tam=(1456, 1080), muestras=96, region=None, cielo='A9D8F5'):
    """Misma cámara que la captura del juego: ojo y mira en ejes de Roblox, fov vertical."""
    S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences
    try: pr.compute_device_type = 'OPTIX'; pr.get_devices(); [setattr(d, 'use', True) for d in pr.devices]; S.cycles.device = 'GPU'
    except Exception as e: print('sin GPU', e)
    S.cycles.samples = muestras; S.cycles.use_denoising = True; S.view_settings.view_transform = 'Standard'; S.render.resolution_x, S.render.resolution_y = tam
    w = bpy.data.worlds.new('w'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[0].default_value = lineal(cielo); w.node_tree.nodes['Background'].inputs[1].default_value = .75
    l = bpy.data.objects.new('sol', bpy.data.lights.new('sol', 'SUN')); l.data.energy = 2.6; l.data.angle = .05; l.data.color = (1, .95, .86); S.collection.objects.link(l)
    l.rotation_euler = (EJES.to_3x3() @ Vector((-.45, -1, -.55))).to_track_quat('-Z', 'Y').to_euler()
    k = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); S.collection.objects.link(k); S.camera = k; k.data.sensor_fit = 'VERTICAL'; k.data.angle = math.radians(fov); k.data.clip_end = 2000
    a, b = EJES @ Vector(ojo), EJES @ Vector(mira); k.location = a; k.rotation_euler = (b - a).to_track_quat('-Z', 'Y').to_euler(); S.render.use_border = S.render.use_crop_to_border = bool(region)
    if region: x0, y0, x1, y1 = region; S.render.border_min_x, S.render.border_max_x, S.render.border_min_y, S.render.border_max_y = x0, x1, 1 - y1, 1 - y0
    S.render.filepath = ruta; bpy.ops.render.render(write_still=True)
    for o in (l, k): bpy.data.objects.remove(o)
