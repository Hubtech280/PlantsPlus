"""Read-only animator parameter/state inspection of authored Unity bundles."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parents[3]/'.tools'/'unitypy'))
import UnityPy
for filename in sys.argv[1:]:
    print(filename)
    env=UnityPy.load(filename)
    for obj in env.objects:
        if obj.type.name != 'AnimatorController': continue
        tree=obj.read_typetree()
        print('controller',tree.get('m_Name'))
        names=dict(tree.get('m_TOS',[]))
        data=tree.get('m_Controller',{})
        print('parameters',[(names.get(v['m_ID']),v['m_Type']) for v in data.get('m_Values',{}).get('data',{}).get('m_ValueArray',[])])
        for machine in data.get('m_StateMachineArray',[]):
            states=machine['data']['m_StateConstantArray']
            for wrapper in states:
                state=wrapper['data']
                print('state',names.get(state['m_NameID']),'speed=',names.get(state['m_SpeedParamID']))
                for tr in state['m_TransitionConstantArray']:
                    tr=tr['data']
                    print(' ->',names.get(states[tr['m_DestinationState']]['data']['m_NameID']),
                        'exit',tr['m_HasExitTime'],'conditions',[(names.get(c['data']['m_EventID']),c['data']['m_ConditionMode']) for c in tr['m_ConditionConstantArray']])
