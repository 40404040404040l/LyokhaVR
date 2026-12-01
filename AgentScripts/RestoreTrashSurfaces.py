# Read the supplied blend, preserve its original UV coordinates and material boundaries.
# Never saves or changes the source blend.
import bpy,sys,json,os,re,hashlib,math
from pathlib import Path
from mathutils import Vector,Matrix
import numpy as np
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(parents=True,exist_ok=True)
(out/'Textures').mkdir(exist_ok=True)
old=json.load(open(str(out.parent/'CompleteTrash'/'materials.json')))
objects={o.name:o for o in bpy.data.objects if o.type=='MESH'}
materials={};saved={}
def tag(s):return re.sub('[^A-Za-z0-9_]','_',s)[:35]+'_'+hashlib.sha1(s.encode()).hexdigest()[:8]
def image_file(image,normal=False):
 if not image:return None
 key=(image.name,normal)
 if key in saved:return saved[key]
 if not image.has_data:
  try:_=image.pixels[0]
  except:return None
 copy=image.copy();w,h=copy.size;limit=2048 if any(x in image.name.lower() for x in ['ruble','image_0.013','image_0.009']) else 1024
 if max(w,h)>limit:copy.scale(max(1,round(w*limit/max(w,h))),max(1,round(h*limit/max(w,h))))
 name=tag(image.name)+('_Normal' if normal else '')+'.png';copy.filepath_raw=str(out/'Textures'/name);copy.file_format='PNG';copy.save();bpy.data.images.remove(copy)
 saved[key]='Textures/'+name;return saved[key]
def find_image(socket,seen=None):
 seen=set() if seen is None else seen
 for link in socket.links:
  n=link.from_node
  if n in seen:continue
  seen.add(n)
  if n.type=='TEX_IMAGE' and n.image:return n.image
  for s in n.inputs:
   image=find_image(s,seen)
   if image:return image
 return None
def scalar(node_socket,n=512,seen=None):
 seen=set() if seen is None else seen
 if not node_socket.is_linked:
  v=node_socket.default_value
  return float(v) if not hasattr(v,'__len__') else np.array(v[:3],dtype=np.float32)
 link=node_socket.links[0];node=link.from_node;channel=link.from_socket.name
 if node in seen:return .5
 seen=seen|{node}
 if node.type=='TEX_IMAGE' and node.image:
  im=node.image.copy();im.scale(n,n);pixels=np.array(im.pixels[:],dtype=np.float32).reshape(n,n,4);bpy.data.images.remove(im)
  return pixels[:,:,3] if channel=='Alpha' else pixels[:,:,:3]
 if node.type in ['SEPARATE_COLOR','SEPRGB']:
  value=scalar(node.inputs[0],n,seen);index={'Red':0,'Green':1,'Blue':2,'R':0,'G':1,'B':2}.get(channel,0)
  return value[:,:,index] if isinstance(value,np.ndarray) and value.ndim==3 else value[index] if isinstance(value,np.ndarray) and value.ndim==1 else value
 if node.type=='MATH':
  a=scalar(node.inputs[0],n,seen);b=scalar(node.inputs[1],n,seen)
  ops={'MULTIPLY':lambda:a*b,'ADD':lambda:a+b,'SUBTRACT':lambda:a-b,'DIVIDE':lambda:a/np.maximum(np.abs(b),.0001),'MAXIMUM':lambda:np.maximum(a,b),'MINIMUM':lambda:np.minimum(a,b),'POWER':lambda:np.power(np.maximum(a,0),b)}
  return ops.get(node.operation,lambda:a)()
 if node.type=='MAP_RANGE':
  v=scalar(node.inputs['Value'],n,seen);a=scalar(node.inputs['From Min'],n,seen);b=scalar(node.inputs['From Max'],n,seen);c=scalar(node.inputs['To Min'],n,seen);d=scalar(node.inputs['To Max'],n,seen)
  t=(v-a)/np.maximum(np.abs(b-a),.0001)
  if node.clamp:t=np.clip(t,0,1)
  return c+(d-c)*t
 return .5
def scalar_array(socket,n):
 x=scalar(socket,n)
 if isinstance(x,np.ndarray) and x.ndim==3:x=np.mean(x[:,:,:3],axis=2)
 if isinstance(x,np.ndarray) and x.ndim==1:x=float(np.mean(x))
 return np.clip(np.broadcast_to(x,(n,n)),0,1)
def material(original):
 key=original.name if original else 'NoMaterial'
 if key in materials:return materials[key]['proxy']
 name='Restored_'+tag(key);p=next((x for x in original.node_tree.nodes if x.type=='BSDF_PRINCIPLED'),None) if original and original.use_nodes else None
 base=find_image(p.inputs['Base Color']) if p and p.inputs['Base Color'].is_linked else None
 if not p and original and original.use_nodes:
  base=next((node.image for node in original.node_tree.nodes if node.type=='TEX_IMAGE' and node.image),None)
 color=list(p.inputs['Base Color'].default_value) if p else list(original.diffuse_color) if original else [.3,.3,.3,1]
 normal=find_image(p.inputs['Normal']) if p and p.inputs['Normal'].is_linked else None
 glass=('glass' in key.lower()) or (p and p.inputs.get('Transmission Weight') and p.inputs['Transmission Weight'].default_value>.1)
 n=512
 metallic=scalar_array(p.inputs['Metallic'],n) if p else np.zeros((n,n));rough=scalar_array(p.inputs['Roughness'],n) if p else np.ones((n,n))*.75
 if glass:metallic=np.zeros((n,n));rough=np.clip(rough,.12,.33)
 packed=np.zeros((n,n,4),dtype=np.float32);packed[:,:,0]=metallic;packed[:,:,1]=1;packed[:,:,2]=1;packed[:,:,3]=1-rough
 im=bpy.data.images.new(name+'_MetalSmooth',width=n,height=n,alpha=True);im.colorspace_settings.name='Non-Color';im.pixels=packed.ravel().tolist();im.filepath_raw=str(out/'Textures'/(name+'_MetalSmooth.png'));im.file_format='PNG';im.save();bpy.data.images.remove(im)
 proxy=bpy.data.materials.new(name);proxy.use_nodes=True;proxy.diffuse_color=(1,1,1,1)
 info=dict(name=name,source=key,baseTexture=image_file(base),color=[1,1,1,1] if base else color,normalTexture=image_file(normal,True),metalSmooth='Textures/'+name+'_MetalSmooth.png',glass=bool(glass),smoothness=float(1-np.mean(rough)),metallic=float(np.mean(metallic)),proxy=proxy)
 materials[key]=info;return proxy
products=[]
for row in old['products']:
 name=row['name'];sources=[objects[s] for s in row['sources']];world=[]
 for source in sources:world.extend(source.matrix_world@Vector(c) for c in source.bound_box)
 lo=Vector([min(p[i] for p in world) for i in range(3)]);hi=Vector([max(p[i] for p in world) for i in range(3)]);center=(lo+hi)*.5
 rotation=Matrix.Identity(3)
 if row['kind'] in ['Bottle','Battery']:
  axis=max(range(3),key=lambda i:(hi-lo)[i])
  if axis!=2:rotation=Vector((1,0,0) if axis==0 else (0,1,0)).rotation_difference(Vector((0,0,1))).to_matrix()
 root=bpy.data.objects.new(name,None);bpy.context.collection.objects.link(root);parts=[]
 for i,source in enumerate(sources):
  mesh=bpy.data.meshes.new_from_object(source.evaluated_get(bpy.context.evaluated_depsgraph_get()),depsgraph=bpy.context.evaluated_depsgraph_get())
  mesh.transform(source.matrix_world)
  for v in mesh.vertices:v.co=rotation@((v.co-center)*row.get('scaleCorrection',1))
  if source.matrix_world.determinant()<0:mesh.flip_normals()
  proxy=[material(s.material) for s in source.material_slots];mesh.materials.clear()
  for m in proxy:mesh.materials.append(m)
  part=bpy.data.objects.new('WalletBody' if source.name=='wallet_closed' else 'MoneyVisual' if source.name=='money_from_wallet' else 'Part_'+str(i),mesh);bpy.context.collection.objects.link(part);part.parent=root;parts.append(part)
  # Keep the original render UV layer as UV0 for Unity.
  render=next((uv.name for uv in mesh.uv_layers if uv.active_render),None)
  if render and mesh.uv_layers[0].name!=render:
   uvdata=mesh.uv_layers[render].data;coords=[tuple(x.uv) for x in uvdata]
   for uv in list(mesh.uv_layers):mesh.uv_layers.remove(uv)
   uv=mesh.uv_layers.new(name='UVMap')
   for j,co in enumerate(coords):uv.data[j].uv=co
 bpy.ops.object.select_all(action='DESELECT')
 for o in [root]+parts:o.select_set(True)
 bpy.context.view_layer.objects.active=root
 bpy.ops.export_scene.fbx(filepath=str(out/(name+'.fbx')),use_selection=True,object_types={'EMPTY','MESH'},apply_unit_scale=True,global_scale=1,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,mesh_smooth_type='FACE',path_mode='STRIP',use_mesh_modifiers=True)
 products.append(dict(name=name,sources=row['sources'],kind=row['kind'],category=row['category']))
 for o in parts+[root]:bpy.data.objects.remove(o,do_unlink=True)
 print('RESTORED',name,flush=True)
json.dump(dict(materials=[{k:v for k,v in m.items() if k!='proxy'} for m in materials.values()],products=products,sourceMeshes=198,preservedUV=True),open(out/'surfaces.json','w'),ensure_ascii=False,indent=2)
print('SURFACES_DONE',len(products),len(materials),flush=True)
