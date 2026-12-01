import bpy,sys,json,math
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);data=json.load(open(out/'surfaces.json'));old=json.load(open(out.parent/'CompleteTrash/materials.json'));objects={o.name:o for o in bpy.data.objects if o.type=='MESH'}
scene=bpy.context.scene;scene.render.engine='CYCLES';scene.cycles.device='CPU';scene.cycles.samples=1;scene.render.bake.margin=8
for row in old['products']:
 if row['category']!='Box':continue
 sources=[objects[n] for n in row['sources']];parts=[]
 for src in sources:
  mesh=bpy.data.meshes.new_from_object(src.evaluated_get(bpy.context.evaluated_depsgraph_get()),depsgraph=bpy.context.evaluated_depsgraph_get())
  # Freeze every source sampler on the unmodified UV map before adding a bake atlas.
  original=next((u.name for u in mesh.uv_layers if u.active_render),mesh.uv_layers[0].name if mesh.uv_layers else '')
  for i,s in enumerate(src.material_slots):
   if not s.material:continue
   m=s.material.copy();mesh.materials[i]=m
   uv=m.node_tree.nodes.new('ShaderNodeUVMap');uv.uv_map=original
   for n in list(m.node_tree.nodes):
    if n.type=='TEX_IMAGE' and not n.inputs['Vector'].is_linked:m.node_tree.links.new(uv.outputs[0],n.inputs['Vector'])
    if n.type=='TEX_COORD':
     for l in list(n.outputs['UV'].links):m.node_tree.links.new(uv.outputs[0],l.to_socket)
  mesh.transform(src.matrix_world)
  p=bpy.data.objects.new('Part',mesh);bpy.context.collection.objects.link(p);parts.append(p)
 bpy.ops.object.select_all(action='DESELECT')
 for p in parts:p.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();go=bpy.context.object
 lo=Vector([min(v.co[k] for v in go.data.vertices) for k in range(3)]);hi=Vector([max(v.co[k] for v in go.data.vertices) for k in range(3)]);center=(lo+hi)*.5
 for v in go.data.vertices:v.co=(v.co-center)*row.get('scaleCorrection',1)
 atlas=go.data.uv_layers.new(name='UnityBake');go.data.uv_layers.active=atlas;atlas.active_render=True
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.uv.smart_project(island_margin=.025);bpy.ops.object.mode_set(mode='OBJECT')
 name=row['name']+'_Layered';image=bpy.data.images.new(name,width=1024,height=1024,alpha=False)
 for m in go.data.materials:
  p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');em=m.node_tree.nodes.new('ShaderNodeEmission');em.inputs['Color'].default_value=p.inputs['Base Color'].default_value
  if p.inputs['Base Color'].is_linked:m.node_tree.links.new(p.inputs['Base Color'].links[0].from_socket,em.inputs['Color'])
  output=next(n for n in m.node_tree.nodes if n.type=='OUTPUT_MATERIAL');m.node_tree.links.new(em.outputs[0],output.inputs['Surface'])
  tex=m.node_tree.nodes.new('ShaderNodeTexImage');tex.image=image;m.node_tree.nodes.active=tex
 bpy.ops.object.bake(type='EMIT');image.filepath_raw=str(out/'Textures'/(name+'.png'));image.file_format='PNG';image.save()
 coords=[tuple(x.uv) for x in go.data.uv_layers['UnityBake'].data]
 while len(go.data.uv_layers):go.data.uv_layers.remove(go.data.uv_layers[0])
 uv=go.data.uv_layers.new(name='UVMap')
 for i,c in enumerate(coords):uv.data[i].uv=c
 m=bpy.data.materials.new(name);m.use_nodes=True;go.data.materials.clear();go.data.materials.append(m)
 for f in go.data.polygons:f.material_index=0
 go.name='RestoredLayeredVisual';bpy.ops.object.select_all(action='DESELECT');go.select_set(True);bpy.context.view_layer.objects.active=go
 bpy.ops.export_scene.fbx(filepath=str(out/(row['name']+'.fbx')),use_selection=True,object_types={'MESH'},apply_unit_scale=True,global_scale=1,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE',path_mode='STRIP')
 data['materials']=[m for m in data['materials'] if m['name']!=name];data['materials'].append(dict(name=name,source='Layered native Blender material '+row['name'],baseTexture='Textures/'+name+'.png',color=[1,1,1,1],normalTexture=None,metalSmooth=None,glass=False,smoothness=.15,metallic=0))
 bpy.data.objects.remove(go,do_unlink=True);print('LAYERED_DONE',row['name'],flush=True)
json.dump(data,open(out/'surfaces.json','w'),indent=2,ensure_ascii=False)
