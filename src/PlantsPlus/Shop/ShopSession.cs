using System;
namespace PlantsPlus.Core.Shop
{
    internal sealed class ShopSession
    {
        public int Page { get; private set; }
        public int PageCount { get; }
        public bool Closed { get; private set; }
        public ShopSession():this(0){}
        public ShopSession(int pageCount)
        {
            if(pageCount<0)throw new ArgumentOutOfRangeException(nameof(pageCount));
            PageCount=pageCount;
        }
        public bool Move(int delta)
        {
            if(Closed || (delta!=1 && delta!=-1))return false;
            int next=Page+delta;
            if(next<0 || next>=PageCount)return false;
            Page=next;return true;
        }
        public bool Close(){if(Closed)return false;Closed=true;return true;}
    }
}
