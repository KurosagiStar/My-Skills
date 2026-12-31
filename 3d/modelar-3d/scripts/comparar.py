"""Concepto a la izquierda y render a la derecha, a la misma altura; junta las vista-*.png del render en vistas.png:
python comparar.py concepto.webp render.png comparacion.png"""
import sys, os
from PIL import Image
def fila(rutas, salida, alto):
    l = [Image.open(r).convert('RGB') for r in rutas]; l = [i.resize((round(i.width * alto / i.height), alto)) for i in l]
    c = Image.new('RGB', (sum(i.width for i in l) + 8 * (len(l) - 1), alto)); x = 0
    for i in l: c.paste(i, (x, 0)); x += i.width + 8
    c.save(salida)
concepto, render, salida = sys.argv[1:]; d = os.path.dirname(os.path.abspath(render)); fila([concepto, render], salida, 1000)
vistas = [p for n in ('frente', 'lado', 'atras') if os.path.exists(p := f'{d}/vista-{n}.png')]
if vistas: fila(vistas, os.path.join(os.path.dirname(os.path.abspath(salida)), 'vistas.png'), 700)
