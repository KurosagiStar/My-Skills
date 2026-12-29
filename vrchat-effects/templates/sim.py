# blender --factory-startup -b -P sim.py -- <torch|wild> <carpeta> ['{"burn":0.4}']
# Guarda <nombre>_3d.npy: fotogramas x alto x fondo x ancho (102 x 96 x 48 x 48).
import bpy, sys, os, json, numpy as np
args = sys.argv[sys.argv.index('--')+1:]
name, out = args[:2]
P = dict(
    torch=dict(res=96, r=.18, fuel=1, burn=.5, vort=.05, turb=1.5, beta=4, temp=3, ts=1, vel=1.2, frames=102),
    wild=dict(res=96, r=.2, fuel=1, burn=.32, vort=.1, turb=3, beta=3, temp=3, ts=1.6, vel=1.6, frames=102),
)[name]
if len(args) > 2: P.update(json.loads(args[2]))
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene; sc.render.fps = 30; sc.frame_start = 1; sc.frame_end = P['frames']
bpy.ops.mesh.primitive_cube_add(size=1, location=(0,0,1)); d = bpy.context.object
d.scale = (1,1,2); bpy.ops.object.transform_apply(location=False, scale=True)
m = d.modifiers.new('F','FLUID'); m.fluid_type='DOMAIN'; s = m.domain_settings
s.domain_type='GAS'; s.resolution_max=P['res']; s.cache_type='REPLAY'
s.cache_directory=os.path.join(out,'cache_'+name)
s.cache_frame_start=1; s.cache_frame_end=P['frames']
s.vorticity=P['vort']; s.burning_rate=P['burn']; s.flame_vorticity=P['vort']*.5; s.beta=P['beta']; s.alpha=.5
s.use_adaptive_timesteps=True; s.time_scale=P['ts']; s.flame_max_temp=P['temp']; s.flame_ignition=1.5; s.use_dissolve_smoke=True; s.dissolve_speed=20
bpy.ops.mesh.primitive_uv_sphere_add(radius=P['r'], location=(0,0,.26)); f = bpy.context.object
f.scale=(1,1,.5)
fm = f.modifiers.new('F','FLUID'); fm.fluid_type='FLOW'; fs = fm.flow_settings
fs.flow_type='FIRE'; fs.flow_behavior='INFLOW'; fs.fuel_amount=P['fuel']; fs.use_initial_velocity=True; fs.velocity_coord=(0,0,P['vel'])
fs.surface_distance=.5
t = bpy.data.textures.new('n','CLOUDS'); t.noise_scale=.18; t.contrast=1.8
fs.use_texture=True; fs.noise_texture=t; fs.texture_size=1
for fr in range(1,P['frames']+1,3):
    fs.texture_offset=fr*.06; fs.keyframe_insert('texture_offset',frame=fr)
bpy.ops.object.effector_add(type='TURBULENCE', location=(0,0,1)); e=bpy.context.object
e.field.strength=P['turb']; e.field.size=.35; e.field.flow=0
for fr in (1,P['frames']):
    e.location.z = 1-fr*.03; e.keyframe_insert('location',frame=fr)
frames=[]
for fr in range(1,P['frames']+1):
    sc.frame_set(fr)
    ds = d.evaluated_get(bpy.context.evaluated_depsgraph_get()).modifiers['F'].domain_settings
    nx,ny,nz = ds.domain_resolution
    g = np.array(ds.flame_grid[:],np.float32)
    if g.size != nx*ny*nz: print('BAD',fr,g.size,nx,ny,nz); g=np.zeros(nx*ny*nz,np.float32)
    frames.append(g.reshape(nz,ny,nx).astype(np.float16))
a=np.stack(frames); np.save(os.path.join(out,name+'_3d.npy'),a); print('DONE',name,a.shape,a.max(),[round(float(x.max()),4) for x in a[::10]])
