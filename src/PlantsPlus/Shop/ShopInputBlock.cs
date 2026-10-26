using System;
using System.Collections.Generic;
using UnityEngine;

namespace PlantsPlus.Core.Shop
{
    // UIButton uses OnMouse* physics callbacks. A Canvas raycast curtain alone
    // does not intercept those, so suspend only originally enabled colliders.
    internal sealed class ShopInputBlock : IDisposable
    {
        private readonly List<Collider> colliders=new List<Collider>();
        private readonly List<Collider2D> colliders2D=new List<Collider2D>();
        private bool disposed;
        internal ShopInputBlock(GameObject owner)
        {
            try
            {
                foreach(var collider in owner.GetComponentsInChildren<Collider>(true))
                    if(collider.enabled){colliders.Add(collider);collider.enabled=false;}
                foreach(var collider in owner.GetComponentsInChildren<Collider2D>(true))
                    if(collider.enabled){colliders2D.Add(collider);collider.enabled=false;}
            }
            catch{Dispose();throw;}
        }
        public void Dispose()
        {
            if(disposed)return;
            disposed=true;
            foreach(var collider in colliders)if(collider!=null)collider.enabled=true;
            foreach(var collider in colliders2D)if(collider!=null)collider.enabled=true;
            colliders.Clear();colliders2D.Clear();
        }
    }
}
