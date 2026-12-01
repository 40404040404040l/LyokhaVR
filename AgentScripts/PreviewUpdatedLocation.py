import bpy,sys,math
from pathlib import Path
from mathutils import Vector
out=Path(sys.argv[sys.argv.index('--')+1]);out.mkdir(exist_ok=True,parents=True)
s=bpy.context.scene;s.render.engine='BLENDER_WORKBENCH';s.display.shading.light='STUDIO';s.display.shading.color_type='MATERIAL';s.display.shading.show_shadows=True;s.display.shading.show_cavity=True;s.display.shading.cavity_type='BOTH';s.display.shading.background_type='WORLD';s.world.color=(.15,.15,.15);s.render.resolution_x=1000;s.render.resolution_y=800;s.render.resolution_percentage=100;s.render.image_settings.file_format='PNG';s.camera=None
cam=bpy.data.objects.new('InspectCamera',bpy.data.cameras.new('InspectCamera'));s.collection.objects.link(cam);s.camera=cam
for name,pos,target,ortho in [('overview', (24,-38,35),(-4,-14,1),45),('entry',(5.6,-1.4,1.7),(4,-2.2,1.2),0),('shop',(-8.9,-21.7,1.8),(-9.75,-23.8,1.1),0),('container',(-1,-.5,3.5),(-3.2,-2,1),0)]:
 cam.location=pos;cam.rotation_euler=(Vector(target)-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.type='ORTHO' if ortho else 'PERSP';cam.data.ortho_scale=ortho or 10;cam.data.lens=22;s.render.filepath=str(out/(name+'.png'));bpy.ops.render.render(write_still=True)
