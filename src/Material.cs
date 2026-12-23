using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;

namespace PulseIsland
{
    // One palette for drawn surfaces, XAML controls, and their live previews.
    internal static class Material
    {
        static Color ColorOf(uint argb)
        {
            return Color.FromArgb((byte)(argb>>24),(byte)(argb>>16),(byte)(argb>>8),(byte)argb);
        }
        static Brush Flat(uint argb)
        {
            var b=new SolidColorBrush(ColorOf(argb));
            b.Freeze();
            return b;
        }
        static LinearGradientBrush Shine(double x,double y,params uint[] colors)
        {
            var b=new LinearGradientBrush { StartPoint=new Point(0,0), EndPoint=new Point(x,y) };
            for (int i=0;i<colors.Length;i++)
                b.GradientStops.Add(new GradientStop(ColorOf(colors[i]),(double)i/(colors.Length-1)));
            b.Freeze();
            return b;
        }
        internal static readonly Brush Lens=Shine(.82,1,0xCC556881,0xDA26344A,0xE0141B2C,0xDC1E243D,0xC6434D6F);
        internal static readonly Brush OpaqueLens=Shine(.82,1,0xFF556881,0xFF26344A,0xFF141B2C,0xFF1E243D,0xFF434D6F);
        internal static readonly Brush Rim=Shine(.55,1,0xEDFFFFFF,0x607FD6FF,0x24B7D6FB,0x76CBBCFF,0xEBEDF7FF);
        internal static readonly Brush Subtle=Flat(0xFF434F67);
        internal static readonly Brush Pearl=Shine(.35,1,0xFFFFFFFF,0xFFE6FAFF,0xFFB7DFFF);
        internal static readonly Brush Rail=Flat(0x47DDEFFF);
        internal static readonly Brush Mist=Flat(0xFFD4DFF1);
        internal static readonly Brush Reflection=Shine(0,1,0x38FFFFFF,0x04FFFFFF,0x00FFFFFF,0x1C99DFFF);
        internal static readonly DropShadowEffect Shadow=MakeShadow();
        static DropShadowEffect MakeShadow()
        {
            var effect=new DropShadowEffect { BlurRadius=4, ShadowDepth=1, Opacity=.88, Direction=270 };
            effect.Freeze();
            return effect;
        }

        static readonly Brush Card=Shine(.19,1,0x42EFFBFF,0x1AA1C6F9,0x148CB4FF,0x18C1CFFF,0x2BCDE8FF);
        static readonly Brush Plate=Shine(.1,1,0x918ADCFF,0x685CAFFF,0x53459FF8,0x575F9BFA,0x8679B6FF);
        static readonly Brush Line=Shine(.53,1,0xBFFFFFFF,0x49C3EFFF,0x1DB7D8FF,0x32F9E5FF,0x85F1FCFF);
        static readonly Brush Field=Flat(0x570A1528);
        static readonly Brush Action=Shine(.62,1,0x5983EAFF,0x475186FA);
        static readonly Brush Base=Shine(.85,1,0xCA42597C,0xD91B2C47,0xDE101D34,0xE51A213D,0xD1413B60);

        static RadialGradientBrush Light(double x,double y,double width,double height,uint color)
        {
            return new RadialGradientBrush(ColorOf(color),ColorOf(color & 0x00FFFFFF)) {
                GradientOrigin=new Point(x,y), Center=new Point(x,y), RadiusX=width, RadiusY=height
            };
        }

        static DrawingBrush GlassPanel()
        {
            var surface=new DrawingGroup();
            var rect=new Rect(0,0,1,1);
            using (var dc=surface.Open())
            {
                dc.DrawRectangle(Base,null,rect);
                dc.DrawRectangle(Light(.94,.12,.58,.26,0x487479FF),null,rect);
                dc.DrawRectangle(Light(-.09,.57,.6,.34,0x383ABCE9),null,rect);
                dc.DrawRectangle(Light(.92,1,.75,.32,0x38EB78C3),null,rect);
                dc.DrawRectangle(Light(.16,0,.68,.20,0x2847D5FF),null,rect);
            }
            return new DrawingBrush(surface);
        }

        // A broad glint follows the pointer. The window stays transparent outside its rounded edge.
        static void Illuminate(object sender,System.Windows.Input.MouseEventArgs e)
        {
            var panel=(Border)sender;
            var lens=panel.Background as DrawingBrush;
            if (lens==null || panel.ActualWidth==0 || panel.ActualHeight==0) return;
            Point p=e.GetPosition(panel);
            double x=p.X/panel.ActualWidth, y=p.Y/panel.ActualHeight;
            var layers=(DrawingGroup)lens.Drawing;
            var glint=(RadialGradientBrush)((GeometryDrawing)layers.Children[4]).Brush;
            glint.Center=glint.GradientOrigin=new Point(x,y);
        }
        internal static void Apply(Border panel,bool glass,bool picker=false)
        {
            panel.MouseMove-=Illuminate;
            if (glass) panel.MouseMove+=Illuminate;
            panel.Background=glass ? GlassPanel() : Flat(picker ? 0xFF0D0E12 : 0xFF0F1015);
            panel.BorderBrush=glass ? Rim : Flat(picker ? 0xFF34353C : 0xFF35363F);
            var r=panel.Resources;
            r["SectionFill"]=glass ? Card : Flat(0xFF191B23);
            r["PanelEdge"]=glass ? Line : Brushes.Transparent;
            r["Inset"]=glass ? Field : Flat(0xFF1B1D25);
            r["Selection"]=glass ? Plate : Flat(0xFF30394F);
            r["Muted"]=glass ? Flat(0xFFCED9E8) : Flat(0xFFACB1C2);
            r["Active"]=glass ? Brushes.White : Flat(0xFFC8DCFF);
            r["ReadingColor"]=glass ? Flat(0xFFAEF2FF) : Flat(0xFFB4CEFF);
            r["Divider"]=glass ? Flat(0x34DCF3FF) : Flat(0xFF30323E);
            r["Control"]=glass ? Card : Flat(0xFF23252F);
            r["ActionFill"]=glass ? Action : Flat(0xFF283450);
            r["Primary"]=glass ? Shine(.65,1,0xFFEBFCFF,0xFF8EE6FF) : Flat(0xFFB4CDFF);
            r["ThumbFill"]=glass ? Pearl : Flat(0xFFF6F9FF);
            r["RailFill"]=glass ? Rail : Flat(0xFF373A46);
            r["Progress"]=glass ? Shine(1,0,0xFF78DFFE,0xFFC4FBFF) : Flat(0xFF96B9FF);
            r["Gleam"]=glass ? Reflection : Brushes.Transparent;
            r["SearchFill"]=glass ? Field : Flat(0xFF1B1D24);
            r["SearchEdge"]=glass ? Line : Flat(0xFF424D61);
            r["Hover"]=glass ? Card : Flat(0xFF252831);
        }
    }
}
