import bpy,os,sys
from math import radians
from mathutils import Matrix
B="D:/Documents/GitHub/MoSimulator-Public/ModSource/5885-poseidon/Poseidon_2025.blend"
# Output path: first argument after "--". Without one it writes next to the .blend, not into Assets.
F=sys.argv[sys.argv.index("--")+1] if "--" in sys.argv else os.path.join(os.path.dirname(B),"Poseidon.fbx")
bpy.ops.wm.open_mainfile(filepath=B)
R=Matrix.Rotation(radians(-90),4,'Z'); obs=list(bpy.data.collections['Poseidon'].objects)
local={o:o.matrix_basis.copy() for o in obs}
for o in obs:
    o.matrix_parent_inverse=Matrix(); o.matrix_basis=R@local[o]@R.inverted()
    if o.type=='MESH': o.data.transform(R)
bpy.context.view_layer.update()
for o in bpy.context.scene.objects: o.select_set(o in obs)
# Blender's exporter mis-converts objects 3+ levels deep when bake_space_transform is on: a parent's
# local-space matrix must not itself be moved into the grandparent's space. Patch it for this run only.
from io_scene_fbx import fbx_utils as fu
_orig=fu.ObjectWrapper.fbx_object_matrix
def _fixed(self,scene_data,rest=False,local_space=False,global_space=False):
    if local_space and self._tag=='OB' and self.use_bake_space_transform(scene_data):
        return self.matrix_local@scene_data.settings.global_matrix_inv
    return _orig(self,scene_data,rest,local_space,global_space)
fu.ObjectWrapper.fbx_object_matrix=_fixed
bpy.ops.export_scene.fbx(filepath=F,use_selection=True,object_types={'MESH','EMPTY'},apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',bake_space_transform=True,axis_forward='-Z',axis_up='Y',mesh_smooth_type='FACE',bake_anim=False,use_mesh_modifiers=True,add_leaf_bones=False)
