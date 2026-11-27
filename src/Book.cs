using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml.Serialization;

namespace PomodoroShop
{
    public enum Phase { Focus, ShortBreak, LongBreak, Finished }

    public sealed class Plan
    {
        public int Rounds = 4, Focus = 25, Short = 5, Long = 15, LongEvery = 3;
        public bool UseLong = true;
        public decimal Rate = 1m;
    }

    public sealed class Item
    {
        public string Id, Name;
        public decimal Price;
        public bool Badge;
        public byte[] Artwork;
        internal string DisplayName {
            get {
                // A stock name follows the UI language. User-entered names are kept verbatim.
                switch (Id) {
                    case "game": return Name == "玩半小时游戏" ? Locale.T(Name, "Half an hour of gaming") : Name;
                    case "seed": return Name == "番茄幼苗" ? Locale.T(Name, "Tomato Seedling") : Name;
                    case "flower": return Name == "开花番茄" ? Locale.T(Name, "Tomato Blossom") : Name;
                    case "harvest": return Name == "丰收番茄" ? Locale.T(Name, "Tomato Harvest") : Name;
                    default: return Name;
                }
            }
        }
        public Item() { }
        public Item(string id, string name, decimal price, bool badge = false)
        { Id = id; Name = name; Price = price; Badge = badge; }
    }

    public sealed class Receipt
    {
        public string ItemId, Name;
        public long Utc;
        public decimal Price;
        public bool Badge;
    }

    public sealed class Book
    {
        internal static readonly Item[] Shelf = {
            new Item("game","玩半小时游戏",900),
            new Item("seed","番茄幼苗",300,true),
            new Item("flower","开花番茄",1500,true),
            new Item("harvest","丰收番茄",4500,true)
        };
        public string Language = "auto";
        public string Currency = "CNY"; // Wallets saved before currency selection used yuan.
        public Plan Plan = new Plan();
        public Phase Phase;
        public int Completed;
        public long Started, Elapsed, GroupFocus;
        public decimal AllEarned, GroupEarned, RoundEarned;
        public List<Item> Rewards = new List<Item>();
        public List<string> Unlisted = new List<string>();
        public List<string> DeletedStockRewards = new List<string>();
        public List<Receipt> History = new List<Receipt>();
        public string[] BadgeSlots = new string[3];
        // Older accounts stored a single badge under this XML element.
        [XmlElement("Equipped")]
        public string LegacyEquipped {
            get { return null; }
            set { if(!String.IsNullOrEmpty(value)) BadgeSlots[0]=value; }
        }
        internal bool IsWorn(string id) {return Array.IndexOf(BadgeSlots,id)>=0;}
        internal int FreeSlot {get {return Array.FindIndex(BadgeSlots,String.IsNullOrEmpty);} }
        public bool Pinned = true, HasBounds;
        public int X, Y, Width, Height;

        internal IEnumerable<Item> Items {
            get {
                return Shelf.Where(stock=>stock.Badge || !DeletedStockRewards.Contains(stock.Id))
                    .Select(stock=>Rewards.FirstOrDefault(i=>i.Id==stock.Id) ?? stock)
                    .Concat(Rewards.Where(i=>!Shelf.Any(stock=>stock.Id==i.Id)));
            }
        }
        internal void PutItem(Item updated) {
            int index=Rewards.FindIndex(i=>i.Id==updated.Id);
            if(index<0) Rewards.Add(updated); else Rewards[index]=updated;
        }
        internal void SetListed(string id,bool listed) {
            if(!Items.Any(i=>i.Id==id)) throw new InvalidOperationException(Locale.T("找不到这件商品。", "Item not found."));
            if(listed) Unlisted.Remove(id);
            else if(!Unlisted.Contains(id)) Unlisted.Add(id);
        }
        internal static bool ProtectedBadge(string id) { return Shelf.Any(i=>i.Badge && i.Id==id); }
        internal void DeleteItem(string id) {
            if(ProtectedBadge(id)) throw new InvalidOperationException(Locale.T("内置勋章只能下架，不能删除。", "Built-in badges can only be taken off sale."));
            if(!Items.Any(i=>i.Id==id)) throw new InvalidOperationException(Locale.T("找不到这件商品。", "Item not found."));
            if(Shelf.Any(i=>i.Id==id)) DeletedStockRewards.Add(id);
            Rewards.RemoveAll(i=>i.Id==id); Unlisted.Remove(id);
            Unwear(id);
        }
        internal long Duration {
            get { return (Phase == Phase.Focus ? Plan.Focus : Phase == Phase.LongBreak ? Plan.Long : Plan.Short)*TimeSpan.TicksPerMinute; }
        }
        internal long Pending(long now) {
            return Started == 0 ? 0 : Math.Max(0,Math.Min(Duration-Elapsed,now-Started));
        }
        internal long Left(long now) { return Phase == Phase.Finished ? 0 : Math.Max(0,Duration-Elapsed-Pending(now)); }
        internal decimal PendingPay(long now) { return Phase == Phase.Focus ? Pending(now)*Plan.Rate/TimeSpan.TicksPerSecond : 0; }
        internal decimal Spent { get { return History.Sum(h=>h.Price); } }
        internal decimal Balance(long now) { return AllEarned+PendingPay(now)-Spent; }
        internal bool Owns(string id) { return History.Any(h=>h.Badge && h.ItemId==id); }

        void Bank(long now)
        {
            long ticks = Pending(now);
            if (Phase == Phase.Focus) {
                decimal pay = ticks*Plan.Rate/TimeSpan.TicksPerSecond;
                GroupFocus += ticks; GroupEarned += pay; RoundEarned += pay; AllEarned += pay;
            }
            Elapsed += ticks; Started = 0;
        }
        Phase BreakAfter(int n) { return Plan.UseLong && n % Plan.LongEvery == 0 ? Phase.LongBreak : Phase.ShortBreak; }
        void FinishStage()
        {
            if (Phase == Phase.Focus) {
                Completed++;
                Phase = Completed >= Plan.Rounds ? Phase.Finished : BreakAfter(Completed);
            } else { Phase = Phase.Focus; RoundEarned = 0; }
            Started = Elapsed = 0;
        }
        internal bool Advance(long now)
        {
            if (Started == 0 || Left(now) > 0) return false;
            Bank(now); FinishStage(); return true;
        }
        internal void Toggle(long now)
        {
            if (Advance(now)) return;
            if (Phase == Phase.Finished) {
                Phase = Phase.Focus; Completed = 0; GroupEarned = RoundEarned = 0; GroupFocus = 0;
            } else if (Started == 0) Started = now;
            else Bank(now);
        }
        internal void EndGroup(long now)
        {
            Advance(now); Bank(now);
            Phase = Phase.Finished; Elapsed = 0;
        }
        internal void Configure(Plan next, long now)
        {
            Advance(now);
            bool running = Started != 0;
            Bank(now); Plan = next;
            if (Phase == Phase.Finished) return;
            if (Completed >= next.Rounds) { EndGroup(now); return; }
            if (Phase != Phase.Focus) Phase = BreakAfter(Completed);
            if (Elapsed >= Duration) FinishStage();
            else if (running) Started = now;
        }
        internal void Buy(string id,long now)
        {
            Advance(now);
            Item item = Items.Single(i=>i.Id==id);
            if(Unlisted.Contains(id)) throw new InvalidOperationException(Locale.T("商品已下架。", "This item is off sale."));
            if (item.Badge && Owns(id)) throw new InvalidOperationException(Locale.T("你已经拥有这枚勋章。", "You already own this badge."));
            if (Balance(now)<item.Price) throw new InvalidOperationException(Locale.T("余额不足。", "Insufficient balance."));
            if (Started!=0) { Bank(now); Started=now; }
            History.Add(new Receipt {ItemId=id,Name=item.DisplayName,Price=item.Price,Badge=item.Badge,Utc=now});
            if (item.Badge && FreeSlot>=0) Wear(id);
        }
        internal void Wear(string id)
        {
            if (!Owns(id) || !Items.Any(i=>i.Badge && i.Id==id)) throw new InvalidOperationException(Locale.T("没有可佩戴的这枚勋章。", "This badge is unavailable."));
            if(IsWorn(id))return;
            int slot=FreeSlot;
            if(slot<0) throw new InvalidOperationException(Locale.T("三个位置都已佩戴，请先摘下一枚。", "All three slots are full. Remove a badge first."));
            BadgeSlots[slot]=id;
        }
        internal void Unwear(string id) {
            int slot=Array.IndexOf(BadgeSlots,id);
            if(slot>=0) BadgeSlots[slot]=null;
        }
    }

    internal sealed class Store
    {
        static readonly XmlSerializer Xml = new XmlSerializer(typeof(Book));
        readonly string file;
        internal Book Data { get; private set; }
        internal Store(string path)
        {
            file = path;
            if (!File.Exists(path)) { Data = new Book { Currency = Locale.RegionalCurrency }; return; }
            using (var input = File.OpenRead(path)) Data = (Book)Xml.Deserialize(input);
        }
        // Commit each wallet and timer action together. A failed write leaves the live balance untouched.
        internal void Change(Action<Book,long> edit)
        {
            Book next;
            using (var copy = new MemoryStream()) {
                Xml.Serialize(copy,Data); copy.Position=0; next=(Book)Xml.Deserialize(copy);
            }
            edit(next,DateTime.UtcNow.Ticks);
            Commit(next,false);
        }
        internal void Reset() { Commit(new Book { Currency = Locale.RegionalCurrency },true); }
        void Commit(Book next,bool reset) {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            string tmp = file+".tmp";
            using (var outFile=File.Create(tmp)) { Xml.Serialize(outFile,next); outFile.Flush(true); }
            if(reset) File.Delete(file+".bak");
            if (File.Exists(file)) File.Replace(tmp,file,reset ? null : file+".bak"); else File.Move(tmp,file);
            Data=next;
        }
    }
}
