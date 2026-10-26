"""Read-only native PeaScaredy prefab references from the installed data archive."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[3]/'.tools'/'unitypy'))
import UnityPy
env=UnityPy.load(sys.argv[1])
objects={o.path_id:o for o in env.objects}
for obj in env.objects:
    if obj.type.name != 'GameObject': continue
    go=obj.read_typetree()
    if go.get('m_Name') != 'PeaScaredyPrefab': continue
    print('root',obj.path_id,go)
    for item in go['m_Component']:
        comp=objects.get(item['component']['m_PathID'])
        if comp is None: continue
        try: data=comp.read_typetree()
        except Exception as e: print(comp.type.name,str(e)); continue
        print('component',comp.type.name,{k:v for k,v in data.items() if k in ('m_Script','m_Controller','m_GameObject','m_Enabled') or 'layer' in k.lower() or 'axis' in k.lower()})
        if comp.type.name == 'Animator':
            controller=objects[data['m_Controller']['m_PathID']].read_typetree()
            print('native controller',controller.get('m_Name'))
            print('native clips',[objects[c['m_PathID']].read_typetree().get('m_Name') for c in controller.get('m_AnimationClips',[])])
