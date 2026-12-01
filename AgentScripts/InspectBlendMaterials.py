import bpy,json,sys
out=sys.argv[sys.argv.index('--')+1]
r=[]
for m in bpy.data.materials:
 if not m.users:continue
 nodes=[]
 if m.use_nodes:
  for n in m.node_tree.nodes:
   d=dict(type=n.type,name=n.name)
   if n.type=='BSDF_PRINCIPLED':d['inputs']={s.name: list(s.default_value) if hasattr(s.default_value,'__len__') else s.default_value for s in n.inputs if hasattr(s,'default_value') and s.name in ['Base Color','Metallic','Roughness','Alpha','Emission Color','Emission Strength']};d['links']={s.name:[l.from_node.type+':'+l.from_socket.name for l in s.links] for s in n.inputs if s.is_linked}
   if n.type=='TEX_IMAGE':d['image']=n.image.name if n.image else None
   nodes.append(d)
 r.append(dict(name=m.name,color=list(m.diffuse_color),nodes=nodes))
json.dump(r,open(out,'w'),ensure_ascii=False,indent=2)
