"""Funciones para unir un edificio en una malla ligera de Roblox. Las usan los unir.py de cada modelo."""
import bpy, bmesh, math, random
from mathutils import Vector, Matrix
from mathutils.bvhtree import BVHTree
D = bpy.data; S = bpy.context.scene; C = bpy.context
tris = lambda me: sum(len(p.vertices) - 2 for p in me.polygons)
def activa(o):
    bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); C.view_layer.objects.active = o
def junta(l, nombre):
    """Copia con modificadores y transformaciones aplicados, en una malla."""
    dg = C.evaluated_depsgraph_get(); bm = bmesh.new(); mats = []
    for o in l:
        me = D.meshes.new_from_object(o.evaluated_get(dg)); me.transform(o.matrix_world); usa = [m for m in me.materials]; n = len(bm.faces); bm.from_mesh(me); bm.faces.ensure_lookup_table()
        for m in usa:
            if m not in mats: mats.append(m)
        for f in bm.faces[n:]: f.material_index = mats.index(usa[f.material_index])
    me = D.meshes.new(nombre); bm.to_mesh(me); bm.free()
    for m in mats: me.materials.append(m)
    o = D.objects.new(nombre, me); S.collection.objects.link(o); return o
random.seed(1); DIR = [Vector((random.gauss(0, 1), random.gauss(0, 1), random.gauss(0, 1))).normalized() for _ in range(90)]
def limpia(o, arbol):
    """Quita las caras tapadas: ninguna línea de vista sale de ellas (el suelo también tapa)."""
    bm = bmesh.new(); bm.from_mesh(o.data); bmesh.ops.triangulate(bm, faces=bm.faces[:]); fuera = []
    for f in bm.faces:
        n = f.normal; c = f.calc_center_median(); ve = False
        a, b, e = [v.co.lerp(c, .02) for v in f.verts]; k = min(16, max(2, math.ceil(max(x.calc_length() for x in f.edges) / .7))) # las caras grandes pueden estar tapadas solo en parte
        for p in [c] + [a + (b - a) * (i / k) + (e - a) * (j / k) for i in range(k + 1) for j in range(k + 1 - i)]:
            p = p + n * .015
            if p.z < .02: continue
            for d in DIR:
                if d.dot(n) < 0: d = -d
                if d.z < -.02 and p.z / -d.z < 60: continue # acaba en el suelo cercano
                if arbol.ray_cast(p, d, 200)[0] is None: ve = True; break
            if ve: break
        if not ve: fuera.append(f)
    bmesh.ops.delete(bm, geom=fuera, context='FACES'); bm.to_mesh(o.data); bm.free(); return len(fuera)
def aligera(o, meta, propia=False, ondas=0, plana=False):
    """Baja a 'meta' triángulos y conserva el sombreado del original. propia: cantos vivos con su propio sombreado; ondas: alisa las arruguitas del remesh; plana: las caras grandes mandan."""
    def pesa(x):
        if plana: activa(x); m = x.modifiers.new('p', 'WEIGHTED_NORMAL'); m.keep_sharp = True; m.weight = 100; bpy.ops.object.modifier_apply(modifier='p')
    alto = o.copy(); alto.data = o.data.copy(); S.collection.objects.link(alto); pesa(alto)
    activa(o); t = tris(o.data)
    if t > meta: m = o.modifiers.new('d', 'DECIMATE'); m.ratio = meta / t; m.use_collapse_triangulate = True; bpy.ops.object.modifier_apply(modifier='d')
    o.data.shade_smooth(); o.data.set_sharp_from_angle(angle=math.radians(50))
    if propia: D.objects.remove(alto); o.data.set_sharp_from_angle(angle=math.radians(38)); pesa(o); return t, tris(o.data)
    if ondas: # las normales se copian de una versión alisada: sin las arruguitas del remesh
        activa(alto); m = alto.modifiers.new('s', 'SMOOTH'); m.factor = .5; m.iterations = ondas; bpy.ops.object.modifier_apply(modifier='s'); alto.data.shade_smooth(); activa(o)
    m = o.modifiers.new('n', 'DATA_TRANSFER'); m.object = alto; m.use_loop_data = True; m.data_types_loops = {'CUSTOM_NORMAL'}; m.loop_mapping = 'POLYINTERP_NEAREST'; m.use_max_distance = True; m.max_distance = .5
    bpy.ops.object.modifier_apply(modifier='n'); D.objects.remove(alto); return t, tris(o.data)
LUZ = 'FFB73D' # la luz de todos los pedestales: el mismo naranja que Piezas.luz
def paleta(objetos, carpeta):
    """Una sola textura con un cuadro de color por material; guarda paleta.png y rugosidad.png."""
    mats = sorted({m.name for o in objetos for m in o.data.materials}); L = 8; P = 8
    assert len(mats) <= L * L
    img = D.images.new('paleta', L * P, L * P); px = [1.] * (4 * (L * P) ** 2); srgb = lambda c: 12.92 * c if c <= .0031308 else 1.055 * c ** (1 / 2.4) - .055
    lineal = lambda h: [(c / 12.92 if c <= .04045 else ((c + .055) / 1.055) ** 2.4) for c in (int(h[i:i + 2], 16) / 255 for i in (0, 2, 4))]
    for i, m in enumerate(mats):
        b = lineal(LUZ) if m in ('luz', 'sol') else next(n for n in D.materials[m].node_tree.nodes if n.type == 'BSDF_PRINCIPLED').inputs['Base Color'].default_value
        for y in range(P):
            for x in range(P): k = 4 * ((i // L * P + y) * L * P + i % L * P + x); px[k:k + 3] = [srgb(v) for v in b[:3]]
    img.pixels = px; img.filepath_raw = carpeta + '/paleta.png'; img.file_format = 'PNG'; img.save(); img.pack()
    mat = D.materials.new('Paleta'); mat.use_nodes = True; nt = mat.node_tree; t = nt.nodes.new('ShaderNodeTexImage'); t.image = img; t.interpolation = 'Closest'; bs = nt.nodes['Principled BSDF']; nt.links.new(t.outputs[0], bs.inputs['Base Color']); ru = D.images.new('rugosidad', 8, 8); ru.colorspace_settings.name = 'Non-Color'; ru.pixels = [.9, .9, 0, 1] * 64; ru.filepath_raw = carpeta + '/rugosidad.png'; ru.file_format = 'PNG'; ru.save(); ru.pack() # mate: el brillo delata las facetas
    t2 = nt.nodes.new('ShaderNodeTexImage'); t2.image = ru; sep = nt.nodes.new('ShaderNodeSeparateColor'); nt.links.new(t2.outputs[0], sep.inputs[0]); nt.links.new(sep.outputs[1], bs.inputs['Roughness']); nt.links.new(sep.outputs[2], bs.inputs['Metallic'])
    def pinta(o):
        me = o.data
        for u in list(me.uv_layers): me.uv_layers.remove(u)
        uv = me.uv_layers.new(name='UV'); donde = [mats.index(m.name) for m in me.materials]
        for p in me.polygons:
            i = donde[p.material_index]
            for k in p.loop_indices: uv.data[k].uv = ((i % L + .5) / L, (i // L + .5) / L)
        ids = [0] * len(me.polygons); me.polygons.foreach_set('material_index', ids); me.materials.clear(); me.materials.append(mat)
    for o in objetos: pinta(o)
def separa(o, nombre):
    """Pasa a otra malla las caras con el material Hoja."""
    i = o.data.materials.find('Hoja'); h = o.copy(); h.data = o.data.copy(); h.name = nombre; S.collection.objects.link(h)
    for x, quita in ((o, lambda f: f.material_index == i), (h, lambda f: f.material_index != i)):
        bm = bmesh.new(); bm.from_mesh(x.data); bmesh.ops.delete(bm, geom=[f for f in bm.faces if quita(f)], context='FACES')
        if x is h:
            for f in bm.faces: f.material_index = 0
        bm.to_mesh(x.data); bm.free()
    if i >= 0: o.data.materials.pop(index=i)
    for m in list(h.data.materials)[::-1]:
        if m.name != 'Hoja': h.data.materials.pop(index=h.data.materials.find(m.name))
    for u in [u.name for u in h.data.uv_layers if u.name != 'UV']: h.data.uv_layers.remove(h.data.uv_layers[u]) # sobra la que ponen las curvas
    return h
def une(l, nombre):
    bpy.ops.object.select_all(action='DESELECT')
    for o in l: o.select_set(True)
    C.view_layer.objects.active = l[0]
    if len(l) > 1: bpy.ops.object.join()
    o = C.object; o.name = o.data.name = nombre; return o
def acaba_hoja(o):
    """Últimos ajustes de la malla de detalles antes de exportar."""
    activa(o); m = o.modifiers.new('n', 'WEIGHTED_NORMAL'); m.keep_sharp = True; m.weight = 100; bpy.ops.object.modifier_apply(modifier='n')
    assert [m.name for m in o.data.materials] == ['Hoja'] and [u.name for u in o.data.uv_layers] == ['UV']
    D.materials['Hoja'].node_tree.nodes['Principled BSDF'].inputs['Roughness'].default_value = .9 # mate: el brillo delata las facetas
def exporta(o, carpeta):
    activa(o); k = tris(o.data); assert k <= 20000, k
    bpy.ops.export_scene.gltf(filepath=f'{carpeta}/{o.name}.glb', export_format='GLB', use_selection=True)
    v = [w.co for w in o.data.vertices]; print('FINAL', o.name, k, [round(min(c), 2) for c in zip(*v)], [round(max(c), 2) for c in zip(*v)])
