using System;
using System.Drawing;
using System.IO;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;

namespace PomodoroShop
{
    internal sealed class NewReward : Form
    {
        readonly TextBox name=new TextBox {Dock=DockStyle.Fill,MaxLength=48,AccessibleName=Locale.T("奖励名称", "Reward name")};
        readonly NumericUpDown cost=new NumericUpDown {Dock=DockStyle.Fill,Minimum=.01m,Maximum=99999999m,
            Value=300,DecimalPlaces=2,AccessibleName=Locale.T("兑换价格", "Price")};
        readonly string id;
        readonly bool isBadge;
        readonly Item original;
        byte[] artwork;
        readonly PictureBox picture=new PictureBox {Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom};
        internal Item Reward { get { return new Item(id,original!=null && name.Text.Trim()==original.DisplayName ? original.Name : name.Text.Trim(),cost.Value,isBadge) {Artwork=artwork}; } }
        internal NewReward(bool badge=false, Item existing=null) {
            original=existing; isBadge=badge; id=existing==null ? Guid.NewGuid().ToString("N") : existing.Id;
            if(existing!=null) { name.Text=existing.DisplayName; cost.Value=existing.Price; artwork=existing.Artwork; }
            string title=existing!=null ? (badge ? Locale.T("编辑勋章", "Edit badge") : Locale.T("编辑奖励", "Edit reward")) : badge ? Locale.T("新建勋章", "New badge") : Locale.T("上架自己的奖励", "New reward");
            UI.Style(this,title,new Size(350,265)); FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=ShowInTaskbar=false;
            var g=UI.Grid(40,60); g.Padding=new Padding(12);
            UI.Rows(g,16,16,48,20); Controls.Add(g);
            name.AccessibleName=badge ? Locale.T("勋章名称", "Badge name") : Locale.T("奖励名称", "Reward name");
            g.Controls.Add(UI.Label(name.AccessibleName,UI.Body,UI.Ink),0,0); g.Controls.Add(name,1,0);
            g.Controls.Add(UI.Label(Locale.T("价格", "Price") + " (" + Locale.Currency + ")",UI.Body,UI.Ink),0,1); g.Controls.Add(cost,1,1);
            g.Controls.Add(picture,0,2);
            if(badge || artwork!=null) picture.Image=BadgeArt.Get(Reward,128);
            var import=UI.Button(Locale.T("导入图片…", "Import image…"),UI.Sand,delegate {Import();});
            import.Dock=DockStyle.None;import.Anchor=AnchorStyles.Left;import.Size=new Size(110,34);
            g.Controls.Add(import,1,2);
            var cancel=UI.Button(Locale.T("取消", "Cancel"),UI.Sand,delegate {DialogResult=DialogResult.Cancel;});
            var save=UI.Button(existing==null ? Locale.T("上架", "List item") : Locale.T("保存", "Save"),UI.Green,delegate {
                if(string.IsNullOrWhiteSpace(name.Text)) { name.Focus(); return; } DialogResult=DialogResult.OK;
            });
            g.Controls.Add(cancel,0,3);g.Controls.Add(save,1,3); AcceptButton=save;CancelButton=cancel;
            Shown+=delegate {name.Focus();};
        }
        void Import() {
            using(var dialog=new OpenFileDialog {Title=isBadge ? Locale.T("选择勋章图片", "Choose a badge image") : Locale.T("选择奖励图片", "Choose a reward image"),Filter=Locale.T("图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif", "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif")}) {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                try {
                    LoadPicture(dialog.FileName);
                } catch(Exception ex) {
                    if(!(ex is IOException || ex is InvalidDataException || ex is ArgumentException || ex is UnauthorizedAccessException ||
                        ex is OutOfMemoryException || ex is System.Runtime.InteropServices.ExternalException)) throw;
                    MessageBox.Show(this,Locale.T("无法读取图片：", "Could not read image: ")+ex.Message,Locale.T("导入图片", "Import image"));
                }
            }
        }
        internal void LoadPicture(string path) {
            var bytes=BadgeArt.Import(path);
            var previewItem=Reward; previewItem.Artwork=bytes;
            var next=BadgeArt.Get(previewItem,128);
            var old=picture.Image;picture.Image=next;artwork=bytes;
            if(old!=null) old.Dispose();
        }
        protected override void Dispose(bool disposing) {
            if(disposing && picture.Image!=null) picture.Image.Dispose();
            base.Dispose(disposing);
        }
    }

    internal sealed class Shop : Form
    {
        readonly Store store;
        readonly Label balance=UI.Label("",UI.Total,UI.Green), earned=UI.Label("",UI.Body,UI.Ink);
        readonly TabControl tabs=new TabControl {Dock=DockStyle.Fill};
        readonly ListView rewards=List(),badges=List(),history=List();
        readonly Button action,add,edit,listing,remove;
        readonly CheckBox archived=new CheckBox {Text=Locale.T("查看已下架", "Show off-sale items"),Dock=DockStyle.Fill};
        readonly ImageList badgeImages=new ImageList {ColorDepth=ColorDepth.Depth32Bit,ImageSize=new Size(48,48)};
        readonly Timer timer=new Timer {Interval=300};
        static ListView List() {
            return new ListView {Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,MultiSelect=false,
                HideSelection=false,HeaderStyle=ColumnHeaderStyle.Nonclickable,BorderStyle=BorderStyle.None,Font=UI.Body};
        }
        static void Col(ListView list,string title,int width) { list.Columns.Add(title,width); }
        internal Shop(Store store) {
            this.store=store; UI.Style(this,Locale.T("番茄小卖部 · 商店", "Pomodoro Shop · Store"),new Size(467,393));
            MinimumSize=SizeFromClientSize(new Size(430,340)); ShowInTaskbar=false;
            var g=UI.Grid(100); g.Padding=new Padding(12); UI.Rows(g,12,8,59,10,11); Controls.Add(g);
            g.Controls.Add(balance,0,0);g.Controls.Add(earned,0,1);g.Controls.Add(tabs,0,2);
            Col(rewards,Locale.T("奖励", "Rewards"),195); Col(rewards,Locale.T("价格", "Price"),85); Col(rewards,Locale.T("已兑换", "Redeemed"),76);
            Col(badges,Locale.T("勋章", "Badges"),168); Col(badges,Locale.T("价格", "Price"),86); Col(badges,Locale.T("状态", "Status"),100);
            Col(history,Locale.T("兑换时间", "Purchased"),125); Col(history,Locale.T("商品", "Item"),138); Col(history,Locale.T("花费", "Cost"),90);
            AddPage(Locale.T("奖励", "Rewards"),rewards);AddPage(Locale.T("勋章", "Badges"),badges);AddPage(Locale.T("兑换记录", "History"),history);
            rewards.SmallImageList=badges.SmallImageList=badgeImages;
            var listingBar=UI.Grid(42,29,29);g.Controls.Add(listingBar,0,3);
            listing=UI.Button(Locale.T("下架所选", "Take off sale"),UI.Sand,delegate {
                var chosen=Selected(); if(chosen==null)return;
                if(UI.Save(this,store,(b,n)=>b.SetListed(chosen.Id,archived.Checked))) Reload(null);
            });
            remove=UI.Button(Locale.T("删除…", "Delete…"),UI.Sand,delegate { DeleteSelected(); });
            remove.EnabledChanged+=delegate {
                remove.BackColor=remove.Enabled ? UI.Sand : Color.FromArgb(218,218,218);
                remove.Cursor=remove.Enabled ? Cursors.Hand : Cursors.Default;
            };
            listingBar.Controls.Add(archived,0,0);listingBar.Controls.Add(listing,1,0);listingBar.Controls.Add(remove,2,0);
            archived.CheckedChanged+=delegate {Reload(null);};
            var buttons=UI.Grid(34,29,37); g.Controls.Add(buttons,0,4);
            add=UI.Button(Locale.T("＋ 自定义奖励", "+ New reward"),UI.Sand,delegate { EditItem(null); });
            edit=UI.Button(Locale.T("编辑勋章", "Edit badge"),UI.Sand,delegate { var chosen=Selected();if(chosen!=null) EditItem(chosen); });
            action=UI.Button(Locale.T("兑换", "Redeem"),UI.Green,delegate { Take(); });
            buttons.Controls.Add(add,0,0);buttons.Controls.Add(edit,1,0);buttons.Controls.Add(action,2,0);
            rewards.SelectedIndexChanged+=delegate {UpdateBalance();};badges.SelectedIndexChanged+=delegate {UpdateBalance();};
            tabs.SelectedIndexChanged+=delegate { UpdateBalance(); };
            Shown+=delegate {Reload(null);timer.Start();}; timer.Tick+=delegate { UpdateBalance(); };
        }
        void AddPage(string title,ListView list) { var page=new TabPage(title); page.Controls.Add(list);tabs.TabPages.Add(page); }
        Item Selected() {
            var list=tabs.SelectedIndex==0 ? rewards : badges;
            return tabs.SelectedIndex>1 || list.SelectedItems.Count==0 ? null : (Item)list.SelectedItems[0].Tag;
        }
        void Reload(string selected) {
            Book b=store.Data;
            rewards.BeginUpdate();badges.BeginUpdate();history.BeginUpdate();
            rewards.Items.Clear();badges.Items.Clear();history.Items.Clear();
            badgeImages.Images.Clear();
            foreach(var item in b.Items) {
                if(b.Unlisted.Contains(item.Id)!=archived.Checked) continue;
                int count=b.History.Count(r=>r.ItemId==item.Id);
                string status=item.Badge ? (b.IsWorn(item.Id) ? Locale.T("佩戴位 ", "Slot ")+(Array.IndexOf(b.BadgeSlots,item.Id)+1) : count>0 ? Locale.T("已拥有", "Owned") : archived.Checked ? Locale.T("已下架", "Off sale") : Locale.T("可购买", "On sale")) : count+Locale.T(" 次", "");
                var row=new ListViewItem(new[]{item.DisplayName,UI.Money(item.Price),status}) {Tag=item};
                if(item.Badge || (item.Artwork!=null && item.Artwork.Length>0)) {
                    using(var art=BadgeArt.Get(item,badgeImages.ImageSize.Width)) {
                        IntPtr listHandle=badgeImages.Handle;
                        badgeImages.Images.Add(item.Id,art);
                    }
                    row.ImageKey=item.Id;
                }
                (item.Badge ? badges : rewards).Items.Add(row);
                if(item.Id==selected) row.Selected=true;
            }
            foreach(var r in b.History.AsEnumerable().Reverse()) {
                string time=new DateTime(r.Utc,DateTimeKind.Utc).ToLocalTime().ToString("yy-MM-dd HH:mm");
                history.Items.Add(new ListViewItem(new[]{time,r.Name,UI.Money(r.Price)}));
            }
            foreach(var list in new[]{rewards,badges}) if(list.SelectedItems.Count==0 && list.Items.Count>0) list.Items[0].Selected=true;
            rewards.EndUpdate();badges.EndUpdate();history.EndUpdate();UpdateBalance();
        }
        void UpdateBalance() {
            if(action==null) return;
            Book b=store.Data; long now=DateTime.UtcNow.Ticks;
            decimal wallet=b.Balance(now);
            balance.Text=Locale.T("余额  ", "Balance  ")+UI.Money(wallet);
            earned.Text=Locale.T("累计赚取 ", "Total earned ")+UI.Money(b.AllEarned+b.PendingPay(now))+Locale.T("   ·   累计花费 ", "   ·   Total spent ")+UI.Money(b.Spent);
            Item item=Selected();
            archived.Visible=listing.Visible=remove.Visible=tabs.SelectedIndex<2;
            listing.Text=archived.Checked ? Locale.T("重新上架", "Relist") : Locale.T("下架所选", "Take off sale"); listing.Enabled=item!=null;
            remove.Enabled=item!=null && !Book.ProtectedBadge(item.Id);
            add.Visible=tabs.SelectedIndex<2 && !archived.Checked; add.Text=tabs.SelectedIndex==1 ? Locale.T("＋ 新建勋章", "+ New badge") : Locale.T("＋ 自定义奖励", "+ New reward");
            edit.Visible=tabs.SelectedIndex<2;edit.Text=tabs.SelectedIndex==0 ? Locale.T("编辑奖励", "Edit reward") : Locale.T("编辑勋章", "Edit badge");
            edit.Enabled=item!=null;action.Visible=tabs.SelectedIndex<2;
            action.Enabled=item!=null && ((!archived.Checked && wallet>=item.Price) || (item.Badge && b.Owns(item.Id)));
            if(item!=null && item.Badge && b.Owns(item.Id) && !b.IsWorn(item.Id) && b.FreeSlot<0) action.Enabled=false;
            action.Text=item==null ? Locale.T("选择商品", "Select an item") : item.Badge && b.Owns(item.Id) ?
                (b.IsWorn(item.Id) ? Locale.T("摘下勋章", "Remove badge") : b.FreeSlot<0 ? Locale.T("请先摘下一枚", "Slots full") : Locale.T("佩戴勋章", "Wear badge")) : archived.Checked ? Locale.T("已下架", "Off sale") : wallet<item.Price ?
                Locale.T("还差 ", "Need ")+UI.Money(Math.Ceiling((item.Price-wallet)*100)/100) : item.Badge ? (b.FreeSlot<0 ? Locale.T("购买勋章", "Buy badge") : Locale.T("购买并佩戴", "Buy and wear")) : Locale.T("兑换奖励", "Redeem reward");
        }
        void EditItem(Item existing) {
            using(var box=new NewReward(tabs.SelectedIndex==1,existing)) if(box.ShowDialog(this)==DialogResult.OK) {
                var item=box.Reward;
                if(UI.Save(this,store,(b,n)=>b.PutItem(item))) Reload(item.Id);
            }
        }
        void DeleteSelected() {
            var item=Selected();if(item==null || Book.ProtectedBadge(item.Id)) return;
            string note=store.Data.IsWorn(item.Id) ? Locale.T("当前佩戴的这枚勋章也会摘下。", "Your equipped badge will also be removed. ") : "";
            if(MessageBox.Show(this,String.Format(Locale.T("删除「{0}」？{1}历史成交记录会保留。", "Delete “{0}”? {1}Past purchases will stay in your history."),item.DisplayName,note),
                Locale.T("确认删除", "Delete item"),MessageBoxButtons.OKCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.OK) return;
            if(UI.Save(this,store,(b,n)=>b.DeleteItem(item.Id))) Reload(null);
        }
        void Take() {
            var item=Selected();if(item==null)return;
            if(item.Badge && store.Data.Owns(item.Id)) {
                if(UI.Save(this,store,(b,n)=>{if(b.IsWorn(item.Id)) b.Unwear(item.Id); else b.Wear(item.Id);} )) Reload(item.Id);
                return;
            }
            if(MessageBox.Show(this,String.Format(item.Badge ? Locale.T("花 {0} 购买「{1}」？", "Buy “{1}” for {0}?") : Locale.T("花 {0} 兑换「{1}」？", "Redeem “{1}” for {0}?"), UI.Money(item.Price), item.DisplayName),
                Locale.T("确认兑换", "Confirm purchase"),MessageBoxButtons.OKCancel,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.OK) return;
            if(UI.Save(this,store,(b,n)=>b.Buy(item.Id,n))) Reload(item.Id);
        }
        protected override void Dispose(bool disposing) { if(disposing) {timer.Dispose();rewards.SmallImageList=badges.SmallImageList=null;badgeImages.Dispose();} base.Dispose(disposing); }
    }
}
