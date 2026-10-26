"""Read-only sprite/renderer references for a supplied pot bundle."""
import sys
from pathlib import Path
sys.path.insert(0, str(Path(__file__).resolve().parents[3] / ".tools" / "unitypy"))
import UnityPy
env = UnityPy.load(sys.argv[1])
objects = {o.path_id: o for o in env.objects}
for o in env.objects:
    if o.type.name in ("Transform", "SpriteRenderer", "Sprite", "Texture2D", "Material"):
        t = o.read_typetree()
        if o.type.name in ("Transform", "SpriteRenderer"):
            print(o.path_id, o.type.name, objects[t["m_GameObject"]["m_PathID"]].read_typetree()["m_Name"], {k:v for k,v in t.items() if k in ("m_Father","m_LocalPosition","m_LocalScale","m_Sprite","m_Enabled")})
        else:
            print(o.path_id, o.type.name, {k:v for k,v in t.items() if k in ("m_Name","m_Width","m_Height","m_Rect","m_Shader")})
