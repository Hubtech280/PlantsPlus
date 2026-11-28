using UnityEngine;
namespace PlantsPlus.Core
{
    internal static class HypnoCannonVisuals
    {
        internal static void HideShadow(GameObject root)
        {
            var shadow=root.transform.Find("Shadow");
            if(shadow==null)return;
            var sprite=shadow.GetComponent<SpriteRenderer>();if(sprite!=null)sprite.enabled=false;
            shadow.gameObject.SetActive(false);
        }
        internal static float Span(GameObject root)
        {
            var child=root.transform.Find("Sprite");var body=child?.GetComponent<SpriteRenderer>();
            if(body==null||body.sprite==null)return 0;
            var size=body.sprite.bounds.size;
            var x=root.transform.InverseTransformVector(body.transform.TransformVector(Vector3.right*size.x));
            var y=root.transform.InverseTransformVector(body.transform.TransformVector(Vector3.up*size.y));
            // Both missile roots are authored at 0.4. Include the actual custom
            // root too: native spawning/pooling may reset it to unit scale.
            return Mathf.Max(Vector3.Scale(x,root.transform.localScale).magnitude,
                Vector3.Scale(y,root.transform.localScale).magnitude);
        }
        internal static bool MatchMissile(GameObject root,GameObject reference)
        {
            var visual=root.transform.Find("Sprite");if(visual==null)return false;
            float current=Span(root),target=Span(reference);
            if(current<=.00001f||target<=.00001f)return false;
            visual.localScale*=HypnoCannonRules.VisualScale(current,target);
            return true;
        }
    }
}
