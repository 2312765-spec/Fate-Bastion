"""Placeholder model for the Thuong nhan (Merchant) hero: the Quaternius RPG Rogue (CC0), Humanoid rig version.

Run from Assets/ThirdParty/Quaternius:
  blender --background --python Source~/build/process_merchant.py
Reads _Download~/RPG Characters - Nov 2020/Humanoid Rig Versions/FBX/Rogue.fbx, drops the stray default cube and any
non-mesh object, and writes Characters/RPGCharacters/Rogue.fbx with Rogue_Texture.png and Rogue_Dagger_Texture.png.
The Humanoid rig has no clips: Unity imports it as Humanoid and the hero animations (AC_Hero_Base + an override
controller of another hero) are retargeted onto it. Replace with a Hunyuan model later; only HeroArtCatalog changes.
"""
import os, shutil
import bpy

HERE = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))   # Assets/ThirdParty/Quaternius
SRC = os.path.join(HERE, "_Download~", "RPG Characters - Nov 2020")
DST = os.path.join(HERE, "Characters", "RPGCharacters")
TEXTURES = ("Rogue_Texture.png", "Rogue_Dagger_Texture.png")


def main():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=os.path.join(SRC, "Humanoid Rig Versions", "FBX", "Rogue.fbx"))
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    removed = [o.name for o in bpy.context.scene.objects if (o.type == "MESH" and o.name.startswith("Cube")) or o.type not in ("ARMATURE", "MESH")]
    for name in removed:
        bpy.data.objects.remove(bpy.data.objects[name], do_unlink=True)
    for a in list(bpy.data.actions):
        bpy.data.actions.remove(a)
    for o in bpy.context.view_layer.objects:
        o.select_set(o.type in ("ARMATURE", "MESH"))
    bpy.context.view_layer.objects.active = arm
    os.makedirs(DST, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=os.path.join(DST, "Rogue.fbx"), use_selection=True, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL", use_mesh_modifiers=True, add_leaf_bones=False, bake_anim=False,
        use_armature_deform_only=False, mesh_smooth_type="FACE", path_mode="STRIP", embed_textures=False,
        axis_forward="-Z", axis_up="Y", object_types={"ARMATURE", "MESH"})
    for t in TEXTURES:
        shutil.copyfile(os.path.join(SRC, "Textures", t), os.path.join(DST, t))
    meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
    print("[process_merchant] removed", removed, "meshes", [o.name for o in meshes], "tris", tris,
          "bones", len(arm.data.bones), "height", round(max(o.dimensions.z for o in meshes), 3))


main()
