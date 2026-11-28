using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace DeskCat {
    // A separate, click-through surface allows the cats to cross the desktop
    // without moving the keyboard or capturing input in other applications.
    public class SwitchWindow : Window {
        readonly Stopwatch clock = new Stopwatch();
        readonly DispatcherTimer timer = new DispatcherTimer();
        readonly SwitchScene scene;
        readonly SwitchAudio audio;
        public bool SoundEnabled { set { audio.Enabled = value; } }
        public SwitchWindow(int oldBreed,int newBreed,Point anchor,Matrix fromDevice,bool soundEnabled) {
            audio = new SwitchAudio(soundEnabled);
            Title="猫咪交接动画";
            WindowStyle=WindowStyle.None; ResizeMode=ResizeMode.NoResize;
            AllowsTransparency=true; Background=Brushes.Transparent;
            ShowInTaskbar=false; ShowActivated=false; Topmost=true;
            // Work area belongs to the monitor containing the resident cat.
            var monitor=Native.MonitorFromPoint(new Native.POINT { X=(int)(anchor.X/fromDevice.M11),Y=(int)(anchor.Y/fromDevice.M22) },2);
            var info=new Native.MONITORINFO(); info.cbSize=System.Runtime.InteropServices.Marshal.SizeOf(info);
            if(!Native.GetMonitorInfo(monitor,ref info)) throw new InvalidOperationException("无法获取显示器区域");
            Point tl=fromDevice.Transform(new Point(info.rcWork.Left,info.rcWork.Top));
            Point br=fromDevice.Transform(new Point(info.rcWork.Right,info.rcWork.Bottom));
            Left=tl.X; Top=tl.Y; Width=br.X-tl.X; Height=br.Y-tl.Y;
            // Include the entire cat when the pet has been dragged close to a boundary.
            double direction=anchor.X-Left < Left+Width-anchor.X ? -1 : 1;
            Point local=new Point(anchor.X-Left,anchor.Y-Top);
            scene=new SwitchScene(oldBreed,newBreed,local,Width,Height,direction);
            Content=scene;
            SourceInitialized+=delegate {
                IntPtr handle=new WindowInteropHelper(this).Handle;
                Native.SetWindowLong(handle,-20,Native.GetWindowLong(handle,-20)|0x08000000|0x20|0x80);
            };
            timer.Interval=TimeSpan.FromMilliseconds(16);
            timer.Tick+=delegate {
                scene.Elapsed=clock.Elapsed.TotalSeconds;
                audio.Update(scene.Elapsed);
                scene.InvalidateVisual();
                if(scene.Elapsed>=SwitchScene.Duration) Close();
            };
            Loaded+=delegate { clock.Start(); timer.Start(); };
            Closed+=delegate { timer.Stop(); clock.Stop(); audio.Dispose(); };
        }
    }

    public class SwitchScene : FrameworkElement {
        public const double Duration=6.25;
        readonly CatCanvas painter=new CatCanvas();
        readonly int oldBreed,newBreed;
        readonly Point anchor;
        readonly double sceneWidth,sceneHeight,direction;
        public double Elapsed;
        public SwitchScene(int oldBreed,int newBreed,Point anchor,double width,double height,double direction) {
            this.oldBreed=oldBreed; this.newBreed=newBreed; this.anchor=anchor;
            sceneWidth=width; sceneHeight=height; this.direction=direction;
            IsHitTestVisible=false;
        }
        static double Clamp(double x) { return Math.Max(0,Math.Min(1,x)); }
        static double Smooth(double x) { x=Clamp(x); return x*x*(3-2*x); }
        static double Mix(double a,double b,double x) { return a+(b-a)*x; }
        double Edge(double sign) { return anchor.X+((sign>0?sceneWidth+150:-150)-anchor.X)/PetWindow.PetScale; }
        protected override void OnRender(DrawingContext d) { base.OnRender(d); Paint(d); }
        public void Paint(DrawingContext d) {
            d.PushTransform(new ScaleTransform(PetWindow.PetScale,PetWindow.PetScale,anchor.X,anchor.Y));
            double t=Math.Max(0,Elapsed), dir=direction;
            double move=Smooth(t/1.25), stand=Smooth((t-1.6)/.55);
            double fur=Smooth((t-2.15)/.22);
            double oldX=anchor.X-dir*85*move, newX=Mix(Edge(dir),anchor.X+dir*105,Smooth(t/1.6));
            double oldY=anchor.Y,newY=anchor.Y;
            double oldScale=Mix(1,.70,move),newScale=.70;
            double oldStanding=stand,newStanding=stand;
            double oldTilt=0,newTilt=0;
            double oldFur=fur,newFur=fur;
            bool oldVisible=t<4.65;
            if(t<1.6) {
                double gait=Math.Sin(t*23);
                newY-=Math.Abs(gait)*13;
                newTilt=gait*4;
            } else if(t<3) {
                // Face each other, get taller, then puff up and tremble.
                oldX+=Math.Sin(t*51)*fur*2;
                newX+=Math.Sin(t*47)*fur*2;
                oldTilt=-dir*stand*5;
                newTilt=dir*stand*5;
            } else if(t<3.35) {
                double p=Clamp((t-3)/.35), jump=Math.Sin(p*Math.PI);
                newX-=dir*30*jump; newY-=jump*25; newTilt=-dir*jump*13;
                oldX-=dir*22*Smooth(p); oldY-=jump*54; oldTilt=-dir*jump*18;
            } else {
                double escape=Clamp((t-3.35)/1.3);
                oldX=Mix(anchor.X-dir*107,Edge(-dir),escape*escape);
                oldY-=Math.Abs(Math.Sin((t-3.35)*29))*21;
                oldTilt=-dir*(12+Math.Sin(t*29)*6);
                oldStanding=1-Smooth((t-3.35)/.5)*.4;
                newStanding=1-Smooth((t-4.1)/1.15);
                newFur=1-Smooth((t-4.1)/.6);
            }
            if(t>=4.65) {
                double sit=Smooth((t-4.65)/1.1);
                newX=Mix(anchor.X+dir*105,anchor.X,sit);
                newScale=Mix(.7,1,sit);
                newY=anchor.Y-Math.Sin(sit*Math.PI)*18;
                newStanding=1-sit;
                newTilt=dir*Math.Sin(sit*Math.PI)*-5;
                newFur=0;
                if(t>5.75) newY+=Math.Sin((t-5.75)/.5*Math.PI)*5;
            }
            // Dust and motion strokes make running visible even at small sizes.
            if(t<1.6) Dust(d,newX+dir*54,anchor.Y+5,dir,t);
            if(t>=3.35&&t<4.65) Dust(d,oldX+dir*70,anchor.Y+5,dir,t);
            if(oldVisible) painter.DrawActor(d,oldBreed,new Point(oldX,oldY),oldScale,oldStanding,oldFur,oldTilt,t,(int)dir,t>=3);
            painter.DrawActor(d,newBreed,new Point(newX,newY),newScale,newStanding,newFur,newTilt,t,(int)-dir,false);

            d.PushTransform(new TranslateTransform(anchor.X-228,anchor.Y-400));
            painter.DrawDesk(d,false,false);
            if(t<1.25) { d.PushOpacity(1-move); painter.DrawDeskPaws(d,oldBreed); d.Pop(); }
            if(t>=5.1) { d.PushOpacity(Smooth((t-5.1)/.65)); painter.DrawDeskPaws(d,newBreed); d.Pop(); }
            d.Pop();
            if(t>=2.2&&t<3.35) {
                Bubble(d,"哈——！",newX,Math.Max(28,newY-260),Math.Min(1,(t-2.2)*6));
                Bubble(d,t<3?"？！":"喵呀！",oldX,Math.Max(28,oldY-270),1);
                Sparks(d,(oldX+newX)/2,anchor.Y-190,t);
            }
            if(t>=5.45) Bubble(d,"这里归我啦~",newX,Math.Max(28,newY-305),Math.Sin(Clamp((t-5.45)/.8)*Math.PI));
            d.Pop();
        }
        void Bubble(DrawingContext d,string text,double x,double y,double opacity) {
            var ft=new FormattedText(text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,new Typeface("Microsoft YaHei UI"),17,Brushes.DarkSlateGray,VisualTreeHelper.GetDpi(this).PixelsPerDip);
            double width=ft.Width+28;
            double left=anchor.X-anchor.X/PetWindow.PetScale, right=anchor.X+(sceneWidth-anchor.X)/PetWindow.PetScale;
            x=Math.Max(left+width/2+8,Math.Min(right-width/2-8,x));
            d.PushOpacity(Clamp(opacity));
            d.DrawRoundedRectangle(Brushes.FloralWhite,new Pen(Brushes.Tan,1),new Rect(x-width/2,y,width,35),12,12);
            d.DrawText(ft,new Point(x-ft.Width/2,y+5)); d.Pop();
        }
        void Dust(DrawingContext d,double x,double y,double dir,double t) {
            for(int i=0;i<4;i++) {
                double phase=(t*3+i*.23)%1;
                d.PushOpacity((1-phase)*.4);
                d.DrawEllipse(Brushes.LightSlateGray,null,new Point(x+dir*phase*65,y-phase*18),4+phase*8,3+phase*4);
                d.Pop();
            }
        }
        void Sparks(DrawingContext d,double x,double y,double t) {
            var pen=new Pen(Brushes.Coral,2.5);
            for(int i=0;i<3;i++) {
                double angle=-.6+i*.6;
                d.DrawLine(pen,new Point(x+Math.Sin(angle)*12,y+Math.Cos(angle)*12),new Point(x+Math.Sin(angle)*26,y+Math.Cos(angle)*26));
            }
        }
    }

    // Render the very same animation at deterministic timestamps for visual QA.
    // This path does not install input hooks or start a desktop pet.
    static class SwitchPreview {
        public static void Run() {
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview");
            Directory.CreateDirectory(folder);
            double[] times={0,.8,1.9,2.65,3.2,3.9,5.1,6.25};
            for(int breed=0;breed<3;breed++) for(int frame=0;frame<times.Length;frame++) {
                var scene=new SwitchScene(breed,(breed+1)%3,new Point(650,450),1100,560,1) { Elapsed=times[frame] };
                scene.Measure(new Size(1100,560)); scene.Arrange(new Rect(0,0,1100,560));
                var visual=new DrawingVisual();
                using(var dc=visual.RenderOpen()) {
                    dc.DrawRectangle(new SolidColorBrush(Color.FromRgb(232,237,245)),null,new Rect(0,0,1100,560));
                    scene.Paint(dc);
                }
                var bitmap=new RenderTargetBitmap(1100,560,96,96,PixelFormats.Pbgra32); bitmap.Render(visual);
                var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using(var file=File.Create(Path.Combine(folder,"switch-"+breed+"-"+frame+".png"))) encoder.Save(file);
            }
        }
    }
}
