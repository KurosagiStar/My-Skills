"""Pone los detalles de una hoja (hojas.py) sobre las piezas, en Blender. Puntos y medidas en ejes de Roblox (x derecha, y arriba, z al frente)."""
import bpy, bmesh, math
from mathutils import Vector, Matrix
EJES = Matrix(((1, 0, 0, 0), (0, 0, -1, 0), (0, 1, 0, 0), (0, 0, 0, 1))); LADO = 1024
def plano(o, u, v):
    """Matriz de un plano inclinado: x local va por u, y local por v y z local sale hacia fuera."""
    u, v = Vector(u).normalized(), Vector(v).normalized(); w = u.cross(v); m = Matrix((u, v, w)).transposed().to_4x4(); m.translation = Vector(o); return m
class Hoja:
    def __init__(self, carpeta, celdas): self.carpeta, self.celdas = carpeta, celdas
    def uv(self, celda, a, b):
        """(a, b) en studs desde la esquina de abajo a la izquierda del detalle -> UV."""
        x, y, w, h, mx, my, sx, sy = self.celdas[celda]
        return (x + mx + a / sx * (w - 2 * mx)) / LADO, 1 - (y + h - my - b / sy * (h - 2 * my)) / LADO
    def material(self):
        """hoja-color.png y hoja-normal.png (python hoja.py), dentro del .blend."""
        m = bpy.data.materials.get('Hoja')
        if m: return m
        m = bpy.data.materials.new('Hoja'); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .55; n = nt.nodes.new('ShaderNodeNormalMap'); n.uv_map = 'UV'
        for f, a in (('color', b.inputs['Base Color']), ('normal', n.inputs['Color'])):
            t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(f'{self.carpeta}/hoja-{f}.png'); t.image.pack(); nt.links.new(t.outputs[0], a)
            if f == 'normal': t.image.colorspace_settings.name = 'Non-Color'
        nt.links.new(n.outputs[0], b.inputs['Normal']); return m
    def viste(self, o, f):
        """Pone el detalle en toda la pieza: f(punto, normal) da (celda, a, b)."""
        me = o.data; me.materials.clear(); me.materials.append(self.material()); [me.uv_layers.remove(u) for u in list(me.uv_layers)]; t = me.uv_layers.new(name='UV'); inv = EJES.inverted()
        for p in me.polygons:
            n = inv @ p.normal
            for l, v in zip(p.loop_indices, p.vertices): t.data[l].uv = self.uv(*f(inv @ me.vertices[v].co, n))
        return o
    def tinte(self, o, color):
        """Pieza de un solo color dentro de la hoja. El dibujo es liso, pero cada cara necesita UV con superficie para que el normal map no la manche."""
        v = [EJES.inverted() @ w.co for w in o.data.vertices]; a = [min(p[i] for p in v) for i in range(3)]; t = max(max(p[i] for p in v) - a[i] for i in range(3))
        def f(p, n): e = max(range(3), key=lambda i: abs(n[i])); i, j = [k for k in range(3) if k != e]; return 'liso_' + color, (p[i] - a[i]) / t, (p[j] - a[j]) / t
        return self.viste(o, f)
    def cuadros(self, nombre, m, l):
        """Malla abierta de cuadriláteros: cada uno, cuatro (x, y, u, v) en el plano m."""
        V = [EJES @ m @ Vector((x, y, 0)) for q in l for x, y, *_ in q]; U = [c[2:] for q in l for c in q]
        me = bpy.data.meshes.new(nombre); me.from_pydata(V, [], [tuple(range(4 * k, 4 * k + 4)) for k in range(len(l))]); t = me.uv_layers.new(name='UV')
        for c in me.loops: t.data[c.index].uv = U[c.vertex_index]
        me.materials.append(self.material()); o = bpy.data.objects.new(nombre, me); bpy.context.scene.collection.objects.link(o); return o
    def panel(self, celda, m, x0, x1, y0, y1, salto=0., esc=1., borde=None):
        """Superficie plana con el detalle repetido: una tira por cada altura de la celda, corrida 'salto' studs para que no se note.
        esc agranda el dibujo; borde(y) da los extremos en x si la pieza no es rectangular."""
        alto = self.celdas[celda][7] * esc; l = []; i = 0; b0 = borde or (lambda y: (x0, x1))
        while y0 < y1 - .01:
            b = min(alto, y1 - y0); (a, c), (d, e) = b0(y0), b0(y0 + b)
            l.append([(x, y0 + h, *self.uv(celda, (x - x0 + salto * i) / esc, h / esc)) for x, h in ((a, 0), (c, 0), (e, b), (d, b))]); y0 += b; i += 1
        return self.cuadros(celda, m, l)
    def pega(self, celda, m, x0, x1, y0, y1):
        """La celda entera, estirada a ese rectángulo."""
        sx, sy = self.celdas[celda][6:]; return self.cuadros(celda, m, [[(x, y, *self.uv(celda, sx * a, sy * b)) for x, y, a, b in ((x0, y0, 0, 0), (x1, y0, 1, 0), (x1, y1, 1, 1), (x0, y1, 0, 1))]])
    def vuelta(self, color, celda, m, perfil, n, desde, hasta, vueltas=1, cierra=False, angulo=60, filas=1):
        """Pieza de revolución: los tramos del perfil (radio, altura) de 'desde' a 'hasta' llevan el detalle, 'filas' veces a lo alto; el resto, el material liso."""
        sx, sy = self.celdas[celda][6:]; bm = bmesh.new(); t = bm.loops.layers.uv.new('UV'); largo = [0]
        for p, q in zip(perfil, perfil[1:]): largo.append(largo[-1] + math.dist(p, q))
        fila = lambda v: filas * (largo[v] - largo[desde]) / (largo[hasta] - largo[desde])
        an = [[bm.verts.new((r * math.cos(k * math.tau / n), y, r * math.sin(k * math.tau / n))) for k in range(n)] for r, y in perfil]
        for i in range(len(perfil) if cierra else len(perfil) - 1):
            for k in range(n):
                j = (i + 1) % len(perfil); f = bm.faces.new((an[i][k], an[i][(k + 1) % n], an[j][(k + 1) % n], an[j][k]))
                if desde <= i < hasta:
                    f.material_index = 1; base = math.floor(fila(i) + 1e-6)
                    for l, (u, v) in zip(f.loops, ((k, i), (k + 1, i), (k + 1, i + 1), (k, i + 1))): l[t].uv = self.uv(celda, sx * vueltas * (1 - u / n), sy * (fila(v) - base))
        if not cierra: bm.faces.new(an[0]); bm.faces.new(an[-1])
        bm.transform(EJES @ m); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); me = bpy.data.meshes.new(celda); bm.to_mesh(me); bm.free(); me.materials.append(color); me.materials.append(self.material())
        me.shade_smooth(); me.set_sharp_from_angle(angle=math.radians(angulo)); o = bpy.data.objects.new(celda, me); bpy.context.scene.collection.objects.link(o); return o
