using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Threading;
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
    [STAThread] static void Main(string[] args){
        if(args.Length==1 && args[0]=="--smoke"){
            Application.EnableVisualStyles();
            File.WriteAllText(path+"results.txt","");
            using(var preview=new Ruler(true)){
                Assert(Ruler.Layout(new Rectangle(-1920,-300,1920,1080),-320,60).Y==-300,"negative origin");
                Assert(Ruler.Layout(new Rectangle(0,0,1920,1080),1080,80).Bottom==1080,"bottom clamp");
                Assert(preview.Bind(new int[5])!=null,"duplicate rejection");
                preview.Settings(null);Pump();
                var f=preview.Dialog;
                int count=0;
                foreach(Control c in f.Controls){
                    if(c is NumericUpDown){((NumericUpDown)c).Value=12;count++;}
                    if(c is ComboBox)count++;
                }
                Assert(count==12,"settings controls");
                foreach(Control c in f.Controls)if(c.Text=="پیش‌فرض‌ها")((Button)c).PerformClick();
                foreach(Control c in f.Controls)if(c is NumericUpDown)
                    Assert(((NumericUpDown)c).Value==(((NumericUpDown)c).Maximum==200?40:28),"restore default");
                f.Close();
            }
            return;
        }
        if(args.Length==1 && args[0]=="--preview"){
            Application.EnableVisualStyles();
            using(var preview=new Ruler(true)){
                preview.Settings(null);Pump();
                var f=preview.Dialog;
                using(var bmp=new Bitmap(f.Width,f.Height)){
                    f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));
                    using(var client=bmp.Clone(new Rectangle(f.PointToScreen(Point.Empty).X-f.Left,f.PointToScreen(Point.Empty).Y-f.Top,f.ClientSize.Width,f.ClientSize.Height),bmp.PixelFormat))
                        client.Save(path+"../settings.png");
                }
                f.Close();
            }
            return;
        }
        File.WriteAllText(path+"results.txt","");
        Application.EnableVisualStyles();
        try{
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
        }catch(Exception e){File.AppendAllText(path+"results.txt",e.ToString());}
    }
}


