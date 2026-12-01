import bpy,json,sys,os
from mathutils import Vector
out=sys.argv[sys.argv.index('--')+1]
objects=[]
for o in bpy.data.objects:
 b=[o.matrix_world@Vector(c) for c in o.bound_box] if o.type=='MESH' else [o.matrix_world.translation]
 lo=[min(p[i] for p in b) for i in range(3)];hi=[max(p[i] for p in b) for i in range(3)]
 objects.append(dict(name=o.name,type=o.type,parent=o.parent.name if o.parent else None,collection=[c.name for c in o.users_collection],location=list(o.location),worldLocation=list(o.matrix_world.translation),scale=list(o.scale),min=lo,max=hi,dimensions=[hi[i]-lo[i] for i in range(3)],polygons=len(o.data.polygons) if o.type=='MESH' else 0,materials=[m.name for m in o.data.materials if m] if o.type=='MESH' else [],hide=o.hide_render))
report=dict(file=bpy.data.filepath,version=bpy.app.version_string,unitSystem=bpy.context.scene.unit_settings.system,unitScale=bpy.context.scene.unit_settings.scale_length,objects=objects,images=[dict(name=i.name,path=i.filepath,packed=bool(i.packed_file),size=list(i.size)) for i in bpy.data.images],collections=[dict(name=c.name,objects=len(c.objects)) for c in bpy.data.collections])
with open(out,'w') as f:json.dump(report,f,ensure_ascii=False,indent=2)
print('INSPECT_DONE',out,len(objects),'objects')
