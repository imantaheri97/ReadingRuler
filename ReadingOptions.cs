using System;
using System.Drawing;
using System.Linq;

enum ReadingMode { Focus, Highlight, Underline, Curtain }

// Keep the first eight values in the order used by v1.0 and v1.1.
sealed class ReadingOptions {
    public static readonly string[] Names = { "تمرکز", "ماژیک", "زیرخط", "پرده" };
    public static readonly string[] Descriptions = {
        "بالا و پایین سطر تیره می‌شود تا متن وسط واضح بماند.",
        "فقط سطر فعلی با یک رنگ ملایم مشخص می‌شود.",
        "یک خط باریک زیر سطر می‌ماند و بقیهٔ صفحه تغییر نمی‌کند.",
        "فقط متن پایین سطر تیره می‌شود تا جلوتر از متن نخوانی."
    };
    public static readonly Color Shadow = Color.FromArgb(6,19,23);
    public int Height = 40;
    public int Shade = 28;
    public Color Color = Color.FromArgb(25,177,155);
    public ReadingMode Mode;
    public int Highlight = 24;
    public int Thickness = 3;
    public int Curtain = 55;
    public bool Dark;
    public int[] Keys = { 3*256+82, 3*256+76, 3*256+38, 3*256+40, 3*256+27, 0 };

    public int Intensity {
        get {
            switch(Mode){
                case ReadingMode.Highlight: return Highlight;
                case ReadingMode.Underline: return Thickness;
                case ReadingMode.Curtain: return Curtain;
                default: return Shade;
            }
        }
        set {
            switch(Mode){
                case ReadingMode.Highlight: Highlight=value; break;
                case ReadingMode.Underline: Thickness=value; break;
                case ReadingMode.Curtain: Curtain=value; break;
                default: Shade=value; break;
            }
        }
    }

    public ReadingOptions Copy(){
        var o=(ReadingOptions)MemberwiseClone();
        o.Keys=(int[])Keys.Clone();
        return o;
    }

    public string[] Serialize(){
        return new[]{ Height, Shade, Color.ToArgb() }.Concat(Keys.Take(5))
            .Concat(new[]{(int)Mode, Highlight, Thickness, Curtain, Dark?1:0, Keys[5]})
            .Select(v=>v.ToString(System.Globalization.CultureInfo.InvariantCulture)).ToArray();
    }

    public static ReadingOptions Parse(string[] lines){
        int[] v=lines.Select(s=>int.Parse(s,System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        if((v.Length!=8 && v.Length!=14) || v[0]<12 || v[0]>200 || v[1]<0 || v[1]>85 ||
           v.Skip(3).Take(5).Any(k=>!Ruler.IsShortcut(k))) throw new FormatException();
        var o=new ReadingOptions{Height=v[0],Shade=v[1],Color=Color.FromArgb(v[2]|unchecked((int)0xff000000))};
        Array.Copy(v,3,o.Keys,0,5);
        if(v.Length==14){
            if(v[8]<0 || v[8]>3 || v[9]<5 || v[9]>65 || v[10]<1 || v[10]>8 ||
               v[11]<0 || v[11]>85 || v[12]<0 || v[12]>1 || (v[13]!=0 && !Ruler.IsShortcut(v[13])))
                throw new FormatException();
            o.Mode=(ReadingMode)v[8]; o.Highlight=v[9]; o.Thickness=v[10];
            o.Curtain=v[11]; o.Dark=v[12]==1; o.Keys[5]=v[13];
        }
        return o;
    }

    // Shared by the actual Win32 panes and the preview. No bitmap or screen sampling.
    public void Arrange(LayerSpec[] layers,Rectangle screen,Rectangle band,double scale){
        int edge=Math.Max(1,(int)Math.Round(scale));
        int thickness=Math.Min(band.Height,Math.Max(1,(int)Math.Round(Thickness*scale)));
        Array.Clear(layers,0,layers.Length);
        if(Mode==ReadingMode.Highlight){
            layers[0]=new LayerSpec(band,Color,Highlight);
            return;
        }
        if(Mode==ReadingMode.Focus){
            layers[0]=new LayerSpec(new Rectangle(screen.X,screen.Top,screen.Width,band.Top-screen.Top),Shadow,Shade);
            layers[2]=new LayerSpec(new Rectangle(band.X,band.Top,band.Width,edge),Color,92);
        }
        if(Mode!=ReadingMode.Underline){
            layers[1]=new LayerSpec(new Rectangle(screen.X,band.Bottom,screen.Width,screen.Bottom-band.Bottom),Shadow,Intensity);
            thickness=edge;
        }
        layers[3]=new LayerSpec(new Rectangle(band.X,band.Bottom-thickness,band.Width,thickness),Color,96);
    }
}

struct LayerSpec {
    public readonly Rectangle Bounds;
    public readonly Color Tint;
    public readonly int Alpha;
    public LayerSpec(Rectangle rect,Color color,int alpha){Bounds=rect; Tint=color; Alpha=alpha;}
}
