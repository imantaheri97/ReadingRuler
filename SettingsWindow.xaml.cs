using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Interop;
using Forms = System.Windows.Forms;
using Ink = System.Drawing.Color;
using RectI = System.Drawing.Rectangle;

internal partial class SettingsWindow : Window {
    internal ReadingOptions Draft { get; private set; }
    readonly Func<ReadingOptions,string> apply;
    readonly LakeScene scene=new LakeScene();
    readonly RadioButton[] cards=new RadioButton[4];
    readonly ComboBox[] modifiers=new ComboBox[6], letters=new ComboBox[6];
    readonly LayerSpec[] panes=new LayerSpec[4];
    readonly Rectangle[] overlays=new Rectangle[4];
    readonly Ink[] swatches={
        Ink.FromArgb(25,177,155), Ink.FromArgb(64,148,243), Ink.FromArgb(136,105,234),
        Ink.FromArgb(223,91,157), Ink.FromArgb(242,108,89), Ink.FromArgb(245,174,45),
        Ink.FromArgb(123,181,70)
    };
    readonly string[] colorNames={"فیروزه‌ای","آبی","بنفش","صورتی","مرجانی","کهربایی","سبز"};
    readonly string[] strengths={"تیرگی اطراف","شدت رنگ","ضخامت خط","تیرگی پرده"};
    readonly string[] colorLabels={"رنگ لبه","رنگ ماژیک","رنگ خط","رنگ لبه"};
    readonly string[] brushNames={"Paper","Canvas","Soft","Rule","Ink","Sub","Accent","Mint","Track","Page","Print","Primary","PrimaryInk"};
    readonly string[] night={"#172831","#101D24","#0F1D24","#324751","#ECF7F9","#B0C7CC","#6CE2C5","#16443F","#3E5760","#20313B","#E2F2F1","#67DFC3","#0D3534"};
    readonly Brush[] day;
    const string KeyGuide="برای تغییر حالت هنگام مطالعه، یک میان‌بر دلخواه برای «حالت بعدی» انتخاب کن.";
    bool syncing;
    double pointer=-1;

    public SettingsWindow(ReadingOptions draft,Func<ReadingOptions,string> save,string error){
        Draft=draft;
        apply=save;
        InitializeComponent();
        SourceInitialized+=delegate{
            if(Environment.OSVersion.Version.Major>=6){
                int round=2;
                DwmSetWindowAttribute(new WindowInteropHelper(this).Handle,33,ref round,4);
            }
        };
        day=brushNames.Select(n=>(Brush)Resources[n]).ToArray();
        scene.InitializeComponent();
        Art.Content=scene;
        // Allow smaller desktops to fit the complete interface.
        var area=SystemParameters.WorkArea;
        double scale=Math.Min(1,Math.Min((area.Width-16)/Width,(area.Height-16)/Height));
        if(scale>0 && scale<1){
            Width=Math.Ceiling(Width*scale);Height=Math.Ceiling(Height*scale);
            Root.LayoutTransform=new ScaleTransform(scale,scale);
        }
        for(int i=0;i<overlays.Length;i++){
            overlays[i]=new Rectangle();
            Mask.Children.Add(overlays[i]);
        }
        Reading.SizeChanged+=delegate{RenderPreview();};
        Reading.MouseMove+=(s,e)=>{pointer=e.GetPosition(Reading).Y;RenderPreview();};
        Reading.MouseLeave+=delegate{pointer=-1;RenderPreview();};
        Theme.Click+=delegate{Draft.Dark=!Draft.Dark;ApplyTheme();};
        Cancel.Click+=delegate{Close();};
        ExitButton.Click+=delegate{Close();};
        Save.Click+=delegate{SaveDraft();};
        Defaults.Click+=delegate{Draft=new ReadingOptions();RefreshAll();};
        LooksTab.Checked+=delegate{ShowPage(false);};
        KeysTab.Checked+=delegate{ShowPage(true);};
        HeightSlider.ValueChanged+=delegate{if(!syncing){Draft.Height=(int)HeightSlider.Value;UpdateNumbers();}};
        StrengthSlider.ValueChanged+=delegate{if(!syncing){Draft.Intensity=(int)StrengthSlider.Value;UpdateNumbers();}};
        Shorter.Click+=delegate{HeightSlider.Value--;};
        Taller.Click+=delegate{HeightSlider.Value++;};
        Less.Click+=delegate{StrengthSlider.Value--;};
        More.Click+=delegate{StrengthSlider.Value++;};
        foreach(var slider in new[]{HeightSlider,StrengthSlider})
            slider.PreviewMouseWheel+=(s,e)=>{((Slider)s).Value+=Math.Sign(e.Delta);e.Handled=true;};
        for(int i=3;i>=0;i--)AddMode(i);
        AddPalette();
        for(int i=0;i<letters.Length;i++)AddShortcut(i);
        RefreshAll();
        if(error!=null)ShowProblem(error);
    }

    // Older versions of Windows ignore the Windows 11 corner preference.
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int bytes);

    void DragHeader(object sender,MouseButtonEventArgs e){
        if(e.ButtonState==MouseButtonState.Pressed)DragMove();
    }

    void ShowPage(bool keyboard){
        Views.Visibility=keyboard?Visibility.Collapsed:Visibility.Visible;
        KeyboardPage.Visibility=keyboard?Visibility.Visible:Visibility.Collapsed;
        var page=keyboard?KeyboardPage:Views;
        if(SystemParameters.ClientAreaAnimation)
            page.BeginAnimation(OpacityProperty,new DoubleAnimation(.4,1,TimeSpan.FromMilliseconds(145)));
    }

    void ApplyTheme(){
        for(int i=0;i<brushNames.Length;i++)
            Resources[brushNames[i]]=Draft.Dark?BrushOf(night[i]):day[i];
        Theme.ToolTip=Draft.Dark?"پوستهٔ روشن":"پوستهٔ تیره";
        ThemeIcon.Data=Geometry.Parse(Draft.Dark?
            "M10 5 a5 5 0 1 1 0 10 a5 5 0 1 1 0 -10 M10 0 V2 M10 18 V20 M0 10 H2 M18 10 H20 M3 3 L4 4 M16 16 L17 17 M3 17 L4 16 M16 4 L17 3":
            "M8 1 A9 9 0 1 0 19 12 A9 9 0 0 1 8 1Z");
        scene.NightSky.Visibility=scene.Dusk.Visibility=Draft.Dark?Visibility.Visible:Visibility.Hidden;
    }

    static Brush BrushOf(string value){return (Brush)new BrushConverter().ConvertFromString(value);}
    static Brush BrushOf(Ink c){return new SolidColorBrush(Color.FromRgb(c.R,c.G,c.B));}
    static string Number(int n){return new string(n.ToString().Select(c=>(char)('۰'+c-'0')).ToArray());}

    void AddMode(int index){
        var label=ReadingOptions.Names[index];
        var card=cards[index]=new RadioButton{GroupName="Modes",Style=(Style)FindResource("ModeCard"),
            ToolTip=ReadingOptions.Descriptions[index],TabIndex=10+index};
        System.Windows.Automation.AutomationProperties.SetName(card,label);
        var content=new StackPanel();
        var drawing=new Canvas{Width=48,Height=32,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,0,0,6)};
        Action<int,int,int,int,string,double> mark=(x,y,w,h,key,opacity)=>{
            var bar=new Rectangle{Width=w,Height=h,RadiusX=Math.Min(3,h/2.0),RadiusY=Math.Min(3,h/2.0),Opacity=opacity};
            bar.SetResourceReference(Shape.FillProperty,key);
            Canvas.SetLeft(bar,x);Canvas.SetTop(bar,y);drawing.Children.Add(bar);
        };
        if(index==0)mark(0,0,48,9,"Sub",.2);
        if(index==0 || index==3)mark(0,23,48,9,"Sub",index==3?.45:.2);
        if(index==1)mark(0,10,48,12,"Accent",.4);
        if(index==0)mark(0,9,48,2,"Accent",1);
        if(index!=1)mark(0,21,48,index==2?3:2,"Accent",1);
        mark(6,4,36,2,"Sub",.65);
        mark(6,15,36,2,"Ink",.9);
        mark(15,26,27,2,"Sub",.65);
        content.Children.Add(drawing);
        content.Children.Add(new TextBlock{Text=label,TextAlignment=TextAlignment.Center,FlowDirection=FlowDirection.RightToLeft});
        var face=new Grid();
        face.Children.Add(content);
        var badge=new Grid{Width=15,Height=15,HorizontalAlignment=HorizontalAlignment.Right,
            VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,-5,-19,0)};
        var circle=new Ellipse();
        circle.SetResourceReference(Shape.FillProperty,"Accent");
        var tick=new Path{Data=Geometry.Parse("M0 3 L2.5 5.5 7 0.5"),StrokeThickness=1.6,
            HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,StrokeLineJoin=PenLineJoin.Round};
        tick.SetResourceReference(Shape.StrokeProperty,"Paper");
        badge.Children.Add(circle);badge.Children.Add(tick);
        badge.SetBinding(VisibilityProperty,new System.Windows.Data.Binding("IsChecked"){
            Source=card,Converter=new BooleanToVisibilityConverter()});
        face.Children.Add(badge);
        card.Content=face;
        card.Checked+=delegate{if(!syncing)SelectMode((ReadingMode)index);};
        ModeList.Children.Add(card);
    }

    sealed class WindowOwner : Forms.IWin32Window {
        public IntPtr Handle {get;private set;}
        public WindowOwner(Window window){Handle=new WindowInteropHelper(window).Handle;}
    }

    void AddPalette(){
        // The last button opens the Windows color picker. All swatches share the keyboard focus behavior.
        for(int i=swatches.Length;i>=0;i--){
            int index=i;
            bool custom=index==swatches.Length;
            var button=new Button{Width=38,Height=40,Style=(Style)FindResource("Action"),
                ToolTip=custom?"رنگ دلخواه":colorNames[i],TabIndex=30+i};
            System.Windows.Automation.AutomationProperties.SetName(button,button.ToolTip.ToString());
            var grid=new Grid{Width=36,Height=36};
            var ring=new Ellipse{Width=34,Height=34,StrokeThickness=1.7};
            ring.SetResourceReference(Shape.StrokeProperty,"Ink");
            grid.Children.Add(ring);
            var disc=new Ellipse{Width=26,Height=26};
            if(custom){
                var rainbow=new LinearGradientBrush{StartPoint=new Point(0,.8),EndPoint=new Point(1,.2)};
                rainbow.GradientStops.Add(new GradientStop(Colors.DeepSkyBlue,0));
                rainbow.GradientStops.Add(new GradientStop(Colors.MediumPurple,.35));
                rainbow.GradientStops.Add(new GradientStop(Colors.HotPink,.62));
                rainbow.GradientStops.Add(new GradientStop(Colors.Orange,1));
                disc.Fill=rainbow;
            }else disc.Fill=BrushOf(swatches[i]);
            grid.Children.Add(disc);
            var glyph=new Path{Data=Geometry.Parse(custom?"M0 6 H12 M6 0 V12":"M0 5 L4 9 12 0"),
                HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Stroke=Brushes.White,
                StrokeThickness=2.2,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,StrokeLineJoin=PenLineJoin.Round};
            grid.Children.Add(glyph);
            button.Content=grid;
            button.Click+=delegate{
                if(custom){
                    using(var picker=new Forms.ColorDialog{Color=Draft.Color,FullOpen=true}){
                        if(picker.ShowDialog(new WindowOwner(this))!=Forms.DialogResult.OK)return;
                        Draft.Color=picker.Color;
                    }
                }else Draft.Color=swatches[index];
                UpdatePalette();RenderPreview();
            };
            Palette.Children.Add(button);
        }
    }

    void UpdatePalette(){
        int selected=Array.FindIndex(swatches,c=>c.ToArgb()==Draft.Color.ToArgb());
        for(int j=0;j<Palette.Children.Count;j++){
            var button=(Button)Palette.Children[j];
            var elements=((Grid)button.Content).Children;
            bool custom=j==0;
            bool match=custom?selected<0:swatches.Length-j==selected;
            elements[0].Visibility=match?Visibility.Visible:Visibility.Hidden;
            elements[2].Visibility=match||custom?Visibility.Visible:Visibility.Hidden;
            if(custom){
                var disc=(Ellipse)elements[1];
                if(disc.Tag==null)disc.Tag=disc.Fill;
                disc.Fill=match?BrushOf(Draft.Color):(Brush)disc.Tag;
            }
            ((Path)elements[2]).Stroke=match&&Draft.Color.GetBrightness()>.67?Brushes.Black:Brushes.White;
            System.Windows.Automation.AutomationProperties.SetHelpText(button,match?"انتخاب شده":"");
        }
    }

    void AddShortcut(int j){
        var row=new Grid();
        var mod=modifiers[j]=new ComboBox{Width=160,HorizontalAlignment=HorizontalAlignment.Left,ItemsSource=Ruler.combos};
        var key=letters[j]=new ComboBox{Width=107,HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(171,0,0,0)};
        foreach(var code in Ruler.codes)key.Items.Add(Ruler.KeyName(code));
        if(j==5)key.Items.Add("Off");
        var label=new TextBlock{Text=Ruler.labels[j],Style=(Style)FindResource("Label"),FontSize=14,HorizontalAlignment=HorizontalAlignment.Right};
        System.Windows.Automation.AutomationProperties.SetName(mod,Ruler.labels[j]+"، کلیدهای کمکی");
        System.Windows.Automation.AutomationProperties.SetName(key,Ruler.labels[j]+"، کلید");
        row.Children.Add(mod);row.Children.Add(key);row.Children.Add(label);
        Shortcuts.Children.Add(row);
        key.SelectionChanged+=delegate{
            mod.IsEnabled=key.SelectedIndex!=Ruler.codes.Length;
            if(!syncing)ClearProblem();
        };
        mod.SelectionChanged+=delegate{if(!syncing)ClearProblem();};
    }

    internal void SelectMode(ReadingMode mode){
        syncing=true;
        Draft.Mode=mode;
        cards[(int)mode].IsChecked=true;
        Hint.Text=ReadingOptions.Descriptions[(int)mode];
        ColorLabel.Text=colorLabels[(int)mode];
        StrengthLabel.Text=strengths[(int)mode];
        StrengthSlider.Minimum=mode==ReadingMode.Highlight?5:mode==ReadingMode.Underline?1:0;
        StrengthSlider.Maximum=mode==ReadingMode.Highlight?65:mode==ReadingMode.Underline?8:85;
        StrengthSlider.Value=Draft.Intensity;
        syncing=false;
        UpdateNumbers();
    }

    void RefreshAll(){
        syncing=true;
        HeightSlider.Value=Draft.Height;
        for(int i=0;i<Draft.Keys.Length;i++){
            int shortcut=Draft.Keys[i];
            modifiers[i].SelectedIndex=shortcut==0?0:Array.IndexOf(Ruler.mods,shortcut>>8);
            letters[i].SelectedIndex=shortcut==0?Ruler.codes.Length:Array.IndexOf(Ruler.codes,shortcut&255);
        }
        ClearProblem();
        ApplyTheme();
        UpdatePalette();
        SelectMode(Draft.Mode);
    }

    void UpdateNumbers(){
        HeightValue.Text=Number(Draft.Height);
        StrengthValue.Text=Number(Draft.Intensity)+(Draft.Mode==ReadingMode.Underline?"":"٪");
        HeightSlider.ToolTip=HeightValue.Text;
        StrengthSlider.ToolTip=StrengthValue.Text;
        Shorter.IsEnabled=HeightSlider.Value>HeightSlider.Minimum;
        Taller.IsEnabled=HeightSlider.Value<HeightSlider.Maximum;
        Less.IsEnabled=StrengthSlider.Value>StrengthSlider.Minimum;
        More.IsEnabled=StrengthSlider.Value<StrengthSlider.Maximum;
        RenderPreview();
    }

    void RenderPreview(){
        int w=(int)Reading.ActualWidth,h=(int)Reading.ActualHeight;
        if(w<=0||h<=0)return;
        var screen=new RectI(0,0,w,h);
        var band=Ruler.Layout(screen,pointer<0?h/2:(int)pointer,Draft.Height);
        Draft.Arrange(panes,screen,band,1);
        for(int i=0;i<panes.Length;i++){
            var p=panes[i];
            var layer=overlays[i];
            Canvas.SetTop(layer,p.Bounds.Y);layer.Width=p.Bounds.Width;layer.Height=p.Bounds.Height;
            layer.Opacity=p.Alpha/100.0;
            layer.Fill=BrushOf(p.Tint);
        }
    }

    void ShowProblem(string text){
        KeysTab.IsChecked=true;
        KeyHint.Foreground=BrushOf(Draft.Dark?"#FFB399":"#AC352C");
        KeyHint.Text=text;
    }
    void ClearProblem(){
        KeyHint.Text=KeyGuide;
        KeyHint.SetResourceReference(TextBlock.ForegroundProperty,"Sub");
    }
    void SaveDraft(){
        for(int i=0;i<letters.Length;i++){
            int selected=letters[i].SelectedIndex;
            Draft.Keys[i]=selected==Ruler.codes.Length?0:Ruler.mods[modifiers[i].SelectedIndex]*256+Ruler.codes[selected];
        }
        string problem=apply(Draft);
        if(problem!=null){ShowProblem(problem);return;}
        Close();
    }
}
