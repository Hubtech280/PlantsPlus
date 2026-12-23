using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace PlantsPlus.Core.Shop
{
    // This file follows the native profile directory when it is renamed or backed up.
    // The native save remains the sole owner of the wallet.
    internal sealed class RecipePurchaseJournal
    {
        public sealed class PendingPurchase { public int Recipe {get;set;} public long Before {get;set;} public long After {get;set;} }
        public sealed class Record { public int Version {get;set;}=1; public List<int> Owned {get;set;}=new(); public PendingPurchase? Pending {get;set;} }
        private readonly string path;
        private Record record;

        private static long Price(int recipe) => recipe switch { 6057=>7000, 6056=>8000, _=>0 };

        private static Record Parse(string path)
        {
            var r=JsonSerializer.Deserialize<Record>(File.ReadAllText(path))??throw new IOException("Invalid recipe journal");
            if(r.Version!=1 || r.Owned==null || r.Owned.Any(id=>Price(id)==0) || r.Owned.Distinct().Count()!=r.Owned.Count)
                throw new IOException("Unsupported or damaged recipe journal");
            if(r.Pending is { } p && (Price(p.Recipe)==0 || p.After<0 || p.Before<Price(p.Recipe) ||
                    p.Before-Price(p.Recipe)!=p.After || r.Owned.Contains(p.Recipe)))
                throw new IOException("Damaged pending recipe purchase");
            return r;
        }

        public static RecipePurchaseJournal OpenProfile(string savePath,string nativeDataDirectory)
        {
            var saveDir=Path.GetDirectoryName(Path.GetFullPath(savePath))??throw new IOException("Invalid native save path");
            if(!string.Equals(Path.TrimEndingDirectorySeparator(saveDir),
                Path.TrimEndingDirectorySeparator(Path.GetFullPath(nativeDataDirectory)),StringComparison.OrdinalIgnoreCase))
                throw new IOException("Native profile data directory does not match the active save");
            var directory=Path.Combine(saveDir,"PlantsPlusShop");
            var target=Path.Combine(directory,"recipes.json");
            if(!File.Exists(target) && Directory.Exists(directory))
            {
                // Older builds named the journal with a hash of the absolute path.
                // The native rename moves the entire directory, including its legacy journal.
                // Never search elsewhere or pick a winner among competing journals.
                var legacy=Directory.EnumerateFiles(directory,"*.json",SearchOption.TopDirectoryOnly)
                    .Where(f=>Path.GetFileNameWithoutExtension(f) is string s && s.Length==64 && s.All(Uri.IsHexDigit))
                    .Take(2).ToArray();
                if(legacy.Length>1)throw new IOException("Multiple legacy recipe journals in this profile; no purchase rights changed");
                if(legacy.Length==1)
                {
                    _=Parse(legacy[0]);
                    File.Move(legacy[0],target,false);
                }
            }
            return new RecipePurchaseJournal(target);
        }

        private RecipePurchaseJournal(string path)
        {
            this.path=path;
            record=File.Exists(path)?Parse(path):new Record();
        }

        public bool Owns(int recipe)=>record.Owned.Contains(recipe);
        public bool HasPending=>record.Pending!=null;

        private void Save(Record next)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temporary=path+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                byte[] bytes=JsonSerializer.SerializeToUtf8Bytes(next);
                using(var file=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                { file.Write(bytes,0,bytes.Length);file.Flush(true); }
                File.Move(temporary,path,true);
                record=next;
            }
            finally
            {
                try { File.Delete(temporary); } catch(IOException) {} catch(UnauthorizedAccessException) {}
            }
        }

        public bool Recover(long wallet)
        {
            var pending=record.Pending;
            if(pending==null)return true;
            if(wallet!=pending.Before && wallet!=pending.After)return false;
            var next=new Record{Owned=new List<int>(record.Owned)};
            if(wallet==pending.After)next.Owned.Add(pending.Recipe);
            Save(next);
            return true;
        }

        public string Buy(int recipe,Func<long> read,Action<long> write,Action saveWallet,Func<long?> readPersistedWallet)
        {
            if(Owns(recipe))return "Owned";
            long price=Price(recipe);
            if(HasPending||price==0)return "Failed";
            long before=read();
            if(before<price)return "Insufficient";
            long after=before-price;
            Save(new Record{Owned=new List<int>(record.Owned),Pending=new PendingPurchase{Recipe=recipe,Before=before,After=after}});
            try
            {
                write(after);
                saveWallet();
            }
            catch(Exception)
            {
                // A native save may throw after it has already replaced the player file.
                // Inspect disk before making any decision, and never retry a debit here.
            }
            var disk=readPersistedWallet();
            if(disk==before)
            {
                write(before);
                Recover(before);
                return "Failed";
            }
            if(disk!=after)return "Failed"; // Keep pending for safe recovery; do not guess.
            Recover(after);
            return "Bought";
        }
    }
}
