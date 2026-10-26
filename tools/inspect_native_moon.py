"""Read-only native moon prefab graph inspection (UnityPy on local Python 3.13)."""
import sys
from pathlib import Path
sys.stdout.reconfigure(encoding="utf-8")
sys.path.insert(0, str(Path(__file__).resolve().parents[3] / ".tools" / "unitypy"))
import UnityPy
env = UnityPy.load(sys.argv[1])
objects = {obj.path_id: obj for obj in env.objects}
def walk(tid, depth=0):
    t = objects[tid].read_typetree(check_read=False)
    go = objects[t["m_GameObject"]["m_PathID"]].read_typetree()
    print(" " * depth, go["m_Name"], "transform", tid, {k:v for k,v in t.items() if k in ("m_LocalPosition", "m_LocalScale")})
    for item in go["m_Component"]:
        obj = objects[item["component"]["m_PathID"]]
        if obj.type.name == "Transform":
            continue
        tree = obj.read_typetree(check_read=False)
        keys = ("m_Script", "m_Color", "m_Sprite", "m_SortingOrder", "m_SortingLayerID", "m_Materials")
        print(" " * depth, obj.path_id, obj.type.name, {k:v for k,v in tree.items() if k in keys})
        if obj.type.name == "SpriteRenderer":
            sprite = objects[tree["m_Sprite"]["m_PathID"]].read_typetree()
            print(" SPRITE", sprite.get("m_Name"), sprite.get("m_Rect"))
    for child in t["m_Children"]:
        walk(child["m_PathID"], depth + 1)
walk(118540)
walk(102363)
