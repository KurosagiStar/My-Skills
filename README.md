# My Skills

Mis skills para Claude Code, ordenadas por categoría, y los enlaces a los plugins que uso.

| Categoría | Skill | Para qué |
|---|---|---|
| `3d/` | `modelar-3d` | Modelar objetos en Blender a partir de un concepto y revisarlos antes de entregarlos |
| `vrchat/` | `vrchat-avatar-toggles` | Toggles, menús, outfits y locomotion propia de avatares |
| `vrchat/` | `vrchat-effects` | Fuego, humo, chispas y otros efectos |
| `unity/` | `psx-house-builder` | Casas interiores con el kit PSX Furniture |
| `ventas/` | `jinxxy-product` | Preparar productos para Jinxxy, Booth y Gumroad |
| `desarrollo/` | `vale-la-pena` | Decidir si un proyecto compensa antes de empezarlo |
| `desarrollo/` | `liquid-glass` | Efecto Liquid Glass en web y en Apple. Adaptada de [rshankras/claude-code-apple-skills](https://github.com/rshankras/claude-code-apple-skills) (MIT) |

## Instalar en otro equipo

```powershell
git clone https://github.com/KurosagiStar/My-Skills.git
cd My-Skills
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

Con `-Actualizar` pisa también las que ya estén instaladas. Abre una sesión nueva de Claude Code para verlas.

## Lo que hay que poner aparte

- **Rutas del equipo:** algunas skills leen `references/local.md`, que no se sube. Créalo en cada equipo con sus rutas.
- **`modelar-3d`:** Blender 5.1 en su carpeta normal (o la variable `BLENDER_EXE`), Python con `numpy` y `Pillow`, y Roblox Studio instalado, del que toma la letra de los rótulos. La revisión técnica usa el plugin `blender-agent-skills`, de la tabla de abajo.
- **`psx-house-builder`:** necesita el pack PSX Furniture. Copia de él a `references/` su `README.md` (como `README-pack.md`) y `asset_manifest.json`.

## Plugins de otros autores

No están copiados aquí: se instalan desde su repositorio, y así llegan actualizados. Escribe estas órdenes dentro de Claude Code.

| Plugin | Para qué | Instalar |
|---|---|---|
| [ponytail](https://github.com/DietrichGebert/ponytail) | Hacer el cambio más pequeño que resuelve la tarea | `/plugin marketplace add DietrichGebert/ponytail`<br>`/plugin install ponytail@ponytail` |
| [blender-agent-skills](https://github.com/EL4CTEO/blender-skills) | 28 skills de Blender: UV, retopología, revisión, materiales, animación | `/plugin marketplace add https://github.com/EL4CTEO/blender-skills.git`<br>`/plugin install blender-agent-skills@blender-agent-skills` |
| [roblox-dev](https://github.com/ivar-anon/roblox-dev) | Roblox y Luau: seguridad, guardado, rendimiento, tipos, interfaz y pruebas | `/plugin marketplace add ivar-anon/roblox-dev`<br>`/plugin install roblox-dev@roblox-dev` |
| [game-ui-design](https://github.com/betterdesignsai/betterdesigns) | Diseñar menús, HUD, tiendas e inventarios de juegos y montarlos en Roblox | `/plugin marketplace add betterdesignsai/betterdesigns`<br>`/plugin install game-ui-design@betterdesigns` |
| [unity](https://github.com/Unity-Technologies/unity-agent-plugin) | Plugin oficial de Unity | `/plugin marketplace add Unity-Technologies/unity-agent-plugin`<br>`/plugin install unity@unity-agent-plugin` |
| [caveman](https://github.com/akramsystems/caveman) | Respuestas muy cortas y simples | `/plugin marketplace add akramsystems/caveman`<br>`/plugin install caveman@akramsystems-plugins` |

`unity` y `caveman` están activados en la cuenta de claude.ai: al entrar con la misma cuenta deberían aparecer solos.
