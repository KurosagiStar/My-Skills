---
name: vrchat-effects
description: Crea y arregla efectos visuales para avatares y assets de VRChat (Unity 2022, SDK3) - fuego realista en 3D, llamas de antorchas, velas o espadas, y partículas de humo, chispas, estelas, fogonazos y explosiones - que se ven bien desde cualquier ángulo y al moverse. Elige entre volumen y partículas, los instala en un prefab y los prueba en Play Mode. Usar cuando se pida un efecto, partícula, fuego, llama, humo, chispas o explosión en VRChat, cuando un efecto se vea plano, de cartón o rígido, o cuando deba reaccionar al movimiento.
---

# Efectos para VRChat

## Regla principal
Mira siempre las capturas: de lado, desde arriba, en movimiento y con el objeto inclinado. Un efecto hecho con billboards parece perfecto de frente y plano desde arriba. Di qué no se ha probado (VR, dentro de VRChat, Quest).

## Elegir la técnica
| Efecto | Técnica |
|---|---|
| Llama sujeta a un objeto (antorcha, vela, espada) | Volumen 3D que se dobla: sigue [references/fuego-3d.md](references/fuego-3d.md) |
| Estela, humo, chispas, fogonazo o explosión que se queda en el aire | Partículas (abajo) |

El fuego 3D es el único flujo completo con plantillas probadas. Para lo demás no hay plantilla: haz una versión, enséñala y ajusta. Cuando un efecto nuevo quede aprobado, guarda su receta en `references/`.

**Quest / Android:** el shader del fuego 3D no sirve (geometry shader y raymarching). Avísalo antes de empezar.

## Partículas
- Simulación en World, billboard normal, rotación aleatoria y hoja animada redonda. Nunca `VerticalBillboard`: se aplasta al mirarlo desde arriba.
- Si el prefab se va a escalar, usa `Scaling Mode` = Hierarchy. Con Local, el efecto no crece ni encoge al escalar el objeto raíz. Al pasar de Local a Hierarchy, divide la escala del efecto por la del raíz a la que se veía bien, y míralo a tamaño de avatar real.
- Para fotografiar un instante fuera de Play: semilla fija (`useAutoRandomSeed=false`, `randomSeed`) y `Simulate(t,true,true)`.

## Instalar
- Haz antes una copia del prefab de destino y su `.meta` en el scratchpad.
- Coloca el efecto como hijo de algo que el toggle o la animación ya active: así no hacen falta animaciones nuevas.
- Si hay varias variantes, espera a que el usuario elija antes de tocar el prefab principal.

## Skills relacionadas
- Si el objeto aún no tiene toggle ni menú que active el efecto: `vrchat-avatar-toggles`.
- Si se va a vender o subir a Jinxxy: `jinxxy-product`.
