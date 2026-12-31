"""Revisa la malla que se va a entregar con el plugin blender-agent-skills. No cambia el modelo.
python revisar.py modelo.glb [game|roblox|print|render]      -> errores y avisos
python revisar.py --herramienta uv_pack archivo.blend [opciones de la herramienta]
"""
import glob, json, os, re, subprocess, sys, tempfile
BLENDER = os.environ.setdefault('BLENDER_EXE', 'C:/Program Files/Blender Foundation/Blender 5.1/blender.exe')
v = lambda p: [int(n) for n in re.findall(r'\d+', p.replace('\\', '/').split('/blender-agent-skills/')[-1].split('/')[0])]
sitios = glob.glob(os.path.expanduser('~/.claude/plugins/cache/blender-agent-skills/blender-agent-skills/*/skills/blender-core/scripts/run_in_blender.py'))
if not sitios: sys.exit('Falta el plugin blender-agent-skills: revisa a mano y dilo.')
CORRE = max(sitios, key=v)
if sys.argv[1] == '--herramienta':
    sys.exit(subprocess.run([sys.executable, CORRE, '--blend', sys.argv[3], '--tool', sys.argv[2], '--', *sys.argv[4:]]).returncode)
modelo, perfil = os.path.abspath(sys.argv[1]), (sys.argv[2:] or ['game'])[0]
with tempfile.TemporaryDirectory() as t:
    blend = modelo
    if not modelo.endswith('.blend'):
        blend = os.path.join(t, 'm.blend')
        orden = 'import_scene.gltf' if modelo.endswith(('.glb', '.gltf')) else 'import_scene.fbx'
        subprocess.run([BLENDER, '-b', '--factory-startup', '--python-exit-code', '1', '--python-expr',
            f"import bpy; bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.{orden}(filepath={modelo!r}); bpy.ops.wm.save_as_mainfile(filepath={blend!r})"], check=True, stdout=subprocess.DEVNULL)
    s = subprocess.run([sys.executable, CORRE, '--blend', blend, '--tool', 'qa_check', '--', '--profile', perfil], capture_output=True, text=True, encoding='utf8')
r = next((json.loads(l) for l in reversed(s.stdout.splitlines()) if l.startswith('{')), None)
if not r or not r.get('ok'): sys.exit(s.stdout[-1500:] + s.stderr[-1500:])
print('PASA' if r['pass'] else 'NO PASA', '·', perfil)
for k in ('errors', 'warnings', 'skipped'):
    for x in r.get(k) or []: print(f'{k}: {x}')
