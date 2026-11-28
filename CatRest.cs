using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DeskCat {
    public enum RestPhase { Awake, Yawning, Settling, Sleeping, Waking }

    public sealed class CatRest {
        public const double IdleSeconds = 60;
        double age, wakeFrom, wakeYawn;
        public RestPhase Phase { get; private set; }
        public double Curl { get; private set; }
        public double Yawn { get; private set; }
        public bool Resting { get { return Phase != RestPhase.Awake; } }
        static double Smooth(double x) { x=Math.Max(0,Math.Min(1,x)); return x*x*(3-2*x); }
        public void Wake() {
            if(Phase==RestPhase.Waking || Phase==RestPhase.Awake) return;
            wakeFrom=Curl; wakeYawn=Yawn; age=0;
            Phase=Curl>0 || Yawn>0 ? RestPhase.Waking : RestPhase.Awake;
        }
        public void Update(double idleSeconds,double delta,bool blocked) {
            delta=Math.Max(0,delta);
            if(blocked || idleSeconds<IdleSeconds) Wake();
            if(Phase==RestPhase.Waking) {
                age+=delta; double fade=1-Smooth(age/.55);
                Curl=wakeFrom*fade; Yawn=wakeYawn*fade;
                if(age>=.55) { Phase=RestPhase.Awake; Curl=0; Yawn=0; age=0; }
                return;
            }
            if(blocked || idleSeconds<IdleSeconds) return;
            if(Phase==RestPhase.Awake) { Phase=RestPhase.Yawning; age=0; }
            age+=delta;
            Yawn=age<1.7 ? Math.Sin(Math.PI*age/1.7) : 0;
            Curl=Smooth((age-1.7)/1.6);
            Phase=age<1.7 ? RestPhase.Yawning : age<3.3 ? RestPhase.Settling : RestPhase.Sleeping;
        }
        public static void Verify() {
            var rest=new CatRest();
            rest.Update(59.99,1,false); Require(rest.Phase==RestPhase.Awake,"idle threshold");
            rest.Update(60,.85,false); Require(rest.Phase==RestPhase.Yawning && rest.Yawn>.99 && rest.Curl==0,"yawn before curling");
            rest.Update(61,1.65,false); Require(rest.Phase==RestPhase.Settling && rest.Curl>.49 && rest.Curl<.51,"smooth curl");
            rest.Update(62,.8,false); Require(rest.Phase==RestPhase.Sleeping && rest.Curl==1,"sleeping pose");
            rest.Wake(); rest.Update(0,.275,false); Require(rest.Phase==RestPhase.Waking && rest.Curl>.49 && rest.Curl<.51,"smooth wake");
            rest.Update(0,.3,false); Require(rest.Phase==RestPhase.Awake && rest.Curl==0,"wake completion");
            rest.Update(100,4,true); Require(rest.Phase==RestPhase.Awake,"switch/held button blocks sleep");
            rest.Update(100,.8,false); double beforeYawn=rest.Yawn; rest.Wake();
            Require(rest.Phase==RestPhase.Waking && rest.Yawn==beforeYawn,"interrupt yawn without jump");
            rest.Update(0,.6,false); Require(rest.Phase==RestPhase.Awake && rest.Yawn==0,"finish interrupted yawn");
            rest.Update(100,2.5,false); double before=rest.Curl; rest.Wake(); Require(rest.Curl==before,"wake has no pose jump");
        }
        static void Require(bool value,string message) { if(!value) throw new InvalidOperationException("Rest check failed: "+message); }
    }
    static class RestPreview {
        public static void Run() {
            string folder=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"rest-preview");
            Directory.CreateDirectory(folder);
            double[] times={0,.85,1.7,2.1,2.5,2.9,3.3,4.5};
            for(int breed=0;breed<3;breed++) for(int frame=0;frame<times.Length;frame++) {
                var rest=new CatRest(); rest.Update(65,times[frame],false);
                var cat=new CatCanvas { Kind=breed };
                cat.Measure(new Size(460,500)); cat.Arrange(new Rect(0,0,460,500));
                var visual=new DrawingVisual();
                using(var d=visual.RenderOpen()) {
                    d.DrawRectangle(new SolidColorBrush(Color.FromRgb(232,237,245)),null,new Rect(0,0,368,400));
                    d.PushTransform(new ScaleTransform(PetWindow.PetScale,PetWindow.PetScale));
                    cat.Paint(d,20+times[frame],rest.Curl,rest.Yawn); d.Pop();
                }
                var bitmap=new RenderTargetBitmap(368,400,96,96,PixelFormats.Pbgra32); bitmap.Render(visual);
                var encoder=new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                using(var file=File.Create(Path.Combine(folder,"rest-"+breed+"-"+frame+".png"))) encoder.Save(file);
            }
        }
    }
}
