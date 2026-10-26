"""Read-only authored shot hierarchy/event inventory for supplied Unity bundles."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[3] / ".tools" / "unitypy"))
import UnityPy

for filename in sys.argv[1:]:
    env = UnityPy.load(filename)
    objects = {obj.path_id: obj for obj in env.objects}
    print(filename)
    for obj in env.objects:
        if obj.type.name == "Transform":
            tree = obj.read_typetree()
            name = objects[tree["m_GameObject"]["m_PathID"]].read_typetree()["m_Name"]
            if name != "Shoot":
                continue
            while tree:
                name = objects[tree["m_GameObject"]["m_PathID"]].read_typetree()["m_Name"]
                print(name, tree["m_LocalPosition"], tree["m_LocalScale"])
                parent = tree["m_Father"]["m_PathID"]
                tree = objects[parent].read_typetree() if parent else None
        elif obj.type.name == "AnimationClip":
            tree = obj.read_typetree()
            print("clip", tree["m_Name"], [(e["time"], e["functionName"]) for e in tree["m_Events"]])
