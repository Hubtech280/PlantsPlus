using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Il2Cpp;
using Il2CppTMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PlantsPlus.Core;

// The Christmas artwork is rendered strictly as a non-interactive visual layer.
// Keep the game's MainMenu and Grave hierarchy, animator and every button intact.
internal static class ChristmasMainMenu
{
    internal const string FrameName = "PvZFusionPlus_ChristmasMenu";
    private const float DesignWidth = 1920f, DesignHeight = 1080f;
    private const float GraveWidth = 1465.536f; // reference fit: 76.33% of canvas width
    private const float GraveHeight = GraveWidth * 832f / 1248f;
    private const string ResourcePrefix = "PlantsPlus.Resources.Branding.Christmas.";
    private static readonly string[] ResourceNames = {
        "MainMenuBackground.png", "MainMenuSecretAuroraCabbage.png", "MainMenuGround.png",
        "MainMenuBehindGraveLogicBlover.png", "MainMenuGrave.png",
        "MainMenuShadowPortal.png", "MainMenuShadowSign.png"
    };
    private static readonly string[] VisualNames = {
        "AuroraSea", "AuroraCabbageGhost", "Snow", "LogicBloverBehindGrave", "ChristmasGrave"
    };
    private static Texture2D[]? textures;
    private static bool textureLoadFailed;
    private static MainMenu? menu;
    private static MainMenu? failedMenu;
    private static RectTransform? frame;
    private static RectTransform? menuRect;
    private static RectTransform? canvasRect;
    private static RectTransform? nativeGrave, nativeGraveArt, plaques, changelog;
    private static readonly Vector2[] nativePlaqueUv = new Vector2[4];
    private static readonly Vector2[] nativeShadowUv = new Vector2[4];
    private static Vector2 originalPlaquePosition;
    private static Vector3 originalPlaqueScale, originalChangelogPosition;
    private static readonly List<(Transform Target, Vector3 Scale)> changelogTextScales = new();
    private static readonly string[] BagNames = { "Options", "Help", "Exit" };
    private static readonly Vector2[] BagPixels = {
        new Vector2(737f, 675f), new Vector2(828f, 699f), new Vector2(928f, 683f)
    };
    private static readonly RectTransform?[] bagControls = new RectTransform?[3];
    private static readonly Vector3[] oldBagPositions = new Vector3[3];
    // Native Enter.anim: -593 to 25 at 0.45s. idle.anim stays at 25.
    private const float GraveRestY = 25f;
    private static RawImage? waterArt;
    private static RectTransform? nativeWater, nativeOrb;
    private static Rect waterBaseUv;
    private static readonly List<(RectTransform Control, Vector3 Position, Vector3 Scale)> moved = new();
    private static readonly List<(Image Target, Sprite Sprite, Color Color)> swappedShadows = new();
    private static readonly Sprite?[] shadowSprites = new Sprite?[2];
    private static RectTransform? recipe, recipeCenter, shopEntry, updateButton, optionButton;
    private static readonly string[] PlaquePaths = { "AdvantureLevels","ChallengeLevels","IZLevels","SurvivalLevels" };
    private static readonly string[] ShadowPaths = { "ShadowAdvanture","ShadowGames","ShadowRiddle","ShadowSurvival" };
    private static readonly RectTransform?[] plateControls = new RectTransform?[4];
    private static readonly RectTransform?[] plateShadows = new RectTransform?[4];
    private static readonly Vector3[] oldPlatePos = new Vector3[4];
    private static readonly Vector3[] oldShadowPos = new Vector3[4];
    private static readonly string[] RowPaths = {
        "Grave/LowerButtons/mysterious", "Grave/LowerButtons/Garden",
        "Grave/LowerButtons/Travel", "Grave/LowerButtons/Almanac"
    };
    private static readonly Vector2[] RowCenters = {
        new Vector2(620f,927f), new Vector2(790f,925f),
        new Vector2(949f,925f), new Vector2(1096f,925f)
    };
    private static readonly float[] RowScales = { .83f, .78f, .80f, .80f };
    private static readonly RectTransform?[] rowControls = new RectTransform?[4];
    private static RawImage[]? visuals;
    private static Vector2 previousSize;
    private static Vector2 previousPosition;
    private static readonly List<(Graphic Graphic, bool WasEnabled)> hiddenNativeGraphics = new();

    [HarmonyPatch(typeof(MainMenu), "Update")]
    private static class Apply
    {
        [HarmonyPostfix, HarmonyPriority(Priority.Last)]
        private static void Postfix(MainMenu __instance) => Ensure(__instance);
    }

    internal static void Ensure(MainMenu current)
    {
        if (current == null || textureLoadFailed || current == failedMenu ||
            !current.gameObject.activeInHierarchy || current.gameObject.name.IndexOf("travel", StringComparison.OrdinalIgnoreCase) >= 0)
            return;
        if (menu != current || frame == null)
        {
            RestoreAndClear();
            // Use the actual native 4.2 MainMenu hierarchy. Do not skin the
            // second menu or a different interface merely sharing its class.
            if (current.transform.Find("Background") == null ||
                current.transform.Find("Grave/GraveBackground") == null)
                return;
            var rect = current.GetComponent<RectTransform>();
            var canvas = current.GetComponentInParent<Canvas>();
            if (rect == null || canvas == null || canvas.rootCanvas == null) return;
            var parentRect = canvas.rootCanvas.GetComponent<RectTransform>();
            if (parentRect == null || parentRect.rect.width <= 0f || parentRect.rect.height <= 0f) return;
            try
            {
                if (!LoadTextures()) return;
                menu = current;
                menuRect = rect;
                canvasRect = parentRect;
                nativeGrave = current.transform.Find("Grave")?.GetComponent<RectTransform>();
                nativeGraveArt = current.transform.Find("Grave/GraveBackground")?.GetComponent<RectTransform>();
                if (nativeGrave == null) throw new InvalidOperationException("Native Grave missing");
                BuildVisuals();
                BindControls(current);
                nativeWater = current.transform.Find("Background/Water")?.GetComponent<RectTransform>();
                nativeOrb = current.transform.Find("Background/Endoflame")?.GetComponent<RectTransform>();
                BindSceneControls(current);
                Layout();
                HideNativeOrnaments(current);
                Plugin.Logger.LogInfo($"[ChristmasMenu] Five scene PNGs and two shadow sprites applied; canvas {canvasRect.rect.width:F0}x{canvasRect.rect.height:F0}; native Grave art follows Enter; ghost original alpha retained.");
            }
            catch (Exception exception)
            {
                failedMenu = current;
                RestoreAndClear();
                Plugin.Logger.LogError("[ChristmasMenu] Native menu retained: " + exception);
            }
            return;
        }
        try
        {
            Layout();
            PositionChangelog(current);
            PositionShop(current);
            PositionSnowFront();
            AnimateWaterAndGhost();
            // A native animation can re-enable an old Image after startup.
            foreach (var ornament in hiddenNativeGraphics)
                if (ornament.Graphic != null && ornament.Graphic.enabled)
                    ornament.Graphic.enabled = false;
        }
        catch (Exception exception)
        {
            failedMenu = current;
            RestoreAndClear();
            Plugin.Logger.LogError("[ChristmasMenu] Visual layout failed; native menu restored: " + exception);
        }
    }

    private static bool LoadTextures()
    {
        if (textures != null)
        {
            // Menus are destroyed and recreated by SwitchTravelMode. A managed
            // array can outlive the native Unity textures after an asset unload.
            bool intact = true;
            foreach (var texture in textures)
                if (texture == null) { intact = false; break; }
            if (intact) return true;
            foreach (var sprite in shadowSprites)
                if (sprite != null) UnityEngine.Object.Destroy(sprite);
            Array.Clear(shadowSprites, 0, shadowSprites.Length);
            foreach (var texture in textures)
                if (texture != null) UnityEngine.Object.Destroy(texture);
            textures = null;
            Plugin.Logger.LogWarning("[ChristmasMenu] Native texture cache unloaded; decoding original PNGs again.");
        }
        var decoded = new Texture2D[ResourceNames.Length];
        try
        {
            int[] widths = { 1344, 1920, 1920, 1920, 1248, 289, 289 };
            int[] heights = { 756, 1080, 1080, 1080, 832, 61, 61 };
            for (int i = 0; i < ResourceNames.Length; i++)
            {
                string resource = ResourcePrefix + ResourceNames[i];
                using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)
                    ?? throw new InvalidOperationException("Missing embedded Christmas art " + resource);
                using var buffer = new MemoryStream();
                stream.CopyTo(buffer);
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                decoded[i] = tex;
                if (!ImageConversion.LoadImage(tex, buffer.ToArray(), true) || tex.width != widths[i] || tex.height != heights[i])
                    throw new InvalidOperationException("Unexpected Christmas image dimensions: " + resource);
                tex.name = ResourceNames[i];
                tex.filterMode = FilterMode.Bilinear;
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            }
            textures = decoded;
            return true;
        }
        catch (Exception exception)
        {
            foreach (var tex in decoded)
                if (tex != null) UnityEngine.Object.Destroy(tex);
            textureLoadFailed = true;
            Plugin.Logger.LogError("[ChristmasMenu] Unable to decode all five resources; native menu retained: " + exception);
            return false;
        }
    }

    private static void BuildVisuals()
    {
        var root = new GameObject(FrameName);
        frame = root.AddComponent<RectTransform>();
        frame.SetParent(menuRect, false);
        root.AddComponent<ChristmasSnowFollower>();
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(.5f, .5f);
        frame.localScale = Vector3.one;
        frame.localRotation = Quaternion.identity;
        // One contiguous visual group below Nameboard, Grave and all controls.
        frame.SetAsFirstSibling();
        visuals = new RawImage[VisualNames.Length];
        for (int i = 0; i < VisualNames.Length; i++)
        {
            var obj = new GameObject(VisualNames[i]);
            var rect = obj.AddComponent<RectTransform>();
            rect.SetParent(i < 2 ? frame : nativeGrave, false);
            if (i >= 2) rect.SetSiblingIndex(i - 1); // RecipeLevel, snow foreground, mascot, stone, native controls.
            rect.localScale = Vector3.one;
            rect.localRotation = Quaternion.identity;
            obj.AddComponent<CanvasRenderer>();
            var image = obj.AddComponent<RawImage>();
            image.texture = textures![i];
            image.color = Color.white; // preserve the ghost's authored alpha (peak 107/255)
            image.raycastTarget = false;
            visuals[i] = image;
        }
        // Split the exact authored background into its static sky/horizon and
        // lower sea at runtime; the latter inherits the native water rhythm.
        var waterGo = new GameObject("AuroraWaterMotion");
        var waterRect = waterGo.AddComponent<RectTransform>();
        waterRect.SetParent(frame, false);
        waterRect.SetSiblingIndex(1);
        waterGo.AddComponent<CanvasRenderer>();
        waterArt = waterGo.AddComponent<RawImage>();
        waterArt.texture = textures![0];
        waterArt.color = Color.white;
        waterArt.raycastTarget = false;
        previousSize = Vector2.zero;
        previousPosition = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
    }

    private static void Layout()
    {
        if (frame == null || menuRect == null || canvasRect == null || visuals == null) return;
        Rect parent = canvasRect.rect;
        // Native MainMenu's own rect is tiny and scaled 1.8: its anchors alone
        // do not represent the screen. Convert actual canvas corners into its
        // coordinates without changing that native root or its button offsets.
        Vector3 min = menuRect.InverseTransformPoint(canvasRect.TransformPoint(new Vector3(parent.xMin, parent.yMin, 0f)));
        Vector3 max = menuRect.InverseTransformPoint(canvasRect.TransformPoint(new Vector3(parent.xMax, parent.yMax, 0f)));
        Vector2 size = new Vector2(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y));
        Vector2 position = new Vector2((min.x + max.x) * .5f, (min.y + max.y) * .5f) - menuRect.rect.center;
        if (size.x <= .01f || size.y <= .01f) return;
        if ((size - previousSize).sqrMagnitude < .0001f && (position - previousPosition).sqrMagnitude < .0001f) return;
        frame.sizeDelta = size;
        frame.anchoredPosition = position;
        previousSize = size;
        previousPosition = position;

        // The source is 16:9. Preserve every character and stone proportion.
        // Scenic layers fill unusual screen ratios with UV crop; foreground
        // stays bottom-aligned while the ghost stays top-right and the stone
        // and mascot share the same bottom-right coordinate frame.
        float unit = Mathf.Min(size.x / DesignWidth, size.y / DesignHeight);
        SetBackdrop(visuals[0], size, false);
        SplitOcean(visuals[0]);
        SetAnchored(visuals[1], new Vector2(1f, 1f), DesignWidth * unit, DesignHeight * unit);
        SetSnowFront(size);
        SetGraveArt(visuals[3], DesignWidth * unit, DesignHeight * unit);
        SetGraveArt(visuals[4], GraveWidth * unit, GraveHeight * unit);
        PositionPlaques();
        PositionBags();
        LayoutSceneControls();
        if (menu != null) { PositionChangelog(menu, true); PositionShop(menu, true); }
        AnimateWaterAndGhost();
    }

    private static void BindControls(MainMenu current)
    {
        plaques = current.transform.Find("Grave/GraveButtons")?.GetComponent<RectTransform>();
        if (plaques != null)
        {
            originalPlaquePosition = plaques.anchoredPosition;
            originalPlaqueScale = plaques.localScale;
            // Do not move or scale until the native plate and shadow centres are sampled.
        }
        for (int i = 0; i < BagNames.Length; i++)
        {
            bagControls[i] = current.transform.Find("Grave/LowerButtons/" + BagNames[i])?.GetComponent<RectTransform>();
            if (bagControls[i] != null) oldBagPositions[i] = bagControls[i]!.localPosition;
        }
    }

    private static Vector3 GraveRestDelta()
    {
        if (nativeGrave == null || nativeGrave.parent == null) return Vector3.zero;
        return nativeGrave.parent.TransformVector(new Vector3(0f, GraveRestY - nativeGrave.anchoredPosition.y, 0f));
    }

    // Place the child at the authored canvas location IN THE REST POSE.
    // The animation then carries the child, without compensating its motion.
    private static void SetGraveArt(RawImage image, float width, float height)
    {
        if (nativeGrave == null || frame == null) return;
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = nativeGrave.pivot;
        rect.pivot = new Vector2(1f, 0f);
        rect.localScale = Vector3.one;
        rect.localRotation = Quaternion.identity;
        Vector3 bottomRight = frame.TransformPoint(new Vector3(frame.rect.xMax, frame.rect.yMin, 0f));
        Vector3 target = nativeGrave.InverseTransformPoint(bottomRight - GraveRestDelta());
        rect.localPosition = new Vector3(target.x, target.y, 0f);
        Vector3 x = nativeGrave.InverseTransformVector(frame.TransformVector(new Vector3(width, 0f, 0f)));
        Vector3 y = nativeGrave.InverseTransformVector(frame.TransformVector(new Vector3(0f, height, 0f)));
        rect.sizeDelta = new Vector2(Mathf.Abs(x.x), Mathf.Abs(y.y));
        image.uvRect = new Rect(0f, 0f, 1f, 1f);
    }

    // Native source grave is 825x507 (exported sprite); the supplied winter
    // art is 1248x832. Match the actual LEFT FACE and LANDIE ledge:
    // native (296,9) -> winter (448,70), native (624,330) ->
    // winter (943,526). This maps the face, not the transparent margins.
    private const float FaceScaleX=1.51f, FaceScaleY=1.421f;
    private static Vector2 NativeArtUv(RectTransform control)
    {
        if(nativeGraveArt==null)return Vector2.zero;
        var b=nativeGraveArt.rect;
        var center=nativeGraveArt.InverseTransformPoint(control.TransformPoint(control.rect.center));
        return new Vector2((center.x-b.xMin)/b.width,(b.yMax-center.y)/b.height);
    }
    private static Vector3 WinterFacePoint(RectTransform art,Vector2 uv)
    {
        var b=art.rect;
        float px=448f+(uv.x*825f-296f)*FaceScaleX;
        float py=70f+(uv.y*507f-9f)*FaceScaleY;
        return art.TransformPoint(new Vector3(b.xMin+b.width*px/1248f,b.yMax-b.height*py/832f,0f));
    }
    private static void PositionPlaques()
    {
        if(visuals==null||nativeGraveArt==null||plaques==null)return;
        var art=visuals[4].rectTransform;
        float oldW=nativeGraveArt.TransformVector(new Vector3(nativeGraveArt.rect.width,0,0)).magnitude;
        float oldH=nativeGraveArt.TransformVector(new Vector3(0,nativeGraveArt.rect.height,0)).magnitude;
        float newW=art.TransformVector(new Vector3(art.rect.width,0,0)).magnitude;
        float newH=art.TransformVector(new Vector3(0,art.rect.height,0)).magnitude;
        // The geometric mean keeps the plate artwork and LEVEL lettering
        // undistorted while the native centres follow the mapped face.
        float ratioX=newW/oldW*(825f*FaceScaleX/1248f);
        float ratioY=newH/oldH*(507f*FaceScaleY/832f);
        float uniform=Mathf.Sqrt(ratioX*ratioY);
        plaques.localScale=originalPlaqueScale*uniform;
        for(int i=0;i<plateControls.Length;i++)
        {
            var control=plateControls[i];
            if(control!=null&&control.parent!=null)
            {
                var pos=control.parent.InverseTransformPoint(WinterFacePoint(art,nativePlaqueUv[i]));
                pos.z=oldPlatePos[i].z;MoveControl(control,pos);
            }
            var shadow=plateShadows[i];
            if(shadow!=null&&shadow.parent!=null)
            {
                var pos=shadow.parent.InverseTransformPoint(WinterFacePoint(art,nativeShadowUv[i]));
                pos.z=oldShadowPos[i].z;shadow.localPosition=pos;
            }
        }
        Plugin.Logger.LogInfo("[ChristmasMenu] Native plaque face projection scale="+uniform.ToString("F4")+
            " (width "+ratioX.ToString("F4")+", height "+ratioY.ToString("F4")+")");
    }

    // Snow is a real foreground layer ABOVE the submerged machine, BELOW
    // the grave, mascot and controls. It remains at the canvas while the
    // native Grave moves; only its own local position counter-translates.
    private static void SetSnowFront(Vector2 size)
    {
        if(visuals==null||nativeGrave==null||frame==null)return;
        var image=visuals[2];
        var rect=image.rectTransform;
        rect.anchorMin=rect.anchorMax=nativeGrave.pivot;
        rect.pivot=new Vector2(.5f,.5f);rect.localScale=Vector3.one;
        rect.sizeDelta=new Vector2(
            Mathf.Abs(nativeGrave.InverseTransformVector(frame.TransformVector(new Vector3(size.x,0f,0f))).x),
            Mathf.Abs(nativeGrave.InverseTransformVector(frame.TransformVector(new Vector3(0f,size.y,0f))).y));
        float aspect=size.x/size.y, design=DesignWidth/DesignHeight;
        if(aspect>=design)image.uvRect=new Rect(0f,0f,1f,design/aspect);
        else{float w=aspect/design;image.uvRect=new Rect((1f-w)*.5f,0f,w,1f);}
        PositionSnowFront();
    }
    internal static void PositionSnowFront()
    {
        if(visuals==null||nativeGrave==null||frame==null)return;
        var rect=visuals[2].rectTransform;
        var pos=nativeGrave.InverseTransformPoint(frame.TransformPoint(frame.rect.center));
        pos.z=0f;
        if((rect.localPosition-pos).sqrMagnitude>.00001f)rect.localPosition=pos;
    }
    private static void PlaceRestControl(RectTransform? control,float x,float y)
    {
        if(control==null||control.parent==null)return;
        var pos=control.parent.InverseTransformPoint(DesignPoint(x,y)-GraveRestDelta());
        pos.z=control.localPosition.z;MoveControl(control,pos);
    }
    private static void PositionBags()
    {
        if (visuals == null) return;
        var art = visuals[4].rectTransform;
        var bounds = art.rect;
        for (int i = 0; i < bagControls.Length; i++)
        {
            var control = bagControls[i];
            if (control == null || control.parent == null) continue;
            var pixel = BagPixels[i];
            Vector3 world = art.TransformPoint(new Vector3(bounds.xMin + bounds.width * pixel.x / 1248f,
                bounds.yMax - bounds.height * pixel.y / 832f, 0f));
            var pos = control.parent.InverseTransformPoint(world);
            pos.z = oldBagPositions[i].z;
            MoveControl(control, pos);
        }
    }

    private static void PositionChangelog(MainMenu current, bool force = false)
    {
        if (frame == null || nativeGrave == null) return;
        var button = current.transform.Find("Grave/PvZFusionPlusChangelogButton")?.GetComponent<RectTransform>();
        if (button == null || button.parent == null) return;
        if (button == changelog && !force) return;
        if (button != changelog)
        {
            changelog = button;
            originalChangelogPosition = button.localPosition;
            Remember(button,.74f);
            // Keep the native plaque's label centred and within its bevel.
            var labels = button.GetComponentsInChildren<TextMeshProUGUI>(true);
            for (int i = 0; labels != null && i < labels.Length; i++)
            {
                var label = labels[i];
                if (label == null) continue;
                changelogTextScales.Add((label.transform, label.transform.localScale));
                label.transform.localScale *= .84f;
            }
        }
        var target = DesignPoint(1816f, 890f);
        var pos = button.parent.InverseTransformPoint(target - GraveRestDelta());
        pos.z = originalChangelogPosition.z;
        if ((button.localPosition - pos).sqrMagnitude > .0001f) MoveControl(button, pos);
    }
    // All layout coordinates are in the same 1920×1080 design frame.
    // Native controls retain their original parent, colliders and click events.
    private static Vector3 DesignPoint(float x, float y)
    {
        if (frame == null) return Vector3.zero;
        var b = frame.rect;
        float unit = Mathf.Min(b.width / DesignWidth, b.height / DesignHeight);
        return frame.TransformPoint(new Vector3(b.center.x + (x-960f)*unit,
            b.center.y + (540f-y)*unit, 0f));
    }

    private static void Remember(RectTransform control, float scale)
    {
        moved.Add((control, control.localPosition, control.localScale));
        control.localScale *= scale;
    }

    private static void MoveControl(RectTransform control, Vector3 pos)
    {
        // UIButton holds a native rest position for mouse feedback. Preserve
        // its relationship to the actual rect, rather than snapping it back
        // to the old layout on hover.
        var b = control.GetComponent<UIButton>();
        Vector3 oldLocal = control.localPosition;
        Vector3 oldWorld = control.position;
        Vector3 oldAnchor = control.anchoredPosition3D;
        Vector3 oldOrigin = b == null ? Vector3.zero : b.originPosition;
        control.localPosition = pos;
        if (b != null)
        {
            if ((oldOrigin-oldLocal).sqrMagnitude < .01f) b.originPosition = control.localPosition;
            else if ((oldOrigin-oldAnchor).sqrMagnitude < .01f) b.originPosition = control.anchoredPosition3D;
            else if ((oldOrigin-oldWorld).sqrMagnitude < .01f) b.originPosition = control.position;
        }
    }

    private static void BindSceneControls(MainMenu current)
    {
        recipe = current.transform.Find("Grave/RecipeLevel")?.GetComponent<RectTransform>();
        recipeCenter = current.transform.Find("Grave/RecipeLevel/Enter")?.GetComponent<RectTransform>();
        if (recipe != null) Remember(recipe, 1f);
        updateButton = current.transform.Find("Grave/UpdateInfoButton")?.GetComponent<RectTransform>();
        optionButton = current.transform.Find("Grave/OptionButton")?.GetComponent<RectTransform>();
        if (updateButton != null) Remember(updateButton,.74f);
        if (optionButton != null) Remember(optionButton,.74f);
        for (int i = 0; i < PlaquePaths.Length; i++)
        {
            plateControls[i]=current.transform.Find("Grave/GraveButtons/"+PlaquePaths[i])?.GetComponent<RectTransform>();
            plateShadows[i]=current.transform.Find("Grave/GraveButtons/"+ShadowPaths[i])?.GetComponent<RectTransform>();
            if(plateControls[i]!=null){oldPlatePos[i]=plateControls[i]!.localPosition;nativePlaqueUv[i]=NativeArtUv(plateControls[i]!);}
            if(plateShadows[i]!=null){oldShadowPos[i]=plateShadows[i]!.localPosition;nativeShadowUv[i]=NativeArtUv(plateShadows[i]!);}
        }
        for (int i = 0; i < RowPaths.Length; i++)
        {
            rowControls[i] = current.transform.Find(RowPaths[i])?.GetComponent<RectTransform>();
            if (rowControls[i] != null) Remember(rowControls[i]!, RowScales[i]);
        }
        // Exact replacement sprites supplied by Aurora. Preserve the native
        // shadow shape, transform and draw order; no colour filter.
        ReplaceShadow(current,"Leaves/NewAdv/Image_1",5,0);
        ReplaceShadow(current,"Leaves/HotLevel/Image",6,1);
    }

    private static void ReplaceShadow(MainMenu current,string path,int texIndex,int cache)
    {
        if(textures==null)return;
        var image=current.transform.Find(path)?.GetComponent<Image>();
        if(image==null||image.sprite==null)return;
        var original=image.sprite;
        if(shadowSprites[cache]==null)
        {
            var tex=textures[texIndex];
            var pivot=new Vector2(original.pivot.x/original.rect.width,original.pivot.y/original.rect.height);
            float ppu=original.pixelsPerUnit*tex.width/original.rect.width;
            var sprite=Sprite.Create(tex,new Rect(0f,0f,tex.width,tex.height),pivot,ppu);
            sprite.name=ResourceNames[texIndex];sprite.hideFlags |= HideFlags.DontUnloadUnusedAsset;
            shadowSprites[cache]=sprite;
        }
        swappedShadows.Add((image,original,image.color));
        image.sprite=shadowSprites[cache];
        image.color=Color.white;
    }
    private static void LayoutSceneControls()
    {
        if (frame == null || nativeGrave == null) return;
        var delta = GraveRestDelta();
        PlaceRestControl(updateButton,1816f,963f); PlaceRestControl(optionButton,1816f,1036f);
        if (recipe != null && recipeCenter != null && recipe.parent != null)
        {
            // Vanilla center 859.20 / 689.40; winter shoreline is ~64px higher.
            // Keep the entire native scale; the independent snow layer occludes its base.
            var target = DesignPoint(859.2f,625.4f)-delta;
            var shift = recipe.parent.InverseTransformVector(target-recipeCenter.position);
            var pos=recipe.localPosition+shift;pos.z=recipe.localPosition.z;
            recipe.localPosition=pos;
        }
        for (int i = 0; i < rowControls.Length; i++)
        {
            var control = rowControls[i];
            if (control==null||control.parent==null) continue;
            var center=RowCenters[i];
            var pose=control.parent.InverseTransformPoint(DesignPoint(center.x,center.y)-delta);
            pose.z=control.localPosition.z;MoveControl(control,pose);
        }
    }

    private static void PositionShop(MainMenu current, bool force=false)
    {
        if (frame==null||nativeGrave==null)return;
        var entry=current.transform.Find("Grave/LowerButtons/PlantsPlus_DaveShopEntry")?.GetComponent<RectTransform>();
        if(entry==null||entry.parent==null)return;
        if(entry==shopEntry&&!force)return;
        if(entry!=shopEntry){shopEntry=entry;Remember(entry,1f);}
        var pos=entry.parent.InverseTransformPoint(DesignPoint(1190f,1014f)-GraveRestDelta());
        pos.z=entry.localPosition.z;entry.localPosition=pos;
    }

    private static void SplitOcean(RawImage sky)
    {
        if(waterArt==null)return;
        var uv=sky.uvRect;
        const float horizonBelow = 1f-318f/756f;
        float cut=Mathf.Clamp(horizonBelow,uv.yMin,uv.yMax);
        float fraction=uv.height<=.0001f?0f:(cut-uv.yMin)/uv.height;
        var skyRect=sky.rectTransform;var waterRect=waterArt.rectTransform;
        skyRect.anchorMin=new Vector2(0f,fraction);skyRect.anchorMax=Vector2.one;
        skyRect.offsetMin=skyRect.offsetMax=Vector2.zero;
        sky.uvRect=new Rect(uv.x,cut,uv.width,uv.yMax-cut);
        waterRect.anchorMin=Vector2.zero;waterRect.anchorMax=new Vector2(1f,fraction);
        waterRect.offsetMin=waterRect.offsetMax=Vector2.zero;
        waterBaseUv=new Rect(uv.x,uv.yMin,uv.width,cut-uv.yMin);
        waterArt.uvRect=waterBaseUv;
    }
    private static void AnimateWaterAndGhost()
    {
        if(waterArt!=null&&nativeWater!=null)
        {
            float stretch=1f+Mathf.Max(0f,nativeWater.localScale.x-1f)*.24f;
            float w=waterBaseUv.width/stretch;
            waterArt.uvRect=new Rect(waterBaseUv.x+(waterBaseUv.width-w)*.5f,
                waterBaseUv.y,w,waterBaseUv.height);
        }
        if(visuals!=null&&nativeOrb!=null)
            visuals[1].rectTransform.anchoredPosition=new Vector2(0f,(nativeOrb.anchoredPosition.y+36f)*.48f);
    }
    private static void SetBackdrop(RawImage image, Vector2 size, bool bottomAligned)
    {
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(.5f, .5f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        float aspect = size.x / size.y;
        float designAspect = DesignWidth / DesignHeight;
        if (aspect >= designAspect)
        {
            float h = designAspect / aspect;
            image.uvRect = new Rect(0f, bottomAligned ? 0f : (1f - h) * .5f, 1f, h);
        }
        else
        {
            float w = aspect / designAspect;
            image.uvRect = new Rect((1f - w) * .5f, 0f, w, 1f);
        }
    }

    private static void SetAnchored(RawImage image, Vector2 anchor, float width, float height)
    {
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = new Vector2(width, height);
        image.uvRect = new Rect(0f, 0f, 1f, 1f);
    }

    private static void HideNativeOrnaments(MainMenu current)
    {
        // Verified decorative native nodes only. No button GameObjects or
        // animator paths are removed; the original enabled values can be restored.
        string[] oldPaths = { "Background", "Background/cloud", "Background/cloud2",
            "Background/Water", "Background/Endoflame", "Background/beach",
            "Background/Shadow", "Background/Shadow/Squalour", "Grave/GraveBackground", "Grave/GraveBackground/Flower1", "Grave/GraveBackground/Flower2", "Grave/GraveBackground/Flower3" };
        foreach (var path in oldPaths)
        {
            var graphic = current.transform.Find(path)?.GetComponent<Graphic>();
            Hide(graphic);
        }
        // Leaves hosts HotLevel/NewAdv and their native info labels: preserve it.
        // Background/Water/Update is likewise an interactive update widget.
    }

    private static void Hide(Graphic? graphic)
    {
        if (graphic == null || graphic.GetComponent<UIButton>() != null) return;
        hiddenNativeGraphics.Add((graphic, graphic.enabled));
        graphic.enabled = false;
    }

    private static void RestoreAndClear()
    {
        foreach (var ornament in hiddenNativeGraphics)
            if (ornament.Graphic != null) ornament.Graphic.enabled = ornament.WasEnabled;
        hiddenNativeGraphics.Clear();
        if (plaques != null) { plaques.anchoredPosition = originalPlaquePosition; plaques.localScale = originalPlaqueScale; }
        plaques = null;
        if (changelog != null) changelog.localPosition = originalChangelogPosition;
        changelog = null;
        foreach (var label in changelogTextScales)
            if (label.Target != null) label.Target.localScale = label.Scale;
        changelogTextScales.Clear();
        for (int i = 0; i < bagControls.Length; i++)
        {
            if (bagControls[i] != null) bagControls[i]!.localPosition = oldBagPositions[i];
            bagControls[i] = null;
        }
        if (visuals != null)
            for (int i = 2; i < visuals.Length; i++)
                if (visuals[i] != null) UnityEngine.Object.Destroy(visuals[i].gameObject);
        if (frame != null) UnityEngine.Object.Destroy(frame.gameObject);
        foreach(var m in moved)
            if(m.Control!=null){MoveControl(m.Control,m.Position);m.Control.localScale=m.Scale;}
        moved.Clear();recipe=recipeCenter=shopEntry=updateButton=optionButton=null;
        for(int i=0;i<plateControls.Length;i++)
        {
            if(plateControls[i]!=null)MoveControl(plateControls[i]!,oldPlatePos[i]);
            if(plateShadows[i]!=null)plateShadows[i]!.localPosition=oldShadowPos[i];
            plateControls[i]=null;plateShadows[i]=null;
        }
        foreach(var c in swappedShadows)if(c.Target!=null){c.Target.sprite=c.Sprite;c.Target.color=c.Color;}
        swappedShadows.Clear();
        for(int i=0;i<rowControls.Length;i++)rowControls[i]=null;
        waterArt=null;nativeWater=nativeOrb=null;
        nativeGrave = nativeGraveArt = null;
        frame = null;
        visuals = null;
        canvasRect = menuRect = null;
        menu = null;
    }
}

    // Unity evaluates the native Animator after normal Update. Align the
    // foreground after animation too, so no one-frame snow displacement.
    public sealed class ChristmasSnowFollower : MonoBehaviour
    {
        public ChristmasSnowFollower(IntPtr p) : base(p) { }
        public void LateUpdate() => ChristmasMainMenu.PositionSnowFront();
    }