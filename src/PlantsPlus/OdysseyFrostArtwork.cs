using System;
using System.Collections.Generic;
using System.IO;
using Il2Cpp;
using UnityEngine;
namespace PlantsPlus.Core
{
    // Art sliced from Aurora's exact supplied Icy Projectiles atlas. Native
    // renderer size is restored/compensated by the projectile runtime.
    internal static class OdysseyFrostArtwork
    {
        private static readonly Dictionary<string,Sprite> sprites=new();
        internal static Sprite Get(string name)
        {
            if(sprites.TryGetValue(name,out var cached)&&cached!=null)return cached;
            using var stream=typeof(OdysseyFrostArtwork).Assembly.GetManifestResourceStream("PlantsPlus.Resources.Sprites.OdysseyFrost."+name+".png")??throw new InvalidOperationException("Missing Icy Projectiles art: "+name);
            using var bytes=new MemoryStream();stream.CopyTo(bytes);
            var tex=new Texture2D(2,2,TextureFormat.RGBA32,false);
            if(!ImageConversion.LoadImage(tex,bytes.ToArray(),true))throw new InvalidOperationException("Invalid Icy Projectiles art: "+name);
            tex.name=name;tex.filterMode=FilterMode.Bilinear;tex.wrapMode=TextureWrapMode.Clamp;
            var sp=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,.5f),tex.width);sp.name=name;sprites[name]=sp;return sp;
        }
        internal static void Register()
        {
            var map=new Dictionary<BulletType,(Sprite Art,string[] NativeSprites)>();
            void Add(string name,string[] nativeSprites,params string[] bulletNames)
            {
                foreach(var n in bulletNames)
                    if(Enum.TryParse<BulletType>(n,out var t)&&Enum.IsDefined(typeof(BulletType),t))map[t]=(Get(name),nativeSprites);
            }
            // Match both the native BulletType and the actual rendered sprite.
            // Some plants reuse a pea class with a totally different sprite
            // (e.g. Gold/SilverThreePeater). The enum alone cannot prove an art match.
            // Aurora: the large blue orb from Icy Projectiles is a frozen
            // Super Cherry, not a pea. Ordinary Snow Peas use their native sprite.
            Add("FrostSuperCherry",new[]{"CherryBomb_left1"},"Bullet_superCherry");
            // If an eligible Odyssey shoots a green pea in place, use the actual
            // native Snow Pea artwork, while preserving that projectile's class.
            var stock=Resources.Load<GameObject>("bullet/prefabs/Bullet_snowPea");
            Sprite? nativeSnow=null;
            if(stock!=null)foreach(var sr in stock.GetComponentsInChildren<SpriteRenderer>(true))
                if(sr.sprite!=null&&sr.sprite.name=="ProjectileSnowPea"){nativeSnow=sr.sprite;break;}
            if(nativeSnow!=null)
                foreach(var type in new[]{BulletType.Bullet_pea,BulletType.Bullet_pea2,BulletType.Bullet_pea_curse,BulletType.Bullet_pea_garlic,BulletType.Bullet_puffPea})
                    map[type]=(nativeSnow,new[]{"ProjectilePea"});
            else Plugin.Logger.LogWarning("[Icy Projectiles] Native Snow Pea sprite not found; ordinary peas retain their native artwork.");
            Add("FrostGreyPea",new[]{"IronPeaBullet"},"Bullet_ironPea","Bullet_ironPea_air","Bullet_helmetPea","Bullet_puffIronPea");
            Add("FrostDarkPea",new[]{"black","red","Bullet_ironPea_curse"},"Bullet_helmetPea_black","Bullet_helmetPea_black_fire","Bullet_ironPea_curse");
            Add("FrostMelon",new[]{"pea1_top","pea"},"Bullet_steelPea","Bullet_steelPea_fire");
            Add("HeartAligned",new[]{"head"},"Bullet_magicTrack","Bullet_magicTrack_hypno");
            Add("MiniPea",new[]{"Weapon3"},"Bullet_ultimateKernal");
            Add("SpecialIcePea",new[]{"CherryBomb"},"Bullet_nuclear"); // Lightning-cracked cherry, not the special ice pea.
            Add("Garlic",new[]{"melon"},"Bullet_garlicBomb","Bullet_garlicMelon");
            Add("FrostSilverCoin",new[]{"coin_silver_dollar"},"Bullet_silverCoin");
            Add("FrostGoldCoin",new[]{"coin_gold_dollar"},"Bullet_goldCoin");
            Add("FrostSpike",new[]{"1"},"Bullet_ultimateCactus");
            Add("FrostNeedle",new[]{"spike"},"Bullet_iceTrack","Bullet_iceTrack_big");
            Add("FrostPortal",new[]{"zi_dan"},"Bullet_goldSquashKelp");
            Add("FrostIceShroomLarge",new[]{"DoomBullet_big","DoomBullet_big_ulti"},"Bullet_doom_big","Bullet_doom_big_ulti");
            Add("FrostIceShroomSmall",new[]{"DoomBullet","DoomBullet_ulti","DoomBullet_fire"},"Bullet_doom","Bullet_doom_ulti","Bullet_doom_fire","Bullet_doom_throw");
            FrostriwoodBootstrap.ConfigureFrostSprites(map);
            Plugin.Logger.LogInfo("[Icy Projectiles] Authored sprites linked to "+map.Count+" native bullet types.");
        }
    }
}
