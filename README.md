# My Skills

Skills propias para Claude Code, ordenadas por categoría.

| Categoría | Skill | Para qué |
|---|---|---|
| `3d/` | `modelar-3d` | Modelar objetos en Blender a partir de un concepto y revisarlos antes de entregarlos |
| `vrchat/` | `vrchat-avatar-toggles` | Toggles, menús y outfits de avatares |
| `vrchat/` | `vrchat-effects` | Fuego, humo, chispas y otros efectos |
| `unity/` | `psx-house-builder` | Casas interiores con el kit PSX Furniture |
| `ventas/` | `jinxxy-product` | Preparar productos para Jinxxy y Booth |
| `desarrollo/` | `vale-la-pena` | Decidir si un proyecto compensa antes de empezarlo |

## Instalar en otro equipo

```powershell
git clone https://github.com/KurosagiStar/My-Skills.git
cd My-Skills
powershell -ExecutionPolicy Bypass -File .\instalar.ps1
```

Con `-Actualizar` pisa también las que ya estén instaladas. Abre una sesión nueva de Claude Code para verlas.

## Lo que hay que poner aparte

- **Rutas del equipo:** algunas skills leen `references/local.md`, que no se sube. Créalo en cada equipo con sus rutas.
- **`modelar-3d`:** Blender 5.1 en su carpeta normal (o la variable `BLENDER_EXE`), Python con `numpy` y `Pillow`, y Roblox Studio instalado, del que toma la letra de los rótulos. La revisión técnica usa el plugin de otro autor [blender-agent-skills](https://github.com/EL4CTEO/blender-skills):

  ```
  /plugin marketplace add https://github.com/EL4CTEO/blender-skills.git
  /plugin install blender-agent-skills@blender-agent-skills
  ```

- **`psx-house-builder`:** necesita el pack PSX Furniture. Copia de él a `references/` su `README.md` (como `README-pack.md`) y `asset_manifest.json`.
