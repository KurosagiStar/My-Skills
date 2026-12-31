---
name: modelar-3d
description: Modela objetos 3D en Blender, por código, a partir de un concepto (imagen) o una descripción - máquinas, muebles, puestos, edificios, letreros, accesorios y decorados - para Roblox, Unity, VRChat, la web, impresión 3D o solo un render. Incluye herramientas ya hechas, plantilla, comparación con el concepto, exportación y fallos ya resueltos. Usar cuando el usuario mande una imagen como concepto de un objeto o edificio, pida modelar, rehacer o mejorar un modelo 3D, o sustituir piezas de bloques por una malla, aunque no mencione Blender. No usar para interfaz 2D, iconos, efectos de partículas, montar casas con el kit PSX ni para toggles de avatares.
---

# Modelar en 3D desde un concepto

El parecido no sale al primer intento: sale de **poner el render al lado del concepto, con su misma cámara, y corregir lo que se ve distinto**. Reserva tiempo para dos o tres vueltas.

## Orden de trabajo

1. **Mira lo que hay.** Aclara para qué es y su tamaño real. Si sustituye a una pieza, busca sus medidas, hacia dónde mira y los nombres que usa el proyecto, y respétalos.
2. **Guarda el concepto** en `conceptos/<nombre>-elegido.webp` y haz una lista de sus piezas, de abajo arriba, con sus proporciones respecto al ancho. Quita lo que el usuario haya dicho que sobra.
3. **Modela** en `modelos/<nombre>/<nombre>.py`, partiendo de `scripts/plantilla.py`.
4. **Compara y corrige** (abajo).
5. **Enseña** la comparación y las vistas de frente, lado y atrás. Di en qué se diferencia del concepto. Espera el visto bueno.
6. **Solo entonces** prepara las mallas, expórtalas y **revísalas** (abajo, «Revisión técnica»). Subir algo a una cuenta o publicarlo necesita permiso aparte.

## Herramientas ya hechas

Están en `lib/`, y `scripts/plantilla.py` ya las importa. Reutilízalas en vez de reescribirlas; lee su código si dudas de un parámetro.

| Para | Función | Archivo |
|---|---|---|
| Caja de cantos redondos | `caja(color, x0, x1, y0, y1, z0, z1, bisel, segmentos)` | `dulce.py` |
| Silueta con grosor; con agujeros | `plancha(color, puntos, grueso, plano, bisel)`; `solido(color, [fuera, agujero[::-1]], …)` | `dulce.py`, `puesto.py` |
| Columnas, platos, cúpulas, botones | `torno(color, centro, [(radio, altura)…], lados)`, `bola`, `aro` | `dulce.py`, `puesto.py` |
| Tubos y curvas | `tubo(color, puntos, radio, lados)` con `suaviza(puntos, n, False)` | `dulce.py`, `puesto.py` |
| Letras gorditas | `texto` + `letras_bien` dentro de `fundido` | `dulce.py`, `puesto.py` |
| Crema derretida, helados, toldos | `manto`, `lomo`, `remolino`, `cereza`, `toldo`, `confite` | `dulce.py` |
| Fundir varias piezas en una | `with fundido(voxel, triangulos, color):` | `dulce.py` |
| Dibujo o relieve pintado | `Hoja` con un `hoja.py` propio (`pinta`) | `detalle.py`, `hojas.py` |
| Agrupar por partes | `with carpeta('Nombre'):` | `puesto.py` |
| Render | `imagen(ruta, ojo, mira, fov, tamaño, muestras)` | `dulce.py` |

Ejes: x derecha, y arriba, **z hacia el frente**, con el origen en el suelo. La unidad es la del destino (studs o metros); biseles, vóxeles y cámara van a esa escala, y los valores de aquí son para objetos de unas 5 a 15 unidades.

Si existe `references/local.md`, léelo: dice dónde hay modelos de ejemplo en este equipo.

## Hasta dónde llega

Modelar por código va bien con objetos, máquinas, muebles y edificios de formas claras. Personajes, animales, ropa y formas muy orgánicas salen peor: dilo antes de empezar y propón otra vía.

Las herramientas nacieron para un estilo de juguete, redondo y pastel. Para otro (realista, PSX, low poly) valen las formas básicas, pero cambia biseles, colores, texturas y número de caras según el concepto; no lo endulces por costumbre.

## Lo que da el acabado (estilo redondeado)

- **Todo canto lleva bisel**, proporcional a la pieza. Un canto vivo delata el cubo.
- **`cara_plana`** en las piezas grandes y planas de canto redondo: sin eso salen manchas en el sombreado.
- **Capas que sobresalen**: banda, cuerpo, banda y tapa, cada una algo más ancha. Los remates (anillos en los tubos, marcos, tornillos, pies) hacen que parezca una máquina y no una caja.
- **Pocos colores**, sacados del concepto, repetidos en partes distintas.
- **Dibujo fino en textura, no en geometría**: galaxias, vetas, rejillas de barquillo.

## Comparar con el concepto

```bash
"/c/Program Files/Blender Foundation/Blender 5.1/blender.exe" -b --factory-startup -P <nombre>.py -- --vistas 2>&1 | grep -A8 "TRIANGULOS\|Error"
python ~/.claude/skills/modelar-3d/scripts/comparar.py <concepto> <nombre>.png comparacion.png
```

`--factory-startup` evita los errores de los complementos instalados, que tapan los del script.

**Ajusta primero la cámara.** Si no coincide, las proporciones engañan y se corrige lo que estaba bien. Los conceptos suelen ser de lejos y con poco ángulo: ojo a unas 60 unidades y fov de unos 15, no de cerca con fov de 27.

Después repasa, en este orden: silueta y proporciones, piezas que faltan o quedan tapadas, grosor de letras y bordes, colores, brillo y transparencia. Mira también lado y espalda: el concepto no los enseña y ahí quedan huecos.

Desvíos que ya han salido:

| Se ve | Arreglo |
|---|---|
| Letras hinchadas que se tocan | más `fino`, menos `grueso`, `espacio` 1.16–1.24 |
| Letras comidas o rotas | `letras_bien(o, n)` lo detecta; menos `fino` o vóxel más pequeño |
| Tubos de cristal que no se ven | opacidad de 0.7 o más; el cristal fino desaparece sobre fondo claro |
| Doble línea en un borde | dos piezas al ras: mete una por dentro o sepárala 0.05 |
| Latón naranja o marrón | más claro y menos saturado que en el dibujo |
| Bola blanca donde había un brillo | hazla pequeña; el resplandor se pone en el motor (luz, partículas) |

El render de Blender no es el resultado en el motor: los brillos y el cristal cambian. No los prometas por el render.

## Llevarlo a su destino (con el visto bueno)

Pregunta o deduce el destino **antes de modelar**: decide la escala, el límite de triángulos y el formato.

- **Roblox:** lee `references/roblox.md`.
- **Unity o VRChat:** 1 unidad = 1 metro. Exporta a FBX desde el `.blend`, sin la carpeta de suelo, y comprueba en Unity escala, orientación y normales. Los materiales se rehacen allí. Aún sin probar de principio a fin: apunta aquí lo que aprendas.
- **Otro motor o la web:** GLB, que conserva colores y texturas.
- **Imprimir en 3D:** hace falta una pieza cerrada, sin caras sueltas y con grosor mínimo; `fundido` une las partes en una sola malla.
- **Solo una imagen:** sube las muestras del render y ya está.

`lib/union.py` junta piezas, quita caras ocultas y aligera, para cualquier destino.

## Revisión técnica, antes de subir o entregar

Pasa siempre el archivo **final** (el `.glb` o `.fbx` que se entrega), no el `.blend` de trabajo, que aún tiene caras ocultas y piezas sin unir:

```bash
python ~/.claude/skills/modelar-3d/scripts/revisar.py modelo.glb game   # o roblox, print, render
```

Usa el plugin `blender-agent-skills` y no cambia el modelo. «NO PASA» no basta para rehacer nada. Con nuestra forma de trabajar:

| Aviso | Qué hacer |
|---|---|
| `zero-area UV faces` | Normal con la paleta: cada pieza apunta a un solo color. Es un fallo si la pieza lleva dibujo o la malla ya tiene las UV del horneado |
| `open boundary edges`, `duplicate verts` | Normal: el GLB parte los vértices en los cantos y `limpia` quita las caras ocultas. En `print` sí hay que cerrarlo |
| `z-fighting` | Míralo siempre. Del mismo color no se nota; de distinto color y a la vista parpadea: separa 0.05 o mete una pieza dentro |
| caras del revés, más de 20.000 triángulos por malla en Roblox, textura que falta | Arreglar antes de entregar |

Solo cuando haga falta, con la skill del plugin que corresponda (`blender-agent-skills:…`):

- **UV para una textura propia:** `blender-retopology-uv`. `revisar.py --herramienta uv_pack archivo.blend --objects X --method smart --res 1024 --margin-px 8 --save salida.blend`, y luego `texel_density` para comprobar que el detalle es parejo.
- **Retopología:** solo mallas densas y desordenadas (esculpidas, escaneadas o generadas con IA). `--herramienta auto_retopo … --method quadriflow --tris N`. Pierde las UV y puede comerse detalles finos: compara la silueta. En lo que hacemos por código basta `aligera`.
- **Muchas copias o móvil:** `blender-game-optimization`. **Pasar detalle a una malla ligera:** `blender-texture-baking`. **Exportar a otro motor:** `blender-export-pipelines`.

Guarda siempre en un archivo nuevo. El plugin está pensado para Blender 5.2; en 5.1 están probadas `qa_check`, `uv_pack`, `texel_density` y `auto_retopo`. Al enseñar el resultado, di qué avisos quedan y por qué.

## Al terminar

Si el usuario corrige algo que valga para otros modelos, o aparece un fallo nuevo, añádelo aquí en una línea. Si una regla resulta falsa, quítala.
