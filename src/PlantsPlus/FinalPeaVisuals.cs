using UnityEngine;
namespace PlantsPlus.Core
{
    internal static class FinalPeaVisualPolicy
    {
        public static float ScaleMultiplier(int bulletType)=>bulletType==8057?1.15f:1f;
        public static bool AllowsRotation(int bulletType)=>bulletType!=8056;
    }
    // Change only the custom body's visual scale. Root transforms, collision
    // shapes, shadows, flame effects and damage-bearing components stay intact.
    internal static class FinalPeaVisuals
    {
        internal static void ResetFrostSprite(GameObject projectile)
        {
            var sprite=projectile.transform.Find("Sprite");
            if(sprite!=null)sprite.localRotation=Quaternion.identity;
        }
        private static SpriteRenderer? Body(GameObject root)
        {
            var sprite=root.transform.Find("Sprite");
            return sprite==null?null:sprite.GetComponent<SpriteRenderer>();
        }
        private static float Extent(GameObject root,SpriteRenderer body,bool reference)
        {
            var size=body.sprite.bounds.size;
            var x=root.transform.InverseTransformVector(body.transform.TransformVector(Vector3.right*size.x));
            var y=root.transform.InverseTransformVector(body.transform.TransformVector(Vector3.up*size.y));
            // Custom prefabs have unit roots. Ignore live root growth so a
            // gameplay modifier is not cancelled by this cosmetic correction.
            // Native reference roots are authored data (fire melon uses 0.4).
            if(reference){x=Vector3.Scale(x,root.transform.localScale);y=Vector3.Scale(y,root.transform.localScale);}
            return Mathf.Max(x.magnitude,y.magnitude);
        }
        internal static bool MatchBody(GameObject projectile,GameObject reference,float multiplier=1f)
        {
            var body=Body(projectile);var target=Body(reference);
            if(body==null || target==null || body.sprite==null || target.sprite==null)return false;
            float current=Extent(projectile,body,false),wanted=Extent(reference,target,true)*multiplier;
            if(current<=.00001f || wanted<=.00001f)return false;
            float ratio=wanted/current;
            // Small differences are artwork rounding, not a size regression.
            if(Mathf.Abs(1-ratio)>.02f)body.transform.localScale*=ratio;
            return true;
        }
    }
}
