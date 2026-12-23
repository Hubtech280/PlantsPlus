using System;
using UnityEngine;
using UnityEngine.UI;

namespace PlantsPlus.Core.Shop
{
    // Reuse the author's complete transparent image; never flatten its alpha
    // into a rectangular replacement for the dedicated zipper button.
    internal static class ShopEntryArtwork
    {
        // Both the stone and these controls move with MainMenu's authored
        // Grave animation. Never fall back to the stationary overlay canvas.
        internal static Transform? FindAnchor(Transform menu) => menu.Find("Grave/LowerButtons");

        internal static Button Build(Transform parent,Sprite zipper)
        {
            if(zipper==null || !zipper.texture.isReadable)
                throw new InvalidOperationException("Shop zipper must remain readable for alpha hit testing");
            var go=new GameObject("PlantsPlus_DaveShopEntry");go.layer=parent.gameObject.layer;
            var rect=go.AddComponent<RectTransform>();rect.SetParent(parent,false);
            rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.pivot=new Vector2(.5f,.5f);
            // The shallow space below Almanac and Options is in LowerButtons'
            // local frame, not screen coordinates. Lay the supplied tag flat
            // enough to keep it clear of the sacks and the footer.
            rect.anchoredPosition=new Vector2(112,-276);rect.sizeDelta=new Vector2(75,75);
            rect.localRotation=Quaternion.Euler(0,0,-45);
            if(parent.GetComponentInParent<GraphicRaycaster>()==null)
            {
                // Native buttons use physics. Supply a raycaster for this
                // graphic only when its parent canvas has none, inheriting
                // the existing canvas order rather than overriding it.
                var canvas=go.AddComponent<Canvas>();canvas.overrideSorting=false;
                var parentCanvas=parent.GetComponentInParent<Canvas>();
                if(parentCanvas!=null)canvas.worldCamera=parentCanvas.worldCamera;
                go.AddComponent<GraphicRaycaster>();
            }
            var image=go.AddComponent<Image>();image.sprite=zipper;image.type=Image.Type.Simple;
            image.preserveAspect=true;image.raycastTarget=true;image.alphaHitTestMinimumThreshold=.1f;
            var button=go.AddComponent<Button>();button.targetGraphic=image;
            button.transition=Selectable.Transition.ColorTint;
            var colors=button.colors;colors.normalColor=Color.white;
            colors.highlightedColor=new Color(1,.94f,.82f);colors.pressedColor=new Color(.75f,.75f,.75f);
            colors.selectedColor=Color.white;colors.colorMultiplier=1;colors.fadeDuration=.1f;
            // Keep the native PNG's original alpha, including when input is
            // blocked during entry / modal transitions. Disabled tint can
            // darken the artwork but must not make the tag ghost through snow.
            var disabled=colors.disabledColor;disabled.a=1f;colors.disabledColor=disabled;
            button.colors=colors;
            button.navigation=new Navigation{mode=Navigation.Mode.None};return button;
        }
    }
}
