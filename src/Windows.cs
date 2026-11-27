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
        internal static string Money(decimal value) { return "¥"+(decimal.Floor(value*100)/100).ToString("N2",CultureInfo.InvariantCulture); }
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
                MessageBox.Show(owner,ex.Message,"操作未保存",MessageBoxButtons.OK,MessageBoxIcon.Warning); return false;
            }
        }
    }

    internal sealed class PlanDialog : Form
    {
        readonly NumericUpDown[] numbers=new NumericUpDown[6];
        readonly CheckBox useLong=new CheckBox();
        internal Plan Result { get {
            return new Plan {Rounds=(int)numbers[0].Value,Focus=(int)numbers[1].Value,Short=(int)numbers[2].Value,
                Rate=numbers[3].Value,LongEvery=(int)numbers[4].Value,Long=(int)numbers[5].Value,UseLong=useLong.Checked};
        } }
        internal PlanDialog(Plan p) {
            UI.Style(this,"本组设置",new Size(345,356)); FormBorderStyle=FormBorderStyle.FixedDialog;
            MaximizeBox=MinimizeBox=ShowInTaskbar=false;
            var g=UI.Grid(62,38); g.Padding=new Padding(14,8,14,10); UI.Rows(g,11,11,11,11,11,11,11,13,10); Controls.Add(g);
            string[] labels={"本组专注轮数","每轮专注（分钟）","短休息（分钟）","每秒收入（元）","每几轮长休息","长休息（分钟）"};
            decimal[] values={p.Rounds,p.Focus,p.Short,p.Rate,p.LongEvery,p.Long};
            for(int i=0;i<labels.Length;i++) {
                int row=i<4 ? i : i+1;
                var n=new NumericUpDown {Dock=DockStyle.Fill,AccessibleName=labels[i], Minimum=i==3 ? 0 : 1,
                    Maximum=i==0 || i==4 ? 99 : i==3 ? 9999 : 999, DecimalPlaces=i==3 ? 2 : 0,
                    Increment=i==3 ? 0.1m : 1m,Value=values[i]};
                numbers[i]=n; g.Controls.Add(UI.Label(labels[i],UI.Body,UI.Ink),0,row); g.Controls.Add(n,1,row);
            }
            useLong.Text="启用长休息"; useLong.Dock=DockStyle.Fill; useLong.Checked=p.UseLong;
            useLong.CheckedChanged+=delegate { numbers[4].Enabled=numbers[5].Enabled=useLong.Checked; };
            numbers[4].Enabled=numbers[5].Enabled=p.UseLong; g.Controls.Add(useLong,0,4); g.SetColumnSpan(useLong,2);
            var actions=UI.Grid(50,50);
            var cancel=UI.Button("取消",UI.Sand,delegate {DialogResult=DialogResult.Cancel;});
            var save=UI.Button("保存",UI.Green,delegate {DialogResult=DialogResult.OK;});
            actions.Controls.Add(cancel,0,0); actions.Controls.Add(save,1,0); g.Controls.Add(actions,0,7); g.SetColumnSpan(actions,2);
            var factory=new LinkLabel {Text="恢复出厂设置…",Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,LinkColor=UI.Red};
            factory.LinkClicked+=delegate {DialogResult=DialogResult.Retry;};g.Controls.Add(factory,0,8);g.SetColumnSpan(factory,2);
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
            Text=AccessibleName=item==null ? "" : item.Name;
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
        readonly ToolStripMenuItem pin=new ToolStripMenuItem("窗口置顶");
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
            this.store=store; FormBorderStyle=FormBorderStyle.None;
            UI.Style(this,"番茄小卖部",new Size(390,171));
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
            actions.Controls.Add(UI.Button("进小卖部",UI.Green,delegate { using(var shop=new Shop(store)) shop.ShowDialog(this); RefreshView(); }),1,0);
            actions.Controls.Add(UI.Button("设置",UI.Sand,delegate { EditPlan(); }),2,0);
            var menu=new ContextMenuStrip(); menu.Items.Add("本组设置…",null,delegate { EditPlan(); });
            var end=menu.Items.Add("提前结算本组…",null,delegate {
                if(MessageBox.Show(this,"现在结束本组并结算已专注的时间和收入？","提前结算",MessageBoxButtons.OKCancel,
                    MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.OK) Apply((b,n)=>b.EndGroup(n));
            });
            pin.Click+=delegate { if(Apply((b,n)=>b.Pinned=!b.Pinned)) TopMost=store.Data.Pinned; };
            menu.Items.Add(pin);
            menu.Items.Add("恢复默认大小",null,delegate {
                SetBoundsOnScreen(Location,factorySize,Screen.FromControl(this).WorkingArea);
                SaveBounds();
            });
            menu.Items.Add("退出",null,delegate {Close();});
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
        void EditPlan() {
            using(var box=new PlanDialog(store.Data.Plan)) {
                DialogResult action=box.ShowDialog(this);
                if(action==DialogResult.OK) Apply((b,n)=>b.Configure(box.Result,n));
                if(action==DialogResult.Retry) FactoryReset();
            }
        }
        void FactoryReset() {
            if(MessageBox.Show(this,"清空所有金额、购买记录、番茄钟进度、自定义奖励和勋章图片，并恢复默认设置？此操作无法撤销。",
                "恢复出厂设置",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes) return;
            try {store.Reset();}
            catch(Exception ex) {
                if(!(ex is IOException || ex is UnauthorizedAccessException || ex is InvalidOperationException)) throw;
                MessageBox.Show(this,ex.Message,"重置失败");return;
            }
            writeError=false;TopMost=store.Data.Pinned;Size=factorySize;
            var area=Screen.PrimaryScreen.WorkingArea;Location=new Point(area.Left+24,area.Top+24);RefreshView();
        }
        void RefreshView() {
            Book b=store.Data; long now=DateTime.UtcNow.Ticks;
            bool done=b.Phase==Phase.Finished, focus=b.Phase==Phase.Focus;
            string stage=focus ? "专注" : b.Phase==Phase.ShortBreak ? "短休息" : "长休息";
            phase.Text=done ? "本组已结算" : stage+"   "+(focus ? b.Completed+1 : b.Completed)+" / "+b.Plan.Rounds+" 轮";
            if(displayed!=b) {
                for(int i=0;i<pins.Length;i++) {
                    var item=b.Items.FirstOrDefault(entry=>entry.Id==b.BadgeSlots[i] && entry.Badge);
                    pins[i].Display(item);pinNames.SetToolTip(pins[i],pins[i].Text);
                }
                displayed=b;ShapeWindow();
            }
            time.Text=UI.Time(done ? b.GroupFocus : b.Left(now));
            payTitle.Text=done ? "本组收入" : "本轮收入";
            pay.Text="+"+UI.Money((done ? b.GroupEarned : b.RoundEarned)+b.PendingPay(now));
            info.Text=done ? "已完成 "+b.Completed+" 轮  ·  左侧为实际专注时长" :
                b.Started!=0 ? (focus ? "专注中" : "休息中")+"  ·  余额 "+UI.Money(b.Balance(now)) :
                b.Elapsed>0 ? "已暂停" : focus ? "准备专注" : "本轮专注完成";
            play.Text=done ? "准备新一组" : b.Started!=0 ? "暂停" : b.Elapsed>0 ? "继续" : focus ? "开始专注" : "开始休息";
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
                try { using(var w=new Counter(new Store(file))) Application.Run(w); }
                catch(Exception e) { MessageBox.Show("无法打开番茄小卖部。\n"+e.Message,"番茄小卖部"); }
            }
        }
    }
}
