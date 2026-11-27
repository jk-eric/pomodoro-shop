using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;

namespace PomodoroShop
{
    internal static class UI
    {
        internal static readonly Color Paper=Color.FromArgb(255,249,237), Ink=Color.FromArgb(48,43,34),
            Green=Color.FromArgb(37,97,70), Red=Color.FromArgb(170,53,39), Sand=Color.FromArgb(242,231,209);
        internal static readonly Font Body=new Font("Microsoft YaHei UI",9f), Bold=new Font("Microsoft YaHei UI",10f,FontStyle.Bold),
            Big=new Font("Consolas",31f,FontStyle.Bold), Total=new Font("Consolas",15f,FontStyle.Bold);
        internal static Label Label(string text, Font font, Color color) {
            return new Label { Text=text, Font=font, ForeColor=color, Dock=DockStyle.Fill,
                AutoEllipsis=true, TextAlign=ContentAlignment.MiddleLeft, Margin=Padding.Empty };
        }
        internal static Button Button(string text, Color back, EventHandler click) {
            var b=new Button { Text=text,BackColor=back,ForeColor=back==Sand ? Ink : Color.White,Font=Body,
                FlatStyle=FlatStyle.Flat,AutoEllipsis=true,Cursor=Cursors.Hand, Dock=DockStyle.Fill,Margin=new Padding(0,2,5,2) };
            b.FlatAppearance.BorderSize=0; b.Click+=click; Round(b,7); return b;
        }
        internal static void Round(Control control,int radius) {
            EventHandler update=delegate {
                if(!control.IsHandleCreated || control.Width<2 || control.Height<2) return;
                float diameter;
                using(var g=control.CreateGraphics())
                    diameter=Math.Min(2*radius*g.DpiX/96f,Math.Min(control.Width,control.Height));
                float right=control.Width-diameter,bottom=control.Height-diameter;
                using(var path=new System.Drawing.Drawing2D.GraphicsPath()) {
                    path.AddArc(0,0,diameter,diameter,180,90);path.AddArc(right,0,diameter,diameter,270,90);
                    path.AddArc(right,bottom,diameter,diameter,0,90);path.AddArc(0,bottom,diameter,diameter,90,90);
                    path.CloseFigure();control.Region=new Region(path);
                }
            };
            control.HandleCreated+=update;control.SizeChanged+=update;update(control,EventArgs.Empty);
        }
        internal static TableLayoutPanel Grid(params float[] columns) {
            var g=new TableLayoutPanel { Dock=DockStyle.Fill,ColumnCount=columns.Length,Margin=Padding.Empty,Padding=Padding.Empty };
            foreach(float pct in columns) g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,pct)); return g;
        }
        internal static void Rows(TableLayoutPanel g,params float[] heights) {
            g.RowCount=heights.Length;
            foreach(float height in heights) g.RowStyles.Add(new RowStyle(SizeType.Percent,height));
        }
        internal static string Money(decimal value) { return Locale.Symbol+(decimal.Floor(value*100)/100).ToString("N2",CultureInfo.InvariantCulture); }
        internal static string Time(long ticks) {
            long seconds=(ticks+TimeSpan.TicksPerSecond-1)/TimeSpan.TicksPerSecond;
            return (seconds/60).ToString("00")+":"+(seconds%60).ToString("00");
        }
        internal static void Style(Form f,string title,Size size) {
            f.Text=title; f.Font=Body; f.AutoScaleDimensions=new SizeF(96,96); f.AutoScaleMode=AutoScaleMode.Dpi;
            f.ClientSize=size; f.BackColor=Paper; f.ForeColor=Ink; f.StartPosition=FormStartPosition.CenterParent;
        }
        internal static bool Save(Form owner,Store store,Action<Book,long> edit) {
            try { store.Change(edit); return true; }
            catch(Exception ex) {
                if (!(ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)) throw;
                MessageBox.Show(owner,ex.Message,Locale.T("操作未保存", "Could not save changes"),MessageBoxButtons.OK,MessageBoxIcon.Warning); return false;
            }
        }
    }

    internal sealed class PlanDialog : Form
    {
        readonly NumericUpDown[] numbers=new NumericUpDown[6];
        readonly CheckBox useLong=new CheckBox();
        readonly ComboBox language, currency;
        internal string Language { get { return Locale.LanguageCode(language); } }
        internal string Currency { get { return Locale.CurrencyCode(currency); } }
        internal Plan Result { get {
            return new Plan {Rounds=(int)numbers[0].Value,Focus=(int)numbers[1].Value,Short=(int)numbers[2].Value,
                Rate=numbers[3].Value,LongEvery=(int)numbers[4].Value,Long=(int)numbers[5].Value,UseLong=useLong.Checked};
        } }
        internal PlanDialog(Plan p, string languageCode, string currencyCode) {
            UI.Style(this,Locale.T("本组设置", "Session settings"),new Size(410,466)); FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=ShowInTaskbar=false;
            var g=UI.Grid(62,38); g.Padding=new Padding(14,8,14,10); UI.Rows(g,8,8,8,8,8,8,8,8,8,9,11,8); Controls.Add(g);
            string[] labels={Locale.T("本组专注轮数", "Focus rounds per session"),Locale.T("每轮专注（分钟）", "Focus (minutes)"),Locale.T("短休息（分钟）", "Short break (minutes)"),Locale.T("每秒收入", "Income per second"),Locale.T("每几轮长休息", "Rounds per long break"),Locale.T("长休息（分钟）", "Long break (minutes)")};
            decimal[] values={p.Rounds,p.Focus,p.Short,p.Rate,p.LongEvery,p.Long};
            for(int i=0;i<labels.Length;i++) {
                int row=i<4 ? i : i+1;
                var n=new NumericUpDown {Dock=DockStyle.Fill,AccessibleName=labels[i], Minimum=i==3 ? 0 : 1,
                    Maximum=i==0 || i==4 ? 99 : i==3 ? 9999 : 999, DecimalPlaces=i==3 ? 2 : 0,
                    Increment=i==3 ? 0.1m : 1m,Value=values[i]};
                numbers[i]=n; g.Controls.Add(UI.Label(labels[i],UI.Body,UI.Ink),0,row); g.Controls.Add(n,1,row);
            }
            useLong.Text=Locale.T("启用长休息", "Enable long breaks"); useLong.Dock=DockStyle.Fill; useLong.Checked=p.UseLong;
            useLong.CheckedChanged+=delegate { numbers[4].Enabled=numbers[5].Enabled=useLong.Checked; };
            numbers[4].Enabled=numbers[5].Enabled=p.UseLong; g.Controls.Add(useLong,0,4); g.SetColumnSpan(useLong,2);
            language=Locale.LanguageBox(languageCode); currency=Locale.CurrencyBox(currencyCode);
            g.Controls.Add(UI.Label(Locale.SettingsTitle,UI.Body,UI.Ink),0,7); g.Controls.Add(language,1,7);
            g.Controls.Add(UI.Label(currency.AccessibleName,UI.Body,UI.Ink),0,8); g.Controls.Add(currency,1,8);
            var note=UI.Label(Locale.UnitNote,UI.Body,UI.Ink);
            g.Controls.Add(note,0,9); g.SetColumnSpan(note,2);
            var actions=UI.Grid(50,50);
            var cancel=UI.Button(Locale.T("取消", "Cancel"),UI.Sand,delegate {DialogResult=DialogResult.Cancel;});
            var save=UI.Button(Locale.T("保存", "Save"),UI.Green,delegate {DialogResult=DialogResult.OK;});
            actions.Controls.Add(cancel,0,0); actions.Controls.Add(save,1,0); g.Controls.Add(actions,0,10); g.SetColumnSpan(actions,2);
            var factory=new LinkLabel {Text=Locale.T("恢复出厂设置…", "Factory reset…"),Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,LinkColor=UI.Red};
            factory.LinkClicked+=delegate {DialogResult=DialogResult.Retry;};g.Controls.Add(factory,0,11);g.SetColumnSpan(factory,2);
            AcceptButton=save; CancelButton=cancel;
        }
    }

    internal sealed class WornBadge : PictureBox
    {
        internal WornBadge() { Margin=Padding.Empty; SizeMode=PictureBoxSizeMode.Normal; Visible=false; }
        internal void Display(Item item) {
            var old=Image;
            Bitmap art=item==null ? null : BadgeArt.Get(item,Width);
            Image=art; if(old!=null) old.Dispose();
            Text=AccessibleName=item==null ? "" : item.DisplayName;
            if(art!=null) {
                // Use the actual artwork silhouette so gaps expose the desktop.
                using(var outline=new System.Drawing.Drawing2D.GraphicsPath()) {
                    for(int y=0;y<art.Height;y++) {
                        int x=0;
                        while(x<art.Width) {
                            while(x<art.Width && art.GetPixel(x,y).A<32) x++;
                            int start=x;
                            while(x<art.Width && art.GetPixel(x,y).A>=32) x++;
                            if(x>start) outline.AddRectangle(new Rectangle(start,y,x-start,1));
                        }
                    }
                    Region=new Region(outline);
                }
            } else Region=null;
            Visible=item!=null;
        }
        protected override void Dispose(bool disposing) {if(disposing && Image!=null) Image.Dispose();base.Dispose(disposing);}
    }
    internal sealed class Counter : Form
    {
        readonly Store store;
        readonly Label phase=UI.Label("",UI.Bold,UI.Red),
            time=UI.Label("",UI.Big,UI.Ink), pay=UI.Label("",UI.Total,UI.Green),
            info=UI.Label("",UI.Body,UI.Ink), payTitle=UI.Label("",UI.Body,UI.Green);
        readonly Button play;
        readonly System.Windows.Forms.Timer timer=new System.Windows.Forms.Timer {Interval=180};
        readonly ToolStripMenuItem pin=new ToolStripMenuItem();
        readonly WornBadge[] pins={new WornBadge(),new WornBadge(),new WornBadge()};
        readonly ToolTip pinNames=new ToolTip();
        readonly int badgeSide;
        int Overhang { get {return badgeSide/2;} }
        Book displayed;
        Size factorySize;
        Rectangle dragBounds;
        Point dragOrigin;
        AnchorStyles dragEdges;
        bool dragging;
        int grip;
        bool initialized, writeError;
        internal Counter(Store store) {
            this.store=store; Locale.Use(store.Data.Language,store.Data.Currency);
            pin.Text=Locale.T("窗口置顶", "Always on top"); FormBorderStyle=FormBorderStyle.None;
            UI.Style(this,Locale.T("番茄小卖部", "Pomodoro Shop"),new Size(390,171));
            MaximizeBox=false;
            StartPosition=FormStartPosition.Manual;
            using(Graphics graphics=CreateGraphics()) {
                grip=(int)Math.Ceiling(5*graphics.DpiX/96);
                badgeSide=2*(int)Math.Ceiling(time.Font.GetHeight(graphics)/2);
            }
            ClientSize=new Size(ClientSize.Width,ClientSize.Height+Overhang);
            MinimumSize=SizeFromClientSize(new Size(350,162+Overhang));
            Padding=new Padding(grip,grip+badgeSide,grip,grip);
            var g=UI.Grid(57,43); g.Padding=new Padding(9,1,5,2); UI.Rows(g,18,37,16,29); Controls.Add(g);
            phase.Dock=DockStyle.None;Controls.Add(phase);
            foreach(var pinView in pins) {
                pinView.Size=new Size(badgeSide,badgeSide); Controls.Add(pinView); pinView.BringToFront();
            }
            g.Controls.Add(time,0,0); g.SetRowSpan(time,2); g.Controls.Add(payTitle,1,0); g.Controls.Add(pay,1,1);
            payTitle.TextAlign=pay.TextAlign=ContentAlignment.MiddleRight;
            g.Controls.Add(info,0,2); g.SetColumnSpan(info,2);
            var actions=UI.Grid(40,34,26); g.Controls.Add(actions,0,3); g.SetColumnSpan(actions,2);
            play=UI.Button("",UI.Red,delegate { Apply((b,n)=>b.Toggle(n)); });
            actions.Controls.Add(play,0,0);
            actions.Controls.Add(UI.Button(Locale.T("进小卖部", "Shop"),UI.Green,delegate { using(var shop=new Shop(store)) shop.ShowDialog(this); RefreshView(); }),1,0);
            actions.Controls.Add(UI.Button(Locale.T("设置", "Settings"),UI.Sand,delegate { EditPlan(); }),2,0);
            var menu=new ContextMenuStrip(); menu.Items.Add(Locale.T("本组设置…", "Settings / Language…"),null,delegate { EditPlan(); });
            var end=menu.Items.Add(Locale.T("提前结算本组…", "Finish session early…"),null,delegate {
                if(MessageBox.Show(this,Locale.T("现在结束本组并结算已专注的时间和收入？", "Finish this session and keep the time and money earned so far?"),Locale.T("提前结算", "Finish session"),MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK) Apply((b,n)=>b.EndGroup(n));
            });
            pin.Click+=delegate { if(Apply((b,n)=>b.Pinned=!b.Pinned)) TopMost=store.Data.Pinned; };
            menu.Items.Add(pin);
            menu.Items.Add(Locale.T("恢复默认大小", "Restore default size"),null,delegate {
                SetBoundsOnScreen(Location,factorySize,Screen.FromControl(this).WorkingArea);
                SaveBounds();
            });
            menu.Items.Add(Locale.T("退出", "Exit"),null,delegate {Close();});
            menu.Opening+=delegate { pin.Checked=store.Data.Pinned; end.Enabled=store.Data.Phase!=Phase.Finished; };
            ContextMenuStrip=menu; TopMost=store.Data.Pinned;
            factorySize=Size;
            var data=store.Data;
            Rectangle area=data.HasBounds ? Screen.FromPoint(new Point(data.X,data.Y)).WorkingArea : Screen.PrimaryScreen.WorkingArea;
            SetBoundsOnScreen(data.HasBounds ? new Point(data.X,data.Y-Overhang) : new Point(area.Left+24,area.Top+24),
                data.HasBounds ? new Size(data.Width,data.Height+Overhang) : factorySize,area);
            SizeChanged+=delegate { ShapeWindow(); };
            EnableDrag(this); initialized=true;
            timer.Tick+=delegate { CheckClock(); }; Shown+=delegate {CheckClock(); timer.Start();};
            RefreshView();
        }
        void SetBoundsOnScreen(Point at,Size size,Rectangle area) {
            Size=new Size(Math.Min(area.Width,size.Width),Math.Min(area.Height,size.Height));
            Location=new Point(Math.Max(area.Left,Math.Min(area.Right-Width,at.X)),
                Math.Max(area.Top,Math.Min(area.Bottom-Height,at.Y)));
        }
        void ShapeWindow() {
            float d=Math.Min(5*grip,Math.Min(ClientSize.Width,ClientSize.Height-Overhang));
            if(d<=0)return;
            using(var path=new System.Drawing.Drawing2D.GraphicsPath()) {
                float right=ClientSize.Width-d,bottom=ClientSize.Height-d;
                path.AddArc(0,Overhang,d,d,180,90);path.AddArc(right,Overhang,d,d,270,90);
                path.AddArc(right,bottom,d,d,0,90);path.AddArc(0,bottom,d,d,90,90);path.CloseFigure();
                var shape=new Region(path);
                for(int i=0;i<pins.Length;i++) {
                    var pinView=pins[i];
                    int x=ClientSize.Width-3*grip-badgeSide-(pins.Length-1-i)*(badgeSide+grip);
                    pinView.Location=new Point(x,0);
                    if(pinView.Image==null || pinView.Region==null) continue;
                    using(var outline=pinView.Region.Clone()) {
                        outline.Translate(x,0);shape.Union(outline);
                    }
                }
                phase.SetBounds(3*grip,Overhang+grip,Math.Max(1,pins[0].Left-4*grip),Overhang);
                Region=shape;
            }
        }
        AnchorStyles Edges(Point p) {
            AnchorStyles edges=AnchorStyles.None;
            if(p.X<grip) edges|=AnchorStyles.Left;
            else if(p.X>=ClientSize.Width-grip) edges|=AnchorStyles.Right;
            int corner=grip*3;
            if(p.Y<Overhang)return AnchorStyles.None;
            if(p.Y<Overhang+grip || (edges!=AnchorStyles.None && p.Y<Overhang+corner)) edges|=AnchorStyles.Top;
            else if(p.Y>=ClientSize.Height-grip || (edges!=AnchorStyles.None && p.Y>=ClientSize.Height-corner)) edges|=AnchorStyles.Bottom;
            if((edges & (AnchorStyles.Top|AnchorStyles.Bottom))!=0) {
                if(p.X<corner) edges|=AnchorStyles.Left;
                else if(p.X>=ClientSize.Width-corner) edges|=AnchorStyles.Right;
            }
            return edges;
        }
        static Cursor GripCursor(AnchorStyles edge) {
            switch(edge) {
                case AnchorStyles.Left: case AnchorStyles.Right: return Cursors.SizeWE;
                case AnchorStyles.Top: case AnchorStyles.Bottom: return Cursors.SizeNS;
                case AnchorStyles.Left|AnchorStyles.Top: case AnchorStyles.Right|AnchorStyles.Bottom: return Cursors.SizeNWSE;
                case AnchorStyles.Right|AnchorStyles.Top: case AnchorStyles.Left|AnchorStyles.Bottom: return Cursors.SizeNESW;
                default: return Cursors.Default;
            }
        }
        void EnableDrag(Control surface) {
            if(surface is ButtonBase) return;
            surface.MouseDown+=delegate(object sender,MouseEventArgs e) {
                if(e.Button!=MouseButtons.Left) return;
                dragOrigin=surface.PointToScreen(e.Location); dragBounds=Bounds;
                dragEdges=Edges(PointToClient(dragOrigin));
                dragging=true; Capture=true;
            };
            foreach(Control child in surface.Controls) EnableDrag(child);
        }
        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            Cursor=GripCursor(dragging ? dragEdges : Edges(e.Location));
            if(!dragging) return;
            Point p=PointToScreen(e.Location); int dx=p.X-dragOrigin.X, dy=p.Y-dragOrigin.Y;
            Rectangle b=dragBounds;
            if(dragEdges==AnchorStyles.None) { Location=new Point(b.X+dx,b.Y+dy); return; }
            int left=b.Left,right=b.Right,top=b.Top,bottom=b.Bottom;
            if((dragEdges & AnchorStyles.Left)!=0) left=Math.Min(b.Right-MinimumSize.Width,b.Left+dx);
            if((dragEdges & AnchorStyles.Right)!=0) right=Math.Max(b.Left+MinimumSize.Width,b.Right+dx);
            if((dragEdges & AnchorStyles.Top)!=0) top=Math.Min(b.Bottom-MinimumSize.Height,b.Top+dy);
            if((dragEdges & AnchorStyles.Bottom)!=0) bottom=Math.Max(b.Top+MinimumSize.Height,b.Bottom+dy);
            Bounds=Rectangle.FromLTRB(left,top,right,bottom);
        }
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e); if(dragging && e.Button==MouseButtons.Left) Capture=false;
        }
        protected override void OnMouseCaptureChanged(EventArgs e) {
            base.OnMouseCaptureChanged(e);
            if(!dragging || Capture) return;
            dragging=false;
            if(Bounds!=dragBounds) SaveBounds();
        }
        void SaveBounds() {
            if(!initialized || WindowState!=FormWindowState.Normal) return;
            Rectangle bounds=Bounds;
            Apply((b,n)=>{ b.HasBounds=true;b.X=bounds.X;b.Y=bounds.Y+Overhang;b.Width=bounds.Width;b.Height=bounds.Height-Overhang; });
        }
        bool Apply(Action<Book,long> edit) {
            bool ok=UI.Save(this,store,edit); if(ok) writeError=false; RefreshView(); return ok;
        }
        void CheckClock() {
            Book b=store.Data; long now=DateTime.UtcNow.Ticks;
            if(!writeError && b.Started!=0 && b.Left(now)==0) {
                writeError=true;
                if(Apply((data,n)=>data.Advance(n))) System.Media.SystemSounds.Exclamation.Play();
            } else RefreshView();
        }
        internal bool Reopen { get; private set; }
        void EditPlan() {
            using(var box=new PlanDialog(store.Data.Plan,store.Data.Language,store.Data.Currency)) {
                DialogResult action=box.ShowDialog(this);
                if(action==DialogResult.OK) {
                    bool changed=box.Language!=store.Data.Language || box.Currency!=store.Data.Currency;
                    if(Apply((b,n)=>{ b.Configure(box.Result,n); b.Language=box.Language; b.Currency=box.Currency; }) && changed) {
                        Reopen=true; Close();
                    }
                }
                if(action==DialogResult.Retry) FactoryReset();
            }
        }
        void FactoryReset() {
            if(MessageBox.Show(this,Locale.T("清空所有金额、购买记录、番茄钟进度、自定义奖励和勋章图片，并恢复默认设置？此操作无法撤销。", "Erase the wallet, purchases, timer progress, custom items and images, and restore default settings? This is permanent."),
                Locale.T("恢复出厂设置", "Factory reset"),MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
            bool refreshLocale = store.Data.Language!="auto" || store.Data.Currency!=Locale.RegionalCurrency;
            try {store.Reset();}
            catch(Exception ex) {
                if(!(ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)) throw;
                MessageBox.Show(this,ex.Message,Locale.T("重置失败", "Reset failed"));return;
            }
            if(refreshLocale) { Reopen=true; Close(); return; }
            writeError=false;TopMost=store.Data.Pinned;Size=factorySize;
            var area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Left+24,area.Top+24);RefreshView();
        }
        void RefreshView() {
            Book b=store.Data; long now=DateTime.UtcNow.Ticks;
            bool done=b.Phase==Phase.Finished, focus=b.Phase==Phase.Focus;
            string stage=focus ? Locale.T("专注", "Focus") : b.Phase==Phase.ShortBreak ? Locale.T("短休息", "Short break") : Locale.T("长休息", "Long break");
            string round=(focus ? b.Completed+1 : b.Completed)+"/"+b.Plan.Rounds;
            string heading=done ? Locale.T("本组已结算","Finished") : stage+" "+round+Locale.T(" 轮","");
            if(displayed!=b) {
                for(int i=0;i<pins.Length;i++) {
                    var item=b.Items.FirstOrDefault(entry=>entry.Id==b.BadgeSlots[i] && entry.Badge);
                    pins[i].Display(item);pinNames.SetToolTip(pins[i],pins[i].Text);
                }
                displayed=b;ShapeWindow();
            }
            // Keep all three badge slots visible even on a narrow, high-DPI window.
            bool compact=!done && TextRenderer.MeasureText(heading,phase.Font).Width>phase.ClientSize.Width;
            phase.Text=compact ? round : heading;
            time.Text=UI.Time(done ? b.GroupFocus : b.Left(now));
            payTitle.Text=done ? Locale.T("本组收入", "Session earnings") : Locale.T("本轮收入", "Round earnings");
            pay.Text="+"+UI.Money((done ? b.GroupEarned : b.RoundEarned)+b.PendingPay(now));
            info.Text=done ? Locale.T("已完成 ", "Finished ")+b.Completed+Locale.T(" 轮  ·  左侧为实际专注时长", " rounds · Clock shows focus time") :
                b.Started!=0 ? (focus ? Locale.T("专注中", "Focusing") : Locale.T("休息中", "On break"))+Locale.T("  ·  余额 ", "  ·  Balance ")+UI.Money(b.Balance(now)) :
                b.Elapsed>0 ? Locale.T("已暂停", "Paused") : focus ? Locale.T("准备专注", "Ready to focus") : Locale.T("本轮专注完成", "Focus round complete");
            play.Text=done ? Locale.T("准备新一组", "New session") : b.Started!=0 ? Locale.T("暂停", "Pause") : b.Elapsed>0 ? Locale.T("继续", "Resume") : focus ? Locale.T("开始专注", "Start focus") : Locale.T("开始休息", "Start break");
            if(compact) info.Text=stage+" · "+info.Text;
        }
        protected override void Dispose(bool disposing) { if(disposing) {timer.Dispose();pinNames.Dispose();} base.Dispose(disposing); }
    }

    internal static class Program
    {
        [STAThread]
        public static void Main() {
            bool first;
            using(var guard=new Mutex(true,@"Local\PomodoroShop.Desktop.V1",out first)) {
                if(!first) return;
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PomodoroShop","account.xml");
                try {
                    var store=new Store(file);
                    bool reopen;
                    do {
                        using(var w=new Counter(store)) { Application.Run(w); reopen=w.Reopen; }
                    } while(reopen);
                }
                catch(Exception e) { MessageBox.Show(Locale.T("无法打开番茄小卖部。","Could not open Pomodoro Shop.") + Environment.NewLine+e.Message,Locale.T("番茄小卖部", "Pomodoro Shop")); }
            }
        }
    }
}
