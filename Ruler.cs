using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
[assembly: AssemblyTitle("چشم‌یار | Reading Ruler")]
[assembly: AssemblyVersion("1.2.0.0")]

class PanelLayer : Form {
    bool showing;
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
        // SWP_NOSENDCHANGING keeps the native minimum size from expanding 1 px rules.
        const int noActivate=0x10, showWindow=0x40, noSendChanging=0x400;
        SetWindowPos(Handle,new IntPtr(-1),r.X,r.Y,r.Width,r.Height,noActivate|showWindow|noSendChanging);
        showing=true;
        Update();
    }
    public void Off(){if(showing){ShowWindow(Handle,0);showing=false;}}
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
    internal readonly PanelLayer[] layers=Enumerable.Range(0,4).Select(i=>new PanelLayer()).ToArray();
    readonly Timer timer=new Timer{Interval=16};
    readonly NotifyIcon tray=new NotifyIcon();
    readonly Font menuFont=new Font("Segoe UI",10);
    readonly ContextMenuStrip menu=new ContextMenuStrip();
    readonly string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"ReadingRuler.ini");
    readonly Dictionary<int,int> ids=new Dictionary<int,int>();
    int serial;
    internal ReadingOptions options=new ReadingOptions();
    public int[] keys {get {return options.Keys;}}
    readonly LayerSpec[] panes=new LayerSpec[4];
    readonly ToolStripMenuItem modeMenu=new ToolStripMenuItem("حالت مطالعه");
    bool stopping;
    readonly bool testMode;
    public bool active,locked;
    public Rectangle band;
    IntPtr monitor;
    string device;
    int y,step;
    Rectangle bounds;
    uint dpi;
    SettingsWindow dialog;
    internal static readonly string[] labels={"نمایش / پنهان","قفل / دنبال کردن","یک خط بالا","یک خط پایین","پنهان کردن فوری","حالت بعدی"};
    internal static readonly string[] combos={"Ctrl + Alt","Ctrl + Shift","Alt + Shift","Ctrl + Alt + Shift"};
    internal static readonly int[] mods={3,6,5,7};
    internal static readonly int[] codes=Enumerable.Range(65,26).Concat(Enumerable.Range(48,10)).Concat(Enumerable.Range(112,11)).Concat(new[]{38,40,37,39,27,32,33,34}).ToArray();
    internal static string KeyName(int k){return k>=48&&k<=57?((char)k).ToString():((Keys)k).ToString();}
    static string Name(int k){return combos[Array.IndexOf(mods,k>>8)]+" + "+KeyName(k&255);}
    internal static bool IsShortcut(int k){return mods.Contains(k>>8)&&codes.Contains(k&255);}
    public string Bind(int[] next){
        if(next.Length!=6||next.Distinct().Count()!=6)return "دو فرمان میان‌بر یکسان دارند. ترکیب دیگری انتخاب کنید.";
        var added=new List<int>();
        foreach(int k in next){
            if(k==0||ids.ContainsKey(k))continue;
            int id=++serial;
            if(!RegisterHotKey(receiver.Handle,id,(k>>8)|0x4000,k&255)){
                foreach(int a in added)Release(a);
                return Name(k)+"\nاین میان‌بر اشغال یا رزرو شده است. ترکیب دیگری انتخاب کن.";
            }
            ids.Add(k,id);added.Add(k);
        }
        foreach(int k in ids.Keys.Except(next).ToArray())Release(k);
        options.Keys=next;
        return null;
    }
    void Release(int k){UnregisterHotKey(receiver.Handle,ids[k]);ids.Remove(k);}
    void Load(){
        if(!File.Exists(file))return;
        try{
            options=ReadingOptions.Parse(File.ReadAllLines(file));
        }catch{MessageBox.Show("تنظیمات خوانده نشد. پیش‌فرض‌ها فعال شدند.",title);}
    }
    public Ruler(bool test){
        testMode=test;
        timer.Tick+=delegate{RefreshBand(false);};
        receiver.fire=id=>{for(int i=0;i<keys.Length;i++)if(ids.ContainsKey(keys[i])&&ids[keys[i]]==id){Command(i);break;}};
        if(test)return;
        Load();
        tray.Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        tray.ContextMenuStrip=menu;
        tray.MouseClick+=(s,e)=>{
            if(e.Button==MouseButtons.Left)Command(0);
            if(e.Button==MouseButtons.Middle)Command(5);
        };
        menu.RightToLeft=RightToLeft.Yes;
        menu.Font=menuFont;
        for(int i=0;i<keys.Length;i++){int n=i;menu.Items.Add(labels[i],null,(s,e)=>Command(n));}
        menu.Items.Add(new ToolStripSeparator());
        for(int i=0;i<ReadingOptions.Names.Length;i++){
            int index=i;
            modeMenu.DropDownItems.Add(ReadingOptions.Names[i],null,(sender,e)=>SelectMode((ReadingMode)index));
        }
        menu.Items.Add(modeMenu);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("تنظیمات   Settings",null,(s,e)=>Settings(null));
        menu.Items.Add("خروج   Exit",null,(s,e)=>ExitThread());
        tray.Visible=true;
        string error=Bind(keys);
        Status();
        if(error!=null)Settings(error);
        else if(!File.Exists(file)){
            tray.ShowBalloonTip(3500,title,"Ctrl + Alt + R\nبرای نمایش نوار یا پنهان کردن آن",ToolTipIcon.Info);
        }
    }
    void Persist(){
        if(testMode)return;
        try{File.WriteAllLines(file,options.Serialize());}
        catch(Exception ex) {
            if(!(ex is IOException || ex is UnauthorizedAccessException))throw;
            MessageBox.Show("تنظیمات فقط برای این اجرا اعمال شد. دسترسی نوشتن پوشه را بررسی کنید.",title);
        }
    }
    void SelectMode(ReadingMode mode){
        if(dialog!=null){dialog.SelectMode(mode);dialog.Activate();return;}
        options.Mode=mode;
        RefreshBand(true);
        Status();
        Persist();
    }
    void Status(){
        if(!tray.Visible)return;
        modeMenu.Text="حالت مطالعه  ·  "+ReadingOptions.Names[(int)options.Mode];
        for(int j=0;j<modeMenu.DropDownItems.Count;j++)
            ((ToolStripMenuItem)modeMenu.DropDownItems[j]).Checked=j==(int)options.Mode;
        tray.Text="چشم‌یار • "+ReadingOptions.Names[(int)options.Mode]+" • "+(active?(locked?"قفل":"دنبال کردن"):"خاموش");
        for(int i=0;i<keys.Length;i++){
            var item=(ToolStripMenuItem)menu.Items[i];
            item.ShortcutKeyDisplayString=ids.ContainsKey(keys[i])?Name(keys[i]):"";
            item.Checked=i==0?active:i==1&&locked;
            item.Enabled=i==0||active||i==5;
            if(i==5)item.Visible=keys[5]!=0;
        }
    }
    public void Command(int i){
        if(i==5){
            int mode=dialog!=null?(int)dialog.Draft.Mode:(int)options.Mode;
            SelectMode((ReadingMode)((mode+1)%ReadingOptions.Names.Length));
            return;
        }
        if(i==0||i==4){
            active=i==0&&!active;locked=false;
            if(active){RefreshBand(true);timer.Enabled=active&&dialog==null;}
            else{timer.Stop();foreach(var l in layers)l.Off();}
        }else if(active&&dialog==null){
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
        if(dialog!=null||!active||!GetCursorPos(out p))return;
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
        step=(int)Math.Round(options.Height*d/96.0);
        var b=Layout(r,y,step);
        y=b.Y+b.Height/2;
        if(!force&&r==bounds&&b==band&&dpi==d&&monitor==m)return;
        monitor=m;device=info.name;bounds=r;band=b;dpi=d;
        options.Arrange(panes,r,b,d/96.0);
        for(int n=0;n<panes.Length;n++)
            layers[n].Place(panes[n].Bounds,panes[n].Tint,panes[n].Alpha);
    }

    internal SettingsWindow Dialog { get { return dialog; } }
    internal void Settings(string error){
        if(dialog!=null){dialog.Activate();return;}
        // Suspend the mask, keeping a locked screen and its position for the return.
        timer.Stop();
        foreach(var layer in layers)layer.Off();
        dialog=new SettingsWindow(options.Copy(),SaveSettings,error);
        dialog.Closed+=delegate{
            dialog=null;
            if(stopping)return;
            RefreshBand(true);
            timer.Enabled=active;
            Status();
        };
        System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(dialog);
        dialog.Show();
        dialog.Activate();
    }
    string SaveSettings(ReadingOptions next){
        string problem=Bind(next.Keys);
        if(problem!=null)return problem;
        options=next;
        Persist();
        return null;
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!stopping){
            stopping=true;
            timer.Dispose();
            foreach(int k in ids.Keys.ToArray())Release(k);
            receiver.DestroyHandle();
            foreach(var l in layers)l.Dispose();
            tray.Visible=false;tray.Dispose();menu.Dispose();menuFont.Dispose();
            if(dialog!=null)dialog.Close();
        }
        base.Dispose(disposing);
    }
    [STAThread] static void Main(string[] args){
        bool first;
        using(var single=new System.Threading.Mutex(true,@"Local\CheshmYar.ReadingRuler.1",out first)){
            Application.EnableVisualStyles();
            if(!first){MessageBox.Show("چشم‌یار در کنار ساعت ویندوز فعال است.",title);return;}
            using(var app=new Ruler(false)){
                if(args.Contains("--settings"))app.Settings(null);
                Application.Run(app);
            }
        }
    }
}
