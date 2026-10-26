"""Read-only bundle inventory: authored prefab/component paths and animation events."""
import sys
sys.path.insert(0, "../.tools/unitypy")
import UnityPy
for path in sys.argv[1:]:
    env=UnityPy.load(path)
    print("BUNDLE",path)
    print("CONTAINER",list(env.container.keys()))
    for obj in env.objects:
        if obj.type.name in ("GameObject","AnimationClip","SphereCollider","CircleCollider2D","BoxCollider2D","Animator"):
            data=obj.read_typetree()
            if obj.type.name=="GameObject": print(obj.path_id,"GO",data["m_Name"])
            elif obj.type.name=="AnimationClip": print("CLIP",data["m_Name"],"events",[(e["time"],e["functionName"]) for e in data["m_Events"]])
            else: print(obj.type.name,{k:v for k,v in data.items() if k in ("m_Size","m_Radius","m_IsTrigger","m_Offset","m_GameObject","m_Controller")})
