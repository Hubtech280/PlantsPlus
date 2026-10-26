using System;
using System.Collections.Generic;
using Il2Cpp;
using UnityEngine;
using UnityEngine.Rendering;

namespace PlantsPlus.Core
{
    internal static class StormionLightning
    {
        private sealed class Impact
        {
            internal GameObject Root=null!;
            internal SpriteRenderer[] Sprites=null!;
        }
        private sealed class Beam
        {
            internal GameObject Root=null!;
            internal Transform Origin=null!;
            internal Zombie Target=null!;
            internal Zombie? Previous;
            internal LineRenderer[] Lines=null!;
            internal readonly List<Impact> Impacts=new();
            internal GameObject? SourceImpact;
            internal float Remaining=.9f;
        }
        [ThreadStatic] private static Beam? creating;
        private static readonly Dictionary<int,List<Beam>> beams=new();
        private static readonly Color Tint=new(.72f,.89f,.86f,1f);
        internal static void CaptureImpact(GameObject root)
        {
            if(creating==null || root==null)return;
            creating.Impacts.Add(new Impact{Root=root,Sprites=root.GetComponentsInChildren<SpriteRenderer>(true)});
            foreach(var ps in root.GetComponentsInChildren<ParticleSystem>(true))
            {var main=ps.main;main.startColor=new ParticleSystem.MinMaxGradient(Tint);}
        }
        internal static void Show(Prismflower source,Zombie target,int index,Zombie? previousTarget=null)
        {
            if(source.prism==null)return;
            var origin=source.transform.Find("body/cloud"+(index+1)) ?? source.shoot ?? source.transform;
            var beam=new Beam{Origin=origin,Target=target,Previous=previousTarget};
            var previous=creating;creating=beam;
            try
            {
                // Electronion's factory creates the real line AND its native
                // target splat. A plain PrismLine clone omits that effect.
                beam.Root=source.CreateLine(StartAnchor(beam),ZombieAnchor(target),0f,target.theZombieRow);
                // Reuse the actual impact produced by this version's native
                // Electronion factory. ElectricSplat's enum exists, but its
                // standalone resource is null in the user's runtime.
                if(beam.Impacts.Count>0 && beam.Impacts[0].Root!=null)
                {
                    beam.SourceImpact=UnityEngine.Object.Instantiate(beam.Impacts[0].Root);
                    CaptureImpact(beam.SourceImpact);
                }
            }
            catch{Release(beam);throw;}
            finally{creating=previous;}
            if(beam.Root==null){Release(beam);return;}
            beam.Root.name="StormionLightning";
            beam.Lines=beam.Root.GetComponentsInChildren<LineRenderer>(true);
            foreach(var group in beam.Root.GetComponentsInChildren<SortingGroup>(true))
                group.sortingLayerName="particle"+Math.Max(source.thePlantRow,target.theZombieRow);
            // Keep the native shader, texture, width and glow. Tint only
            // instance colors: multiplying a material tint flattened it.
            foreach(var line in beam.Lines){line.useWorldSpace=true;line.positionCount=2;}
            int key=source.gameObject.GetInstanceID();
            if(!beams.TryGetValue(key,out var owned))beams[key]=owned=new List<Beam>();
            owned.Add(beam);Paint(beam);
        }
        private static Vector3 StartAnchor(Beam beam)=>beam.Previous!=null?ZombieAnchor(beam.Previous):beam.Origin.position;
        private static Vector3 ZombieAnchor(Zombie target)=>target.col!=null && target.col.enabled?target.col.bounds.center:
            target.transform.position+new Vector3(0,.75f,0);
        private static void Paint(Beam beam)
        {
            var end=ZombieAnchor(beam.Target);
            foreach(var line in beam.Lines)
            {
                line.startColor=Tint;line.endColor=Tint;
                line.SetPosition(0,StartAnchor(beam));line.SetPosition(1,end);
            }
            foreach(var impact in beam.Impacts)
            {
                if(impact.Root==null)continue;
                impact.Root.transform.position=impact.Root==beam.SourceImpact?StartAnchor(beam):end;
                foreach(var sprite in impact.Sprites)
                    if(sprite!=null)sprite.color=new Color(Tint.r,Tint.g,Tint.b,sprite.color.a);
            }
        }
        internal static void Tick(GameObject owner)
        {
            int key=owner.GetInstanceID();if(!beams.TryGetValue(key,out var owned))return;
            for(int i=owned.Count-1;i>=0;i--)
            {
                var beam=owned[i];beam.Remaining-=Time.deltaTime;
                if(beam.Root==null || beam.Origin==null || beam.Target==null || !beam.Target.Alive || beam.Remaining<=0)
                {Release(beam);owned.RemoveAt(i);continue;}
                Paint(beam);
            }
            if(owned.Count==0)beams.Remove(key);
        }
        private static void Release(Beam beam)
        {
            if(beam.Root!=null)UnityEngine.Object.Destroy(beam.Root);
            foreach(var impact in beam.Impacts)if(impact.Root!=null)UnityEngine.Object.Destroy(impact.Root);
        }
        internal static void Clear(int key)
        {if(!beams.TryGetValue(key,out var owned))return;foreach(var beam in owned)Release(beam);beams.Remove(key);}
    }
}
