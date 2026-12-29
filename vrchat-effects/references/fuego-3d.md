# Fuego 3D (flujo completo)

Para llamas sujetas a un objeto: antorchas, velas, hogueras, espadas o manos en llamas. Las plantillas están en `templates/` de esta skill. Mira las capturas de lado, desde arriba, en movimiento y con el objeto inclinado.

## 1. Inspeccionar
- Busca el objeto, su punto de fuego y la animación que lo enciende. Coloca la llama como hija de algo que ese toggle ya active; así no hacen falta animaciones nuevas.
- Mide el ancho de la boca en el espacio local del padre. `Width` = ese ancho x 3 aprox. (antorcha con boca de 6,5 cm: 0,17).
- Puede haber varios objetos con el mismo nombre (`Flame` en antorcha y mechero): usa la ruta completa.

## 2. Simular y empaquetar
Todo en el scratchpad. Necesita Blender 4.2 o posterior y Python con numpy y Pillow.
```
blender --factory-startup -b -P templates/sim.py -- torch <carpeta>
python templates/bake.py torch <carpeta>
```
- `--factory-startup` evita cargar los addons del usuario. Tarda alrededor de un minuto; lanza las variantes en paralelo.
- Mira `<nombre>_preview.png` antes de abrir Unity.
- `torch`: alta y tranquila. `wild`: ancha y agitada. El tercer argumento cambia valores, p. ej. `'{"burn":0.4}'`:
  - `burn` menor = llama más alta. `beta` y `vel` = velocidad de subida. `turb` = agitación. `r` = grosor de la base.
  - Si queda como una brasa baja, sube `beta` y `vel`, no `res`.
  - Para tantear, copia `sim.py` y usa `res` 64 y 50 fotogramas (unos 10 s); `bake.py` solo acepta `res` 96 y al menos 88.

## 3. Crear en Unity
1. Copia de seguridad en el scratchpad del prefab de destino y su `.meta`.
2. Copia `FireVolume.shader` a la carpeta de shaders del asset. En un producto, cambia el nombre `VRCFX/...` por el del autor, también en `FireSetup.cs`.
3. Edita CONFIG en `FireSetup.cs` y cópialo a `Assets/`, fuera de una carpeta `Editor` (si no, no se puede añadir como componente en Play).
4. Compila con `Assets > Refresh` y pulsa `Tools > Fire Setup > Build and Test` con computer-use en segundo plano. Si el usuario tiene Unity delante, la pulsación se rechaza: pídele que cambie de ventana o que lo pulse.
5. Espera `result.txt` en la carpeta de capturas. Su primera línea dice OK o FALLO. Monta una tira con varias capturas y mírala.
6. Borra `FireSetup.cs` y su `.meta`: usa `UnityEditor` y rompería la subida.

Volver a ejecutarlo reescribe el prefab con el mismo GUID y conserva la textura y los ajustes del material. Para cambiar de simulación, borra antes `<Name> Volume.asset`, y el `.mat` para que tome la densidad nueva.

## 4. Cómo funciona (para depurar)
- La malla es un triángulo; cada vértice sigue un hueso (base, medio, punta). El geometry shader monta el volumen alrededor y lo curva. Distancia entre huesos / ancho = 0,65, igual que `SEGMENT` en el shader: cambia los dos o ninguno.
- PhysBone 1.1 con `gravity -1` y `gravityFalloff 0`: el fuego siempre busca arriba. `pullCurve` baja en la punta: sin eso se inclina rígido, como un palo.
- El shader escribe la profundidad en el centro del fuego, así el objeto tapa solo lo que queda detrás.
- Fuera de Play Mode la llama sigue la dirección del objeto. No es un fallo; avisa al usuario.

## 5. Ajustar
| Se pide | Cambiar |
|---|---|
| Más brillo / más opaco de día | `_Brightness` / `_Opacity` |
| Puntas más finas | `_Erosion` más alto |
| Más retraso al mover | `Pull` más bajo |
| Más rebote | `Spring` más alto |
| Más grande | escala del objeto (el shader la sigue) |

No sobrescribas el material si el usuario ya lo ha tocado.

## 6. Entregar
- GIF: `ffmpeg -framerate 30 -i %03d.png -vf "split[a][b];[a]palettegen=160[p];[b][p]paletteuse" fuego.gif`
- Si hay varias variantes, espera a que el usuario elija antes de tocar el prefab principal, y luego ofrece borrar las demás. Antes de borrar, busca el GUID de cada archivo en prefabs, materiales y escenas; en Git Bash `grep -P` falla con algunos locales y un GUID vacío coincide con todo: usa `grep -oE '[0-9a-f]{32}'`.
- Di el coste: unos 7 MB de textura, un PhysBone, un Skinned Mesh, un sistema de partículas y un shader caro con la llama pegada a la cara. No incluye luz.
