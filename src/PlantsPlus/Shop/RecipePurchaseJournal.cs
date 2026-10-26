using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace PlantsPlus.Core.Shop
{
    // The journal records entitlements, never a second currency balance.
    internal sealed class RecipePurchaseJournal
    {
        public sealed class PendingPurchase { public int Recipe {get;set;} public long Before {get;set;} public long After {get;set;} }
        public sealed class Record { public int Version {get;set;}=1; public List<int> Owned {get;set;}=new(); public PendingPurchase? Pending {get;set;} }
        private readonly string path;
        private Record record;
        private bool blocked;
        public RecipePurchaseJournal(string path)
        {
            this.path=path;
            record=File.Exists(path)?JsonSerializer.Deserialize<Record>(File.ReadAllText(path))??throw new IOException("Invalid recipe journal"):new Record();
            if(record.Version!=1)throw new IOException("Unsupported recipe journal");
            blocked=record.Pending!=null;
        }
        public bool Owns(int recipe)=>record.Owned.Contains(recipe);
        private void Save()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            string temporary=path+".tmp";
            byte[] bytes=JsonSerializer.SerializeToUtf8Bytes(record);
            using(var file=new FileStream(temporary,FileMode.Create,FileAccess.Write,FileShare.None)){file.Write(bytes,0,bytes.Length);file.Flush(true);}
            File.Move(temporary,path,true);
        }
        public bool Recover(long wallet)
        {
            var pending=record.Pending;if(pending==null){blocked=false;return true;}
            if(wallet!=pending.Before && wallet!=pending.After)return false;
            if(wallet==pending.After && !Owns(pending.Recipe))record.Owned.Add(pending.Recipe);
            record.Pending=null;Save();blocked=false;return true;
        }
        public string Buy(int recipe,Func<long> read,Action<long> write,Action saveWallet)
        {
            if(Owns(recipe))return "Owned";
            if(blocked)return "Failed";
            long price=recipe==6057?7000:recipe==6056?8000:0;
            if(price==0)return "Failed";
            long before=read();if(before<price)return "Insufficient";
            try
            {
                record.Pending=new PendingPurchase{Recipe=recipe,Before=before,After=before-price};Save();blocked=true;
                write(before-price);saveWallet();
                record.Owned.Add(recipe);record.Pending=null;Save();blocked=false;return "Bought";
            }
            catch
            {
                record.Owned.Remove(recipe);
                try{write(before);saveWallet();record.Pending=null;Save();blocked=false;}
                catch{blocked=true;}
                return "Failed";
            }
        }
    }
}
