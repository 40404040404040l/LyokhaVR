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


import bmesh
objects=[o for o in bpy.data.objects if o.type=='MESH']
def bounds(o):
 b=[o.matrix_world@Vector(c) for c in o.bound_box]
 return [min(p[i] for p in b) for i in range(3)],[max(p[i] for p in b) for i in range(3)]
original_bounds={o.name:bounds(o) for o in objects}
groups=[]
for o in sorted(objects,key=lambda o:o.name):
 lo,hi=original_bounds[o.name]
 hits=[g for g in groups if any(all(lo[k]<=original_bounds[p.name][1][k]+.007 and hi[k]>=original_bounds[p.name][0][k]-.007 for k in range(3)) for p in g)]
 group=[o]
 for h in hits:group+=h;groups.remove(h)
 groups.append(group)
bpy.context.scene.render.engine='CYCLES';bpy.context.scene.cycles.device='CPU';bpy.context.scene.cycles.samples=1
bpy.context.scene.render.bake.margin=4
materials=[];products=[]
for idx,group in enumerate(groups):
 names=[o.name for o in group]; joined=' '.join(names)
 if 'pCube9' in names:kind='PhoneBox'
 elif 'LunchApple_AppleMat_0' in names:kind='TrashApple'
 elif 'Plane_baton)1)mat_0' in names:kind='TrashBread'
 elif any('polySurface2' in n for n in names):kind='Phone'
 elif 'wallet_closed' in names:kind='Wallet'
 elif 'defaultMaterial.003' in names:kind='Battery'
 elif any(n.startswith('Radio_') for n in names):kind='LargeScrap'
 elif 'SM_PL_Cans_Energy500_crushed' in names or set(names)=={'Object_8.001','Object_6','Object_4.002'}:kind='Scrap'
 elif any('FoodCan' in n or 'SM_PL_Cans' in n for n in names):kind='Can'
 elif any('SM_PL_Bottles' in n or n.startswith('defaultMaterial') for n in names) or any(o.name.startswith('Object_') and o.parent and (o.parent.name.startswith('Cylinder.') or o.parent.name.startswith('Cube.')) for o in group):kind='Bottle'
 else:kind='Junk'
 category='Bag' if any('Bags_' in n or n.startswith('trashbag') for n in names) else 'Box' if any('Cardboard' in n for n in names) else 'Other'
 name='CompleteTrash_'+str(idx).zfill(3)
 # Combine material parts in world space, keeping every original mesh in the catalogue.
 dg=bpy.context.evaluated_depsgraph_get();parts=[]
 for source in group:
  mesh=bpy.data.meshes.new_from_object(source.evaluated_get(dg),depsgraph=dg);mesh.transform(source.matrix_world)
  for j,slot in enumerate(source.material_slots):
   if slot.material and j<len(mesh.materials):mesh.materials[j]=slot.material.copy()
  part=bpy.data.objects.new('Part',mesh);bpy.context.collection.objects.link(part);parts.append(part)
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.hide_set(False);o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();obj=bpy.context.object;obj.name=name;mesh=obj.data
 lo=[min(v.co[i] for v in mesh.vertices) for i in range(3)];hi=[max(v.co[i] for v in mesh.vertices) for i in range(3)];center=Vector([(lo[i]+hi[i])*.5 for i in range(3)])
 for v in mesh.vertices:v.co-=center
 dims=[hi[i]-lo[i] for i in range(3)];before=list(dims);factor=1
 # Dimensions are metres. Preserve shape and apply only plausible category bounds.
 if kind=='Bottle':
  longest=max(dims);factor=max(.16,min(.31,longest))/max(longest,.001)
 elif kind=='Phone':factor=.151/max(dims)
 elif kind=='Battery':factor=.050/max(dims)
 elif kind=='Wallet':factor=.125/max(dims)
 elif kind=='Can':factor=min(1,.21/max(dims))
 for v in mesh.vertices:v.co*=factor
 # Rotate intact upright drink containers / batteries, not individual labels.
 if kind in ['Bottle','Battery']:
  axis=dims.index(max(dims))
  if axis!=2:
   rotation=Vector((1,0,0) if axis==0 else (0,1,0)).rotation_difference(Vector((0,0,1)))
   for v in mesh.vertices:v.co=rotation@v.co
 bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(mesh);bm.free();mesh.update()
 if not mesh.uv_layers:mesh.uv_layers.new(name='UnityUV')
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(island_margin=.018);bpy.ops.object.mode_set(mode='OBJECT')
 img=bpy.data.images.new(name+'_Albedo',width=512 if kind in ['Phone','Wallet'] else 256,height=512 if kind in ['Phone','Wallet'] else 256,alpha=False)
 for m in mesh.materials:
  if not m:continue
  m.use_nodes=True;tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=img;m.node_tree.nodes.active=tex
  p=principled(m)
  emission=m.node_tree.nodes.new('ShaderNodeEmission')
  if p:
   emission.inputs['Color'].default_value=p.inputs['Base Color'].default_value
   if p.inputs['Base Color'].is_linked:m.node_tree.links.new(p.inputs['Base Color'].links[0].from_socket,emission.inputs['Color'])
  else:emission.inputs['Color'].default_value=m.diffuse_color
  output=next((n for n in m.node_tree.nodes if n.type=='OUTPUT_MATERIAL'),None)
  if output:m.node_tree.links.new(emission.outputs[0],output.inputs['Surface'])
 bpy.ops.object.bake(type='EMIT')
 img.filepath_raw=str(texdir/(name+'_Albedo.png'));img.file_format='PNG';img.save()
 mat=bpy.data.materials.new(name+'_Material');mat.use_nodes=True;p=principled(mat);p.inputs['Base Color'].default_value=(1,1,1,1);p.inputs['Roughness'].default_value=.8
 tex=mat.node_tree.nodes.new('ShaderNodeTexImage');tex.image=img;mat.node_tree.links.new(tex.outputs['Color'],p.inputs['Base Color'])
 mesh.materials.clear();mesh.materials.append(mat)
 for face in mesh.polygons:face.material_index=0
 export(out/(name+'.fbx'),[obj])
 lo=[min(v.co[i] for v in mesh.vertices) for i in range(3)];hi=[max(v.co[i] for v in mesh.vertices) for i in range(3)]
 products.append(dict(name=name,sources=names,source=' '.join(names),kind=kind,category=category,dimensions=[hi[i]-lo[i] for i in range(3)],originalDimensions=before,scaleCorrection=factor))
 materials.append(dict(name=mat.name,color=[1,1,1,1],texture='Textures/'+img.name+'.png',metallic=0,roughness=.88,transparent=False))
 bpy.data.objects.remove(obj,do_unlink=True)
 print('COMPLETE_TRASH',idx,len(groups),kind,category,flush=True)
json.dump(dict(materials=materials,products=products,sourceMeshCount=len(objects),coveredMeshCount=sum(len(p['sources']) for p in products)),open(out/'materials.json','w'),ensure_ascii=False,indent=2)
print('ALL_TRASH_DONE',len(products),len(objects),flush=True)
