import bpy,sys,json,os,re,hashlib,math
from pathlib import Path
from mathutils import Vector,Matrix
mode,out=sys.argv[sys.argv.index('--')+1:];out=Path(out);out.mkdir(parents=True,exist_ok=True)
texdir=out/'Textures';texdir.mkdir(exist_ok=True)

def safe(n):return re.sub(r'[^A-Za-z0-9_.-]','_',n)[:65]+'_'+hashlib.sha1(n.encode()).hexdigest()[:8]
def principled(m):return next((n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'),None) if m and m.use_nodes else None
saved={}
def save_image(img):
 if not img:return None
 if not img.has_data:
  try:_=img.pixels[0]
  except (IndexError,RuntimeError):return None
 if not img.has_data:return None
 if img.name in saved:return saved[img.name]
 name=safe(img.name)+'.png';p=texdir/name
 cp=img.copy();w,h=cp.size
 if max(w,h)>2048:cp.scale(max(1,int(w*2048/max(w,h))),max(1,int(h*2048/max(w,h))))
 cp.filepath_raw=str(p);cp.file_format='PNG';cp.save();bpy.data.images.remove(cp)
 saved[img.name]='Textures/'+name;return saved[img.name]
def find_image(socket,seen=None):
 seen=set() if seen is None else seen
 for link in socket.links:
  n=link.from_node
  if n in seen:continue
  seen.add(n)
  if n.type=='TEX_IMAGE' and n.image:return n.image
  for s in n.inputs:
   v=find_image(s,seen)
   if v:return v
 return None

def material_info(m):
 p=principled(m);base=list(p.inputs['Base Color'].default_value) if p else list(m.diffuse_color)
 tex=save_image(find_image(p.inputs['Base Color'])) if p else None
 # Most procedural shop surfaces have an author-specified tint upstream of their noise.
 if p and p.inputs['Base Color'].is_linked and tex is None:
  ramps=[n for n in m.node_tree.nodes if n.type=='VALTORGB']
  if ramps:base=list(ramps[0].color_ramp.evaluate(.55))
  elif list(m.diffuse_color)[:3]!=[.8,.8,.8]:base=list(m.diffuse_color)
 return dict(name=m.name,color=base,texture=tex,metallic=float(p.inputs['Metallic'].default_value) if p else 0,roughness=float(p.inputs['Roughness'].default_value) if p else .65,transparent=bool(p and (p.inputs['Alpha'].default_value<.95 or p.inputs.get('Transmission Weight') and p.inputs['Transmission Weight'].default_value>.1)))

def export(path,objects):
 bpy.ops.object.select_all(action='DESELECT')
 for o in objects:o.hide_set(False);o.select_set(True)
 bpy.context.view_layer.objects.active=objects[0]
 bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={'EMPTY','MESH'},apply_unit_scale=True,global_scale=1,axis_forward='-Z',axis_up='Y',bake_space_transform=False,bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE',path_mode='STRIP',use_mesh_modifiers=True)

if mode=='location':
 # Keep the source scene intact on disk. Text and curves become ordinary portable meshes.
 for o in list(bpy.context.scene.objects):
  if o.type in {'FONT','CURVE','SURFACE'}:
   bpy.ops.object.select_all(action='DESELECT');o.hide_set(False);o.select_set(True);bpy.context.view_layer.objects.active=o
   try:bpy.ops.object.convert(target='MESH')
   except RuntimeError:pass
 objects=[o for o in bpy.context.scene.objects if o.type in {'MESH','EMPTY'}]
 mats={s.material.name:s.material for o in objects if o.type=='MESH' for s in o.material_slots if s.material}
 info=[material_info(m) for m in mats.values()]
 export(out/'PADIK.fbx',objects)
 json.dump(dict(materials=info,objects=[dict(name=o.name,sourcePosition=list(o.matrix_world.translation)) for o in objects]),open(out/'materials.json','w'),ensure_ascii=False,indent=2)
 print('EXPORT_LOCATION_DONE',len(objects),len(info),len(saved))
else:
 selected=[('SM_PL_Bottles_Water500_dirty','Bottle'),('SM_PL_Bottles_Water500_crushed','Bottle'),('SM_PL_Cans_Soda330_dirty','Can'),('SM_PL_Cans_Soda330_crushed','Can'),('SM_PL_Cans_Energy500_crushed','Can'),('Radio_Radio_texture_0','LargeScrap'),('SM_PL_Cardboard_ShipSmall_crushed','Junk'),('SM_PL_Cardboard_ShipSmall_dirty','Junk'),('SM_PL_Cardboard_Mailer_clean','Junk'),('SM_PL_Cardboard_FlatMedium_clean','Junk'),('SM_PL_Cardboard_ShipMedium_crushed','Junk'),('SM_PL_Paper_BallMedium_crushed','Junk'),('SM_PL_Paper_NewspaperFolded_dirty','Junk'),('SM_PL_Takeout_BurgerBox_crushed','Junk'),('SM_PL_Takeout_CoffeeCup_dirty','Junk'),('SM_PL_Takeout_CoffeeCup_crushed','Junk'),('SM_PL_Takeout_FriesCarton_crushed','Junk'),('SM_PL_Takeout_SodaCup_dirty','Junk'),('SM_PL_Bags_CarrierBagEmpty_dirty','Junk'),('SM_PL_Bags_BinBag50L_dirty','Junk')]
 selected += [('defaultMaterial','Bottle'),('defaultMaterial.002','Bottle'),('defaultMaterial.003','Battery'),('SM_PL_Cans_Energy500_crushed','Scrap')]
 selected += [('polySurface27','Phone'),('wallet_closed','Wallet'),('SM_PL_Cardboard_ShipCube_dirty','Junk'),('SM_PL_Cardboard_ShipMedium_dirty','Junk'),('SM_PL_Cardboard_ShoeBox_clean','Junk'),('SM_PL_Cardboard_ShipCube_crushed','Junk'),('SM_PL_Cardboard_TornMedium_dirty','Junk'),('SM_PL_Cardboard_WetMedium_dirty','Junk'),('SM_PL_Takeout_PizzaBox_crushed','Junk'),('SM_PL_Cardboard_OpenMedium_clean','Junk'),('SM_PL_Cardboard_ShipSmall_clean','Junk'),('SM_PL_Takeout_CoffeeCup_clean','Junk')]
 bpy.context.scene.render.engine='CYCLES';bpy.context.scene.cycles.device='CPU';bpy.context.scene.cycles.samples=1
 bpy.context.scene.render.bake.use_pass_direct=False;bpy.context.scene.render.bake.use_pass_indirect=False;bpy.context.scene.render.bake.use_pass_color=True;bpy.context.scene.render.bake.margin=8
 products=[];materials=[]
 if mode in ['glass','extras']:
  old=json.load(open(out/'materials.json'));products=[p for p in old['products'] if mode=='extras' or p['name'] not in ['RealTrash_20','RealTrash_21']];materials=[m for m in old['materials'] if mode=='extras' or m['name'] not in ['RealTrash_20_Material','RealTrash_21_Material']]
 originals={o.name:o for o in bpy.data.objects}
 for idx,(name,kind) in enumerate(selected):
  if mode=='glass' and idx not in [20,21]:continue
  if mode=='extras' and idx<24:continue
  source=originals.get(name)
  if not source:continue
  dg=bpy.context.evaluated_depsgraph_get();ev=source.evaluated_get(dg);mesh=bpy.data.meshes.new_from_object(ev,depsgraph=dg);mesh.transform(source.matrix_world)
  center=sum((Vector(c) for c in source.bound_box),Vector())/8;center=source.matrix_world@center
  for v in mesh.vertices:v.co-=center
  obj=bpy.data.objects.new('RealTrash_'+str(idx).zfill(2),mesh);bpy.context.collection.objects.link(obj)
  bpy.ops.object.select_all(action='DESELECT');obj.select_set(True);bpy.context.view_layer.objects.active=obj
  # An independent atlas preserves procedural printed labels and damage when leaving Blender.
  for j,m in enumerate(list(mesh.materials)):
   if m:mesh.materials[j]=m.copy()
  if not mesh.uv_layers:mesh.uv_layers.new(name='UnityUV')
  bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(island_margin=.025);bpy.ops.object.mode_set(mode='OBJECT')
  img=bpy.data.images.new(obj.name+'_Albedo',width=512,height=512,alpha=False)
  for m in mesh.materials:
   if not m:continue
   m.use_nodes=True;n=m.node_tree.nodes.new('ShaderNodeTexImage');n.image=img;m.node_tree.nodes.active=n
  for m in mesh.materials:
   if not m:continue
   p0=principled(m)
   if not p0:continue
   emission=m.node_tree.nodes.new('ShaderNodeEmission');emission.inputs['Color'].default_value=p0.inputs['Base Color'].default_value
   if p0.inputs['Base Color'].is_linked:m.node_tree.links.new(p0.inputs['Base Color'].links[0].from_socket,emission.inputs['Color'])
   output=next(n for n in m.node_tree.nodes if n.type=='OUTPUT_MATERIAL');m.node_tree.links.new(emission.outputs[0],output.inputs['Surface'])
  try:bpy.ops.object.bake(type='EMIT')
  except Exception as e:print('BAKE_FAILED',name,str(e));raise
  img.filepath_raw=str(texdir/(obj.name+'_Albedo.png'));img.file_format='PNG';img.save()
  mat=bpy.data.materials.new(obj.name+'_Material');mat.use_nodes=True;p=principled(mat);p.inputs['Base Color'].default_value=(1,1,1,1);p.inputs['Roughness'].default_value=.7;n=mat.node_tree.nodes.new('ShaderNodeTexImage');n.image=img;mat.node_tree.links.new(n.outputs['Color'],p.inputs['Base Color'])
  mesh.materials.clear();mesh.materials.append(mat)
  for p0 in mesh.polygons:p0.material_index=0
  export(out/(obj.name+'.fbx'),[obj])
  b=[obj.matrix_world@Vector(c) for c in obj.bound_box];dims=[max(c[i] for c in b)-min(c[i] for c in b) for i in range(3)]
  products.append(dict(name=obj.name,source=name,kind=kind,dimensions=dims));materials.append(dict(name=mat.name,color=[1,1,1,1],texture='Textures/'+img.name+'.png',metallic=.65 if kind in ['Can','LargeScrap'] else 0,roughness=.16 if idx in [20,21] else .7,transparent=idx in [20,21]))
  bpy.data.objects.remove(obj,do_unlink=True)
  print('TRASH_EXPORTED',name,dims,flush=True)
 json.dump(dict(materials=materials,products=products),open(out/'materials.json','w'),ensure_ascii=False,indent=2)
 print('EXPORT_TRASH_DONE',len(products))
