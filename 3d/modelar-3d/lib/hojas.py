"""Dibujo de hojas de detalles: relieve fino pintado en vez de modelado. Lo usan shop/hoja.py y upgrade/hoja.py.
Cada celda se dibuja como alturas en studs; de ahí salen el normal map y la sombra de los huecos.
Celda: x, y, ancho, alto (px) · margen x, y (px) · studs que ocupa a lo ancho y a lo alto. Margen x = 0: se repite a lo ancho."""
import math, numpy as np
from PIL import Image
LADO = 1024; F = 2; az = np.random.default_rng(7); TABLA = az.random((64, 64))
rgb = lambda h: np.array([c / 255 for c in bytes.fromhex(h)]); suave = lambda a, b, v: (lambda t: t * t * (3 - 2 * t))(np.clip((v - a) / (b - a), 0, 1))
liso = lambda X, h: np.broadcast_to(rgb(h), X.shape + (3,)).copy()
def ruido(X, Y, fx, fy, s=0, vuelta=64):
    """Ruido suave de -1 a 1; se repite en X cada 'vuelta' casillas."""
    x, y = X * fx, Y * fy; i, j = np.floor(x).astype(int), np.floor(y).astype(int); u, v = x - i, y - j; u, v = u * u * (3 - 2 * u), v * v * (3 - 2 * v)
    t = lambda a, b: TABLA[((a % vuelta) + 17 * s) % 64, (b + 29 * s) % 64]
    return 2 * ((t(i, j) * (1 - u) + t(i + 1, j) * u) * (1 - v) + (t(i, j + 1) * (1 - u) + t(i + 1, j + 1) * u) * v) - 1
def madera(X, Y, base, s=0, largo=16):
    """Vetas a lo largo de X. Se repite en X cada 'largo' studs."""
    f = lambda n: n / largo; w = ruido(X, Y, f(6), 1.1, s, 6); g = np.sin(Y * 19 + w * 6) * .55 + ruido(X, Y, f(12), 16, s + 1, 12) * .6
    return .006 * g, rgb(base) * (1 + .085 * g + .05 * ruido(X, Y, f(5), 2, s + 2, 5))[..., None]
def barquillo(X, Y):
    P = 2.3; d = lambda v: np.abs((v / P + .5) % 1 - .5) * P / math.sqrt(2); e = np.minimum(d(X + Y), d(X - Y)); l = 1 - suave(.07, .27, e)
    return .16 * l + .006 * ruido(X, Y, 10 / 2.3, 5, 3, 40), rgb('DDA35C') * (1 - l)[..., None] + rgb('E2A964') * l[..., None]
def tablones(X, Y, filas, base, alto, s, L=13.4):
    """Filas de tablones: cada una, sus juntas en X."""
    h = np.zeros_like(X); c = np.zeros(X.shape + (3,)); n = len(filas); k = 0
    for r, juntas in enumerate(filas):
        y = Y % (alto * n) - r * alto; fila = (y >= 0) & (y < alto)
        for i, a in enumerate(juntas):
            w = (juntas[(i + 1) % len(juntas)] - a) % L or L; x = (X - a) % L; m = fila & (x < w); q, col = madera(X, y, base[k % len(base)], s + 3 * k, L); k += 1
            e = np.minimum(np.minimum(y, alto - y), np.minimum(x, w - x)); q = q + .08 * suave(.01, .09, e); col = col * (.66 + .34 * suave(.01, .06, e))[..., None]; h[m] = q[m]; c[m] = col[m]
    return h, c
def borroso(h, sx, sy, ciclo):
    for eje, s in ((1, sx), (0, sy)):
        n = int(3 * s) + 1; k = np.exp(-.5 * (np.arange(-n, n + 1) / s) ** 2); k /= k.sum(); p = np.pad(h, [(n, n) if e == eje else (0, 0) for e in (0, 1)], mode='wrap' if ciclo and eje == 1 else 'edge'); h = np.apply_along_axis(lambda v: np.convolve(v, k, 'valid'), eje, p)
    return h
def pinta(CELDAS, DIBUJO, carpeta):
    """DIBUJO[celda](X, Y) -> alturas, colores. Guarda hoja-color.png, hoja-normal.png (OpenGL, la que usan Roblox y Blender) y hoja-rugosidad.png."""
    color = np.full((LADO, LADO, 3), .5); normal = np.zeros((LADO, LADO, 3)); normal[..., 2] = 1; mitad = lambda a: a.reshape(a.shape[0] // F, F, a.shape[1] // F, F, 3).mean((1, 3))
    for n, (x, y, w, alto, mx, my, sx, sy) in CELDAS.items():
        dx, dy = (w - 2 * mx) / sx * F, (alto - 2 * my) / sy * F # px por stud
        X, Y = np.meshgrid((np.arange(w * F) + .5 - mx * F) / dx, (alto * F - np.arange(alto * F) - .5 - my * F) / dy); h, c = DIBUJO[n](X, Y); assert h.shape == X.shape and np.isfinite(h).all(), n
        q = np.pad(h, 1, mode='wrap' if mx == 0 else 'edge'); gx = (q[1:-1, 2:] - q[1:-1, :-2]) / 2 * dx; q = np.pad(h, 1, mode='edge'); gy = (q[:-2, 1:-1] - q[2:, 1:-1]) / 2 * dy
        N = mitad(np.stack([-gx, -gy, np.ones_like(h)], -1) / np.sqrt(1 + gx * gx + gy * gy)[..., None]); normal[y:y + alto, x:x + w] = N / np.linalg.norm(N, axis=-1, keepdims=True)
        color[y:y + alto, x:x + w] = mitad(np.clip(c * np.clip(1 + 2.4 * (h - borroso(h, .16 * dx, .16 * dy, mx == 0)), .7, 1 if n == 'ranura' else 1.06)[..., None], 0, 1)) # huecos algo más oscuros
        if mx == 0: assert abs(normal[y:y + alto, 0] - normal[y:y + alto, -1]).mean() < .1, f'{n}: no casa al repetirse'
    g = lambda a, r: Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype('uint8')).save(f'{carpeta}/{r}.png')
    g(color, 'hoja-color'); g(normal * .5 + .5, 'hoja-normal'); g(np.full((8, 8), .9), 'hoja-rugosidad')
