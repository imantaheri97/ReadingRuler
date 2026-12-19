using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
[assembly: AssemblyTitle("چشم‌یار | Reading Ruler")]
[assembly: AssemblyVersion("1.1.0.0")]

class PanelLayer : Form {
    protected override CreateParams CreateParams {
        get {
            var p=base.CreateParams;
            p.ExStyle |= 0x80000 | 0x20 | 0x8000000 | 0x80; // layered, transparent, noactivate, toolwindow
            return p;
        }
    }
    protected override bool ShowWithoutActivation {get{return true;}}
    [DllImport("user32")] static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,int flags);
    [DllImport("user32")] static extern bool ShowWindow(IntPtr h,int mode);
    public PanelLayer(){
        FormBorderStyle=FormBorderStyle.None;
        ShowInTaskbar=false;
        AutoScaleMode=AutoScaleMode.None;
        StartPosition=FormStartPosition.Manual;
    }
    public void Place(Rectangle r,Color c,int percent){
        if(r.Height<=0 || percent==0){Off();return;}
        BackColor=c;
        double a=percent/100.0;
        if(Math.Abs(Opacity-a)>.001) Opacity=a;
        SetWindowPos(Handle,new IntPtr(-1),r.X,r.Y,r.Width,r.Height,0x50);
        Update();
    }
    public void Off(){if(IsHandleCreated) ShowWindow(Handle,0);}
}

class Ruler : ApplicationContext {
    const string title="چشم‌یار | Reading Ruler";
    [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
    struct Info {
        public int size,l,t,r,b,wl,wt,wr,wb,flags;
        [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string name;
    }
    [DllImport("user32")] static extern IntPtr MonitorFromPoint(Point p,int flags);
    [DllImport("user32",CharSet=CharSet.Unicode)] static extern bool GetMonitorInfo(IntPtr m,ref Info i);
    [DllImport("shcore")] static extern int GetDpiForMonitor(IntPtr m,int type,out uint x,out uint y);
    [DllImport("user32")] static extern bool GetCursorPos(out Point p);
    [DllImport("user32")] public static extern bool RegisterHotKey(IntPtr h,int id,int mod,int key);
    [DllImport("user32")] public static extern bool UnregisterHotKey(IntPtr h,int id);
    class Receiver : NativeWindow {
        public Action<int> fire;
        public Receiver(){CreateHandle(new CreateParams{Caption="ReadingRuler.Commands"});}
        protected override void WndProc(ref Message m){
            if(m.Msg==0x312) fire(m.WParam.ToInt32());
            else base.WndProc(ref m);
        }
    }
    readonly Receiver receiver=new Receiver();
    readonly PanelLayer[] layers=Enumerable.Range(0,4).Select(i=>new PanelLayer()).ToArray();
    readonly Timer timer=new Timer{Interval=16};
    readonly NotifyIcon tray=new NotifyIcon();
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ReadingRuler.ini");
    readonly Dictionary<int,int> ids=new Dictionary<int,int>();
    int serial;
    public int[] keys={3*256+82,3*256+76,3*256+38,3*256+40,3*256+27};
    public int height=40,shade=28;
    public Color edge=Color.FromArgb(25,177,155);
    public bool active,locked;
    public Rectangle band;
    IntPtr monitor;
    string device;
    int y,step;
    Rectangle bounds;
    uint dpi;
    Form dialog;
    static readonly string[] labels={"نمایش / پنهان","قفل / دنبال کردن","یک خط بالا","یک خط پایین","پنهان کردن فوری"};
    static readonly string[] combos={"Ctrl + Alt","Ctrl + Shift","Alt + Shift","Ctrl + Alt + Shift"};
    static readonly int[] mods={3,6,5,7};
    static readonly int[] codes=Enumerable.Range(65,26).Concat(Enumerable.Range(48,10)).Concat(Enumerable.Range(112,11)).Concat(new[]{38,40,37,39,27,32,33,34}).ToArray();
    static string KeyName(int k){return k>=48&&k<=57?((char)k).ToString():((Keys)k).ToString();}
    static string Name(int k){return combos[Array.IndexOf(mods,k>>8)]+" + "+KeyName(k&255);}
    public string Bind(int[] next){
        if(next.Distinct().Count()!=5)return "دو فرمان میان‌بر یکسان دارند. ترکیب دیگری انتخاب کنید.";
        var added=new List<int>();
        foreach(int k in next){
            if(ids.ContainsKey(k))continue;
            int id=++serial;
            if(!RegisterHotKey(receiver.Handle,id,(k>>8)|0x4000,k&255)){
                foreach(int a in added)Release(a);
                return Name(k)+"\nاین میان‌بر اشغال است یا ویندوز اجازهٔ ثبت آن را نمی‌دهد. ترکیب دیگری انتخاب کنید.";
            }
            ids.Add(k,id);added.Add(k);
        }
        foreach(int k in ids.Keys.Except(next).ToArray())Release(k);
        keys=next;
        return null;
    }
    void Release(int k){UnregisterHotKey(receiver.Handle,ids[k]);ids.Remove(k);}
    void Load(){
        if(!File.Exists(file))return;
        try{
            int[] v=File.ReadAllLines(file).Select(int.Parse).ToArray();
            if(v.Length!=8||v[0]<12||v[0]>200||v[1]<0||v[1]>85||
                v.Skip(3).Any(k=>!mods.Contains(k>>8)||!codes.Contains(k&255)))throw new FormatException();
            height=v[0];shade=v[1];edge=Color.FromArgb(v[2]|unchecked((int)0xff000000));keys=v.Skip(3).ToArray();
        }catch{MessageBox.Show("تنظیمات خوانده نشد. پیش‌فرض‌ها فعال شدند.",title);}
    }
    public Ruler(bool test){
        timer.Tick+=delegate{RefreshBand(false);};
        receiver.fire=id=>{for(int i=0;i<5;i++)if(ids.ContainsKey(keys[i])&&ids[keys[i]]==id){Command(i);break;}};
        if(test)return;
        Load();
        tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Command(0);};
        menu.RightToLeft=RightToLeft.Yes;
        for(int i=0;i<5;i++){int n=i;menu.Items.Add(labels[i],null,(s,e)=>Command(n));}
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("تنظیمات   Settings",null,(s,e)=>Settings(null));
        menu.Items.Add("خروج   Exit",null,(s,e)=>ExitThread());
        tray.Visible=true;
        string error=Bind(keys);
        Status();
        if(error!=null)Settings(error+"\nتا زمان ذخیره، از منوی کنار ساعت استفاده کنید.");
        else if(!File.Exists(file)){
            tray.ShowBalloonTip(3500,title,"Ctrl + Alt + R\nبرای نمایش نوار یا پنهان کردن آن",ToolTipIcon.Info);
        }
    }
    void Status(){
        if(!tray.Visible)return;
        tray.Text=active?(locked?"چشم‌یار • قفل":"چشم‌یار • دنبال کردن"):"چشم‌یار • خاموش";
        for(int i=0;i<5;i++){
            var item=(ToolStripMenuItem)menu.Items[i];
            item.ShortcutKeyDisplayString=ids.ContainsKey(keys[i])?Name(keys[i]):"";
            item.Checked=i==0?active:i==1&&locked;
            item.Enabled=i==0||active;
        }
    }
    public void Command(int i){
        if(i==0||i==4){
            active=i==0&&!active;locked=false;
            if(active){RefreshBand(true);timer.Enabled=active;}
            else{timer.Stop();foreach(var l in layers)l.Off();}
        }else if(active){
            if(i==1)locked=!locked;
            else{locked=true;y+=(i==2?-step:step);}
            timer.Interval=locked?400:16;
            RefreshBand(true);
        }
        if(!active)timer.Interval=16;
        Status();
    }
    public static Rectangle Layout(Rectangle r,int center,int h){
        h=Math.Min(h,r.Height);
        return new Rectangle(r.Left,Math.Max(r.Top,Math.Min(r.Bottom-h,center-h/2)),r.Width,h);
    }
    void RefreshBand(bool force){
        Point p;
        if(!active||!GetCursorPos(out p))return;
        Position(p,force);
    }
    internal void Position(Point p,bool force){
        IntPtr m=locked?monitor:MonitorFromPoint(p,2);
        Info info=new Info{size=Marshal.SizeOf(typeof(Info))};
        if(!GetMonitorInfo(m,ref info)||(locked&&device!=info.name)){Command(4);return;}
        Rectangle r=Rectangle.FromLTRB(info.l,info.t,info.r,info.b);
        uint d,dy;
        if(GetDpiForMonitor(m,0,out d,out dy)!=0)d=96;
        if(locked)y+=r.Top-bounds.Top;
        else y=p.Y;
        step=(int)Math.Round(height*d/96.0);
        var b=Layout(r,y,step);
        y=b.Y+b.Height/2;
        if(!force&&r==bounds&&b==band&&dpi==d&&monitor==m)return;
        monitor=m;device=info.name;bounds=r;band=b;dpi=d;
        int e=Math.Max(1,(int)Math.Round(d/96.0));
        layers[0].Place(new Rectangle(r.X,r.Y,r.Width,b.Top-r.Top),Color.FromArgb(6,19,23),shade);
        layers[1].Place(new Rectangle(r.X,b.Bottom,r.Width,r.Bottom-b.Bottom),Color.FromArgb(6,19,23),shade);
        layers[2].Place(new Rectangle(r.X,b.Top,r.Width,e),edge,92);
        layers[3].Place(new Rectangle(r.X,b.Bottom-e,r.Width,e),edge,92);
    }

    internal Form Dialog { get { return dialog; } }
    internal void Settings(string error){
        if(dialog!=null){dialog.Activate();return;}
        var f=dialog=new Form{Text=title,Font=new Font("Segoe UI",10),BackColor=Color.White,
            ForeColor=Color.FromArgb(23,54,60),FormBorderStyle=FormBorderStyle.FixedDialog,
            MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterScreen,
            ClientSize=new Size(790,478),Icon=tray.Icon??Icon.ExtractAssociatedIcon(Application.ExecutablePath)};
        f.SuspendLayout();
        var teal=Color.FromArgb(9,107,98);
        var dark=Color.FromArgb(9,55,61);
        var pale=Color.FromArgb(231,244,241);
        var mint=Color.FromArgb(117,231,202);
        var line=Color.FromArgb(223,233,233);
        Action<Control,int,int,int,int> add=(c,x,top,w,h)=>{c.SetBounds(x,top,w,h);f.Controls.Add(c);};
        Action<string,int,int,int,int,Color,Color,float> caption=(s,x,t,w,h,fg,bg,pt)=>{
            add(new Label{Text=s,BackColor=bg,ForeColor=fg,TextAlign=ContentAlignment.MiddleRight,
                Font=new Font("Segoe UI",pt,pt>11?FontStyle.Bold:FontStyle.Regular)},x,t,w,h);
        };
        var icon=new Icon(f.Icon,48,48);
        var brand=new PictureBox{Image=icon.ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom,BackColor=dark};
        icon.Dispose();
        add(brand,22,20,52,52);
        caption("چشم‌یار",83,12,221,39,Color.White,dark,18);
        caption("READING RULER",90,51,214,21,mint,dark,9);
        var sample=new PictureBox{BackColor=Color.FromArgb(255,250,238)};
        add(sample,24,94,280,144);
        var size=new NumericUpDown{Minimum=12,Maximum=200,Value=height,AccessibleName="Band height",BorderStyle=BorderStyle.FixedSingle};
        var dim=new NumericUpDown{Minimum=0,Maximum=85,Value=shade,AccessibleName="Dimming percent",BorderStyle=BorderStyle.FixedSingle};
        var color=new Button{BackColor=edge,FlatStyle=FlatStyle.Flat,AccessibleName="Custom edge color",Text="•••"};
        color.FlatAppearance.BorderColor=Color.White;
        color.FlatAppearance.BorderSize=2;
        Action update=delegate{
            color.ForeColor=color.BackColor.GetBrightness()>.55?Color.Black:Color.White;
            sample.Invalidate();
        };
        sample.Paint+=(sender,e)=>{
            var g=e.Graphics;
            float scale=sample.Width/280f;
            g.ScaleTransform(scale,scale);
            using(var font=new Font("Segoe UI",16,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var ink=new SolidBrush(dark))
            using(var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center}){
                string[] verse={"کنار پنجره نشستم","کتاب را آرام ورق زدم","نور روی کاغذ افتاد"};
                for(int i=0;i<3;i++)g.DrawString(verse[i],font,ink,new RectangleF(0,12+i*40,280,40),format);
            }
            float h=(float)size.Value; // Compress large heights so both edges stay visible.
            float pad=72-(h<=80?h:80+(h-80)*0.4f)/2;
            if(pad>0){
                using(var mask=new SolidBrush(Color.FromArgb((int)dim.Value*255/100,6,19,23))){
                    g.FillRectangle(mask,0,0,280,pad);
                    g.FillRectangle(mask,0,144-pad,280,pad);
                }
                using(var pen=new Pen(color.BackColor,1.5f)){
                    g.DrawLine(pen,0,pad,280,pad);g.DrawLine(pen,0,144-pad,280,144-pad);
                }
            }
        };
        size.ValueChanged+=delegate{update();};dim.ValueChanged+=delegate{update();};
        color.Click+=delegate{using(var cd=new ColorDialog{Color=color.BackColor,FullOpen=true})
            if(cd.ShowDialog(f)==DialogResult.OK){color.BackColor=cd.Color;update();}};
        caption("ارتفاع نوار",144,260,160,30,Color.White,dark,11);
        caption("تیرگی (درصد)",144,308,160,30,Color.White,dark,11);
        caption("رنگ لبه",213,359,91,30,Color.White,dark,11);
        add(size,24,263,94,29);add(dim,24,311,94,29);
        int left=24;
        foreach(var swatch in new[]{Color.FromArgb(25,177,155),Color.CornflowerBlue,Color.FromArgb(183,145,255),Color.FromArgb(250,183,73),Color.Salmon}){
            var chip=new Button{FlatStyle=FlatStyle.Flat,BackColor=swatch,AccessibleName=ColorTranslator.ToHtml(swatch)};
            chip.FlatAppearance.BorderSize=0;
            chip.Click+=(s,e)=>{color.BackColor=((Button)s).BackColor;update();};
            add(chip,left,363,24,24);left+=31;
        }
        add(color,180,359,34,32);update();
        caption("پیش‌نمایش با تغییر تنظیمات به‌روز می‌شود",17,415,287,30,mint,dark,9);
        f.Paint+=(sender,e)=>{using(var brush=new SolidBrush(dark))e.Graphics.FillRectangle(brush,0,0,f.ClientSize.Width*328/790,f.ClientSize.Height);};
        caption("میان‌برهای سراسری",358,22,400,39,dark,Color.White,16);
        caption("برای هر فرمان یک ترکیب جداگانه انتخاب کنید",349,63,409,26,Color.FromArgb(84,107,113),Color.White,10);
        var a=new ComboBox[5];var b=new ComboBox[5];
        for(int i=0;i<5;i++){
            int row=116+i*55;
            caption(labels[i],613,row-2,145,29,dark,Color.White,10.5f);
            a[i]=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=pale,ForeColor=dark,AccessibleName=labels[i]+" modifier"};
            b[i]=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=pale,ForeColor=dark,AccessibleName=labels[i]+" key"};
            a[i].Items.AddRange(combos);b[i].Items.AddRange(codes.Select(KeyName).ToArray());
            a[i].SelectedIndex=Array.IndexOf(mods,keys[i]>>8);b[i].SelectedIndex=Array.IndexOf(codes,keys[i]&255);
            add(a[i],356,row,146,29);add(b[i],519,row,94,29);
            add(new Label{BackColor=line},356,row+40,402,1);
        }
        var save=new Button{Text="ذخیره تغییرات",BackColor=teal,ForeColor=Color.White,FlatStyle=FlatStyle.Flat};
        var cancel=new Button{Text="انصراف",BackColor=pale,ForeColor=dark,FlatStyle=FlatStyle.Flat,DialogResult=DialogResult.Cancel};
        var reset=new Button{Text="پیش‌فرض‌ها",ForeColor=teal,FlatStyle=FlatStyle.Flat};
        save.FlatAppearance.BorderSize=cancel.FlatAppearance.BorderSize=reset.FlatAppearance.BorderSize=0;
        reset.Click+=delegate{
            size.Value=40;dim.Value=28;color.BackColor=Color.FromArgb(25,177,155);
            int[] defaults={82,76,38,40,27};
            for(int i=0;i<5;i++){a[i].SelectedIndex=0;b[i].SelectedIndex=Array.IndexOf(codes,defaults[i]);}
            update();
        };
        add(reset,348,410,108,40);add(cancel,519,410,92,40);add(save,621,410,137,40);
        f.AcceptButton=save;f.CancelButton=cancel;
        save.Click+=delegate{
            var next=Enumerable.Range(0,5).Select(i=>mods[a[i].SelectedIndex]*256+codes[b[i].SelectedIndex]).ToArray();
            string problem=Bind(next);
            if(problem!=null){MessageBox.Show(f,problem,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);return;}
            height=(int)size.Value;shade=(int)dim.Value;edge=color.BackColor;
            RefreshBand(true);Status();
            try{File.WriteAllLines(file,new[]{height,shade,edge.ToArgb()}.Concat(keys).Select(v=>v.ToString()).ToArray());}
            catch{MessageBox.Show(f,"تنظیمات فقط برای این اجرا اعمال شد. دسترسی نوشتن پوشه را بررسی کنید.",title);}
            f.Close();
        };
        f.FormClosed+=delegate{brand.Image.Dispose();dialog=null;};
        f.AutoScaleDimensions=new SizeF(96,96);f.AutoScaleMode=AutoScaleMode.Dpi;
        f.ResumeLayout(true);f.Show();f.Activate();
        if(error!=null)MessageBox.Show(f,error,title,MessageBoxButtons.OK,MessageBoxIcon.Warning);
    }
    protected override void Dispose(bool disposing){
        if(disposing){
            timer.Dispose();
            foreach(int k in ids.Keys.ToArray())Release(k);
            receiver.DestroyHandle();
            foreach(var l in layers)l.Dispose();
            tray.Visible=false;tray.Dispose();menu.Dispose();
            if(dialog!=null)dialog.Dispose();
        }
        base.Dispose(disposing);
    }
    [STAThread] static void Main(){
        bool first;
        using(var single=new System.Threading.Mutex(true,@"Local\CheshmYar.ReadingRuler.1",out first)){
            Application.EnableVisualStyles();
            if(!first){MessageBox.Show("چشم‌یار در کنار ساعت ویندوز فعال است.",title);return;}
            using(var app=new Ruler(false))Application.Run(app);
        }
    }
}



