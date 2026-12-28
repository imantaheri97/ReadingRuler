using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
using System.Linq;
class Check:Form{
    static string path=AppDomain.CurrentDomain.BaseDirectory;
    static void Assert(bool ok,string msg){
        File.AppendAllText(path+"results.txt",(ok?"PASS ":"FAIL ")+msg+"\r\n");
        if(!ok)throw new Exception(msg);
    }
    protected override void OnPaint(PaintEventArgs e){
        var g=e.Graphics;
        g.Clear(Color.FromArgb(252,249,240));
        Action<string,int,int,int,Color> draw=(s,x,y,size,c)=>{
            using(var font=new Font(size==23?"Georgia":"Segoe UI",size,FontStyle.Regular,GraphicsUnit.Pixel))
            using(var brush=new SolidBrush(c))g.DrawString(s,font,brush,x,y);
        };
        Color ink=Color.FromArgb(30,47,55),green=Color.FromArgb(15,114,102);
        draw("FIELD NOTES     /     03                                          READING RULER     •     چشم‌یار",62,42,16,green);
        draw("A walk by the water",60,83,38,ink);
        string[] lines={"The path to the river begins just behind the old station.",
        "A narrow flight of steps leads down to a wooden bridge.",
        "From the middle of the bridge you can see the whole bend.",
        "Beyond the reeds, the water turns a deep shade of blue.",
        "A heron stands in the shallows, watching for a ripple.",
        "For a moment even the leaves above us are still."};
        for(int i=0;i<lines.Length;i++)draw(lines[i],62,159+i*42,23,ink);
        draw("04     /     Riverside journal",62,465,16,green);
    }
    static void Pump(){for(int i=0;i<12;i++){Application.DoEvents();Thread.Sleep(18);}}
    static void Press(System.Windows.Controls.Primitives.ButtonBase button){
        var peer=System.Windows.Automation.Peers.UIElementAutomationPeer.CreatePeerForElement(button);
        var provider=(System.Windows.Automation.Provider.IInvokeProvider)peer.GetPattern(System.Windows.Automation.Peers.PatternInterface.Invoke);
        provider.Invoke();
        Pump();
    }
    static void Snapshot(SettingsWindow f,string name){
        var source=f.Frame;
        source.UpdateLayout();
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)source.ActualWidth,(int)source.ActualHeight,96,96,System.Windows.Media.PixelFormats.Pbgra32);
        bitmap.Render(source);
        var enc=new System.Windows.Media.Imaging.PngBitmapEncoder();
        enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));
        using(var stream=File.Create(path+name))enc.Save(stream);
    }
    static void RenderSettings(){
        using(var preview=new Ruler(true)){
            preview.Settings(null);Pump();
            var f=preview.Dialog;
            Snapshot(f,"settings.png");
            for(int j=0;j<4;j++){
                f.SelectMode((ReadingMode)j);
                Snapshot(f,"mode"+j+".png");
            }
            Press(f.Theme);
            f.SelectMode(ReadingMode.Highlight);
            Snapshot(f,"night.png");
            f.KeysTab.IsChecked=true;Pump();
            Snapshot(f,"shortcuts.png");
            f.Close();
        }
    }
    class TestButton:System.Windows.Controls.Button {
        internal void Hold(bool pressed){IsPressed=pressed;}
    }
    static void CheckAnimation(SettingsWindow f){
        var b=new TestButton{Style=f.Save.Style,Width=80,Height=34,Content="OK"};
        f.Root.Children.Add(b);Pump();
        var face=(System.Windows.Controls.Grid)b.Template.FindName("Surface",b);
        b.Hold(true);Pump();
        Assert(face.RenderTransform.Value.M11<.99,"button compresses when pressed");
        b.Hold(false);Pump();
        Assert(Math.Abs(face.RenderTransform.Value.M11-1)<.001,"button returns after release");
        f.Root.Children.Remove(b);
    }
    static void Smoke(){
        var o=new ReadingOptions();
        var old=ReadingOptions.Parse(new[]{"50","75","-15093349","850","844","806","808","795"});
        Assert(old.Height==50 && old.Shade==75 && old.Mode==ReadingMode.Focus && old.Keys[5]==0,"legacy 1.1 preferences");
        old.Mode=ReadingMode.Curtain;old.Dark=true;old.Curtain=33;old.Highlight=35;old.Thickness=7;old.Keys[5]=3*256+75;
        var copy=ReadingOptions.Parse(old.Serialize());
        Assert(copy.Mode==ReadingMode.Curtain&&copy.Dark&&copy.Thickness==7&&copy.Curtain==33&&copy.Highlight==35&&copy.Keys[5]==843,"1.2 roundtrip");
        var bad=old.Serialize();bad[8]="4";
        try{ReadingOptions.Parse(bad);Assert(false,"reject invalid mode");}catch(FormatException){Assert(true,"reject invalid mode");}
        var screen=new Rectangle(-1920,-300,1920,1080);
        Assert(Ruler.Layout(screen,-320,60).Y==-300,"negative origin");
        Assert(Ruler.Layout(screen,1080,80).Bottom==screen.Bottom,"bottom clamp");
        var panes=new LayerSpec[4];
        foreach(double scale in new[]{1.0,1.25,1.5,2.0}){
            var band=Ruler.Layout(screen,100,(int)(o.Height*scale));
            o.Mode=ReadingMode.Focus;o.Arrange(panes,screen,band,scale);
            Assert(panes[0].Bounds.Bottom==band.Top&&panes[1].Bounds.Top==band.Bottom&&panes[0].Alpha==28&&panes[2].Alpha==92,"focus "+scale);
            o.Mode=ReadingMode.Highlight;o.Arrange(panes,screen,band,scale);
            Assert(panes[0].Bounds==band&&panes[0].Alpha==24&&panes[1].Alpha+panes[2].Alpha+panes[3].Alpha==0,"highlight "+scale);
            o.Mode=ReadingMode.Curtain;o.Arrange(panes,screen,band,scale);
            Assert(panes[0].Alpha==0&&panes[1].Bounds.Top==band.Bottom&&panes[1].Alpha==55&&panes[3].Bounds.Bottom==band.Bottom,"curtain "+scale);
            o.Mode=ReadingMode.Underline;o.Arrange(panes,screen,band,scale);
            Assert(panes[0].Alpha+panes[1].Alpha+panes[2].Alpha==0&&panes[3].Bounds.Height==(int)Math.Round(3*scale)&&panes[3].Bounds.Bottom==band.Bottom,"line "+scale);
        }
        using(var preview=new Ruler(true)){
            Assert(preview.Bind(new int[6])!=null,"duplicate rejection");
            preview.Settings(null);Pump();
            var f=preview.Dialog;
            Assert(f.ModeList.Children.Count==4&&f.Palette.Children.Count==8&&f.Shortcuts.Children.Count==6,"settings controls");
            CheckAnimation(f);
            Assert(f.FontFamily.GetTypefaces().Any(t=>{System.Windows.Media.GlyphTypeface g;return t.TryGetGlyphTypeface(out g)&&g.FontUri.ToString().ToLower().Contains("vazirmatn");}),"packaged Persian font");
            f.HeightSlider.Value=59;f.StrengthSlider.Value=71;
            ((System.Windows.Controls.RadioButton)f.ModeList.Children[2]).IsChecked=true;
            f.StrengthSlider.Value=38;
            Assert(f.Draft.Mode==ReadingMode.Highlight&&f.Draft.Height==59&&f.Draft.Highlight==38&&f.Draft.Shade==71,"independent mode strengths");
            Press(f.More);Assert(f.Draft.Highlight==39,"fine step");
            Press((System.Windows.Controls.Button)f.Palette.Children[1]);
            Assert(f.Draft.Color.ToArgb()!=o.Color.ToArgb(),"palette");
            Press(f.Theme);Assert(f.Draft.Dark,"dark theme");
            Press(f.Defaults);
            Assert(f.Draft.Height==40&&f.Draft.Shade==28&&f.Draft.Mode==ReadingMode.Focus&&!f.Draft.Dark&&f.Draft.Highlight==24,"restore defaults");
            f.SelectMode(ReadingMode.Underline);
            Press(f.Cancel);
            Assert(preview.Dialog==null&&preview.options.Mode==ReadingMode.Focus,"cancel discarded edits");
            preview.Settings(null);Pump();preview.Dialog.Close();
            Assert(preview.Dialog==null,"dialog reopens");
        }
        ReadingOptions accepted=null;
        var live=new SettingsWindow(o.Copy(),delegate(ReadingOptions updated){accepted=updated;return null;},null);
        live.Show(); Pump();
        live.SelectMode(ReadingMode.Curtain);live.StrengthSlider.Value=66;
        live.KeysTab.IsChecked=true;Pump();
        var last=(System.Windows.Controls.Grid)live.Shortcuts.Children[5];
        var mods=(System.Windows.Controls.ComboBox)last.Children[0];
        var key=(System.Windows.Controls.ComboBox)last.Children[1];
        Assert(!mods.IsEnabled,"cycling key is opt-in");
        key.SelectedIndex=Array.IndexOf(Ruler.codes,75);
        Assert(mods.IsEnabled,"modifier enabled");
        Press(live.Save);
        Assert(accepted!=null&&accepted.Curtain==66&&accepted.Mode==ReadingMode.Curtain&&accepted.Keys[5]==843&&!live.IsVisible,"save edited values");
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr WindowFromPoint(Point p);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool IsWindowVisible(IntPtr hwnd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool GetWindowRect(IntPtr hwnd, out NativeRect r);
    struct NativeRect { public int left,top,right,bottom; }
    static bool IsPaneVisible(PanelLayer pane){return pane.IsHandleCreated&&IsWindowVisible(pane.Handle);}

    // Keep an ordinary form immediately below the nonactivating overlay.
    // This test checks hit testing without recording a user's desktop or injecting input.
    static void CheckPanes(){
        using(var paper=new Form{Text="Reading Ruler · Overlay test",BackColor=Color.White,
                StartPosition=FormStartPosition.CenterScreen,ClientSize=new Size(500,340),TopMost=true})
        using(var app=new Ruler(true)){
            paper.Show();paper.Activate();Pump();
            var target=paper.PointToScreen(new Point(250,170));
            Assert(WindowFromPoint(target)==paper.Handle,"test window ready");
            app.Command(0);
            app.Position(target,true);
            app.Command(1);
            var original=app.band;
            for(int i=0;i<4;i++){
                Pump();
                Assert(app.active&&app.locked&&app.band==original&&(int)app.options.Mode==i,"locked "+i);
                Assert(app.layers.Count(IsPaneVisible)==new[]{4,1,1,2}[i],"visible windows "+i);
                var specs=new LayerSpec[4];
                var display=Screen.FromPoint(target).Bounds;
                app.options.Arrange(specs,display,original,(double)original.Height/app.options.Height);
                for(int n=0;n<4;n++){
                    if(!IsPaneVisible(app.layers[n]))continue;
                    var actual=app.layers[n];
                    var want=specs[n];
                    NativeRect rect;
                    if(!GetWindowRect(actual.Handle,out rect))throw new Exception("No pane bounds");
                    var bounds=Rectangle.FromLTRB(rect.left,rect.top,rect.right,rect.bottom);
                    Assert(bounds==want.Bounds&&actual.BackColor==want.Tint&&Math.Abs(actual.Opacity*100-want.Alpha)<1,"pane "+i+"."+n+" "+bounds+" expected "+want.Bounds);
                }
                Assert(paper.ContainsFocus,"focus "+i);
                foreach(int y in new[]{original.Top-20,original.Top,target.Y,original.Bottom-1,original.Bottom+20})
                    Assert(WindowFromPoint(new Point(target.X,y))==paper.Handle,"hit test "+i+" at "+y);
                app.Command(5);
            }
            Assert(app.options.Mode==ReadingMode.Focus,"mode wrap");
            app.Command(3);Assert(app.band.Top==original.Bottom,"step while locked");
            app.Command(2);Assert(app.band==original,"return while locked");
            app.Settings(null);Pump();
            Assert(!app.layers.Any(IsPaneVisible),"mask suspended during settings");
            app.Dialog.SelectMode(ReadingMode.Highlight);
            Press(app.Dialog.Cancel);
            Assert(app.active&&app.locked&&app.band==original&&app.options.Mode==ReadingMode.Focus,"resume after cancel");
            app.Command(4);Assert(!app.active&&!app.locked&&!app.layers.Any(IsPaneVisible),"emergency hide");
        }
    }

    [STAThread] static int Main(string[] args){
        Application.EnableVisualStyles();
        File.WriteAllText(path+"results.txt","");
        try{
            if(args.Length>0){
                foreach(string arg in args){
                    if(arg=="--preview")RenderSettings();
                    else if(arg=="--smoke")Smoke();
                    else if(arg=="--overlay")CheckPanes();
                    else throw new ArgumentException(arg);
                }
                return 0;
            }
            using(var f=new Check{ClientSize=new Size(820,540),StartPosition=FormStartPosition.CenterScreen,Text="Reading sample",TopMost=true,FormBorderStyle=FormBorderStyle.FixedSingle})
            using(var app=new Ruler(true)){
                f.Show();f.Activate();Pump();
                var r=f.RectangleToScreen(f.ClientRectangle);
                File.AppendAllText(path+"results.txt","Screens "+Screen.AllScreens.Length+" "+Screen.PrimaryScreen.Bounds+" sample "+r+"\r\n");
                Assert(Ruler.Layout(new Rectangle(-1920,-300,1920,1080),-320,60).Y==-300&&Ruler.Layout(new Rectangle(-1920,-300,1920,1080),800,80).Bottom==780,"synthetic bounds");
                Assert(Ruler.RegisterHotKey(f.Handle,99,3,76),"reserve Ctrl Alt L");
                Assert(app.Bind(app.keys)!=null,"detect conflict");
                Ruler.UnregisterHotKey(f.Handle,99);
                Assert(app.Bind(app.keys)==null,"retry after release");
                app.Command(0);app.Position(new Point(r.X+300,r.Y+299),true);app.Command(1);Pump();
                Assert(app.active&&app.locked&&f.ContainsFocus,"show lock focus");
                using(var bmp=new Bitmap(r.Width,r.Height)){
                    using(var g=Graphics.FromImage(bmp))g.CopyFromScreen(r.Location,Point.Empty,r.Size);
                    bmp.Save(path+"../demo.png");
                }
                var before=app.band;
                app.Command(2);Assert(app.band.Top<=before.Top,"up");
                app.Command(3);Assert(app.band.Top>=before.Top,"down");
                app.Command(4);Assert(!app.active,"hide");
                app.Command(0);app.Command(0);Assert(!app.active,"toggle");
            }
            using(var run=new Ruler(false))
            using(var status=new Form{Text="Ruler test",Width=380,Height=110}){
                var exit=new Button{Text="Exit",Dock=DockStyle.Fill};
                exit.Click+=delegate{run.ExitThread();};
                status.Controls.Add(exit);
                var timer=new System.Windows.Forms.Timer{Interval=250};
                timer.Tick+=delegate{status.Text="Ruler test "+run.active+" "+run.locked+" "+run.band.Y;};
                timer.Start();status.Show();Application.Run(run);timer.Dispose();
            }
            Assert(Ruler.RegisterHotKey(IntPtr.Zero,77,3,82),"released after exit");
            Ruler.UnregisterHotKey(IntPtr.Zero,77);
            return 0;
        }catch(Exception e){File.AppendAllText(path+"results.txt",e.ToString());Console.Error.WriteLine(e);return 1;}
    }
}
