using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace DeskCat {
    public class PetWindow : Window {
        public const double PetScale = .8;
        readonly CatCanvas cat = new CatCanvas();
        readonly Native.Hook keyboardCallback, mouseCallback;
        IntPtr keyboardHook, mouseHook;
        bool paused;
        bool soundEnabled = true;
        SwitchWindow switching;
        readonly DispatcherTimer timer = new DispatcherTimer();
        [STAThread] public static void Main(string[] args) {
            if(args.Length > 0 && args[0] == "--preview-switch") { SwitchPreview.Run(); return; }
            if(args.Length > 0 && args[0] == "--check-audio") { SwitchAudio.VerifyAssets(); return; }
            if(args.Length > 0 && args[0] == "--check-rest") { CatRest.Verify(); return; }
            if(args.Length > 0 && args[0] == "--preview-rest") { RestPreview.Run(); return; }
            bool created;
            using (var mutex = new System.Threading.Mutex(true, "Local\\DeskCat.Siamese", out created)) {
                if (!created) return;
                var app = new Application();
                app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e) {
                    System.IO.File.WriteAllText(System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "startup-error.txt"), e.Exception.ToString());
                };
                app.Run(new PetWindow());
            }
        }
        public PetWindow() {
            Title = "桌面猫"; Width = 460*PetScale; Height = 500*PetScale;
            WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true; Background = Brushes.Transparent;
            Topmost = true; ShowInTaskbar = true; ShowActivated = false;
            Left = Math.Max(0, SystemParameters.WorkArea.Right - Width - 30);
            Top = Math.Max(0, SystemParameters.WorkArea.Bottom - Height - 14);
            var layout = new Grid { Width=460, Height=500 };
            layout.Children.Add(cat);
            var choices = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0,0,0,13) };
            string[] breeds = { "暹罗猫", "蓝猫", "狸花猫" };
            var buttons = new List<Button>();
            for (int i = 0; i < breeds.Length; i++) {
                int kind = i;
                var button = new Button { Content = breeds[i], Width = 92, Height = 30, Margin = new Thickness(4,0,4,0), FontFamily = new FontFamily("Microsoft YaHei UI"), FontSize = 12, Cursor = Cursors.Hand, BorderThickness = new Thickness(1), Focusable = false };
                button.Click += delegate {
                    if(switching != null || cat.Kind == kind) return;
                    cat.NotifyActivity();
                    for(int j=0;j<buttons.Count;j++) StyleChoice(buttons[j],j==kind);
                    foreach(var choice in buttons) choice.IsEnabled = false;
                    Point anchor = cat.PointToScreen(new Point(228,400));
                    var source = PresentationSource.FromVisual(this);
                    var fromDevice = source.CompositionTarget.TransformFromDevice;
                    anchor = fromDevice.Transform(anchor);
                    cat.Transitioning = true;
                    cat.ReleaseMouse();
                    switching = new SwitchWindow(cat.Kind, kind, anchor, fromDevice, soundEnabled) { Owner = this };
                    switching.Closed += delegate {
                        cat.Kind = kind; cat.Transitioning = false; switching = null;
                        foreach(var choice in buttons) choice.IsEnabled = true;
                        cat.InvalidateVisual();
                    };
                    switching.Show();
                };
                StyleChoice(button, i == 0);
                buttons.Add(button); choices.Children.Add(button);
            }
            layout.Children.Add(choices);
            Content = new Viewbox { Stretch=Stretch.Uniform, Child=layout };
            keyboardCallback = KeyboardEvent; mouseCallback = MouseEvent;
            var menu = new ContextMenu();
            var pause = new MenuItem { Header = "暂停同步" };
            pause.Click += delegate { paused = !paused; cat.ReleaseMouse(); cat.Paused = paused; pause.Header = paused ? "恢复同步" : "暂停同步"; };
            var top = new MenuItem { Header = "始终置顶", IsCheckable = true, IsChecked = true };
            top.Click += delegate { Topmost = top.IsChecked; };
            var sound = new MenuItem { Header = "猫咪音效", IsCheckable = true, IsChecked = soundEnabled };
            sound.Click += delegate { soundEnabled = sound.IsChecked; if(switching!=null) switching.SoundEnabled=soundEnabled; };
            var reset = new MenuItem { Header = "回到右下角" };
            reset.Click += delegate { Left = Math.Max(0, SystemParameters.WorkArea.Right - Width - 30); Top = Math.Max(0, SystemParameters.WorkArea.Bottom - Height - 14); };
            var exit = new MenuItem { Header = "退出桌面猫" };
            exit.Click += delegate { Close(); };
            var version = new MenuItem { Header = "版本 v" + AppVersion.Current, IsEnabled = false };
            menu.Items.Add(pause); menu.Items.Add(top); menu.Items.Add(sound); menu.Items.Add(reset); menu.Items.Add(new Separator()); menu.Items.Add(version); menu.Items.Add(exit);
            cat.ContextMenu = menu;
            cat.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e) {
                if(cat.Transitioning) return;
                if (e.ClickCount == 2) { paused = !paused; cat.ReleaseMouse(); cat.Paused = paused; pause.Header = paused ? "恢复同步" : "暂停同步"; }
                else { try { DragMove(); } catch (InvalidOperationException) {} }
            };
            SourceInitialized += delegate {
                var handle = new WindowInteropHelper(this).Handle;
                Native.SetWindowLong(handle, -20, Native.GetWindowLong(handle, -20) | 0x08000000);
                using (var process = Process.GetCurrentProcess())
                using (var module = process.MainModule) {
                    IntPtr instance = Native.GetModuleHandle(module.ModuleName);
                    keyboardHook = Native.SetWindowsHookEx(13, keyboardCallback, instance, 0);
                    mouseHook = Native.SetWindowsHookEx(14, mouseCallback, instance, 0);
                }
                if (keyboardHook == IntPtr.Zero || mouseHook == IntPtr.Zero) {
                    MessageBox.Show("无法监听键鼠，请关闭后重新打开桌面猫。", "桌面猫"); Close();
                }
            };
            timer.Interval = TimeSpan.FromMilliseconds(16);
            timer.Tick += delegate {
                Native.POINT point;
                if (Native.GetCursorPos(out point)) {
                    Point local = cat.PointFromScreen(new Point(point.X, point.Y));
                    cat.Pointer = local;
                }
                var input = new Native.LASTINPUTINFO { cbSize=(uint)Marshal.SizeOf(typeof(Native.LASTINPUTINFO)) };
                double idle=Native.GetLastInputInfo(ref input) ? unchecked((uint)Environment.TickCount-input.dwTime)/1000.0 : 0;
                cat.UpdateRest(idle);
                cat.InvalidateVisual();
            };
            Loaded += delegate { timer.Start(); };
            Closed += delegate {
                timer.Stop();
                if (keyboardHook != IntPtr.Zero) Native.UnhookWindowsHookEx(keyboardHook);
                if (mouseHook != IntPtr.Zero) Native.UnhookWindowsHookEx(mouseHook);
            };
        }
        static void StyleChoice(Button button, bool selected) {
            button.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(selected ? "#DAF4F3" : "#F6F5FA"));
            button.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(selected ? "#216D78" : "#64667E"));
            button.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(selected ? "#68BEC5" : "#CED0DC"));
            button.FontWeight = selected ? FontWeights.Bold : FontWeights.Normal;
        }
        IntPtr KeyboardEvent(int code, IntPtr message, IntPtr data) {
            if(code>=0) cat.NotifyActivity();
            if (code >= 0 && !paused && (message.ToInt32() == 0x100 || message.ToInt32() == 0x104)) {
                var key = (Native.KeyboardData)Marshal.PtrToStructure(data, typeof(Native.KeyboardData));
                string label = KeyLabel(key);
                if (label != null) cat.TypeKey(label);
            }
            return Native.CallNextHookEx(keyboardHook, code, message, data);
        }
        string KeyLabel(Native.KeyboardData key) {
            uint vk = key.vkCode;
            switch (vk) {
                case 0x10: case 0x11: case 0x12: case 0x5B: case 0x5C:
                case 0xA0: case 0xA1: case 0xA2: case 0xA3: case 0xA4: case 0xA5: return null;
                case 0x20: return "空格";
                case 0x0D: return "Enter";
                case 0x08: return "⌫";
                case 0x09: return "Tab";
                case 0x1B: return "Esc";
                case 0x25: return "←"; case 0x26: return "↑"; case 0x27: return "→"; case 0x28: return "↓";
                case 0x2E: return "Del";
            }
            if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
            // Read only the physical key; never collect input text or IME contents.
            bool shift = Native.GetAsyncKeyState(0x10) < 0;
            if (vk >= 0x41 && vk <= 0x5A) {
                bool caps = (Native.GetKeyState(0x14) & 1) != 0;
                char c = (char)vk;
                return (shift ^ caps ? c : Char.ToLowerInvariant(c)).ToString();
            }
            if (vk >= 0x30 && vk <= 0x39) return shift ? ")!@#$%^&*("[(int)vk - 0x30].ToString() : ((char)vk).ToString();
            if (vk >= 0x60 && vk <= 0x69) return (vk - 0x60).ToString();
            string normal = ";=,-./`[\\]'", shifted = ":+<_>?~{|}\"";
            uint[] codes = { 0xBA,0xBB,0xBC,0xBD,0xBE,0xBF,0xC0,0xDB,0xDC,0xDD,0xDE };
            for (int i = 0; i < codes.Length; i++) if (vk == codes[i]) return (shift ? shifted[i] : normal[i]).ToString();
            return null;
        }
        IntPtr MouseEvent(int code, IntPtr message, IntPtr data) {
            if(code>=0) cat.NotifyActivity();
            if(code>=0 && (message.ToInt32()==0x202 || message.ToInt32()==0x205 || message.ToInt32()==0x208)) cat.ReleaseMouse();
            if (code >= 0 && !paused) {
                switch (message.ToInt32()) {
                    case 0x201: cat.ClickMouse("左键", true); break;
                    case 0x204: cat.ClickMouse("右键", true); break;
                    case 0x207: cat.ClickMouse("中键", true); break;
                    case 0x202: case 0x205: case 0x208: cat.ReleaseMouse(); break;
                }
            }
            return Native.CallNextHookEx(mouseHook, code, message, data);
        }
    }

    public class CatCanvas : FrameworkElement {
        readonly Stopwatch clock = Stopwatch.StartNew();
        readonly List<Particle> particles = new List<Particle>();
        readonly Random random = new Random();
        readonly Typeface font = new Typeface(new FontFamily("Microsoft YaHei UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        double keyUntil, mouseUntil; bool mouseHeld; int paw;
        public Point Pointer = new Point(230, 220);
        public bool Paused;
        public int Kind;
        public bool Transitioning;
        public readonly CatRest Rest = new CatRest();
        double lastActivity, lastRestUpdate;
        public void NotifyActivity() { lastActivity=Time; Rest.Wake(); }
        public void UpdateRest(double systemIdle) {
            double now=Time, delta=Math.Min(.1,Math.Max(0,now-lastRestUpdate)); lastRestUpdate=now;
            Rest.Update(Math.Min(systemIdle,now-lastActivity),delta,Transitioning || mouseHeld);
        }
        double Time { get { return clock.Elapsed.TotalSeconds; } }
        class Particle { public string Text; public double Born, X, Drift; public bool Mouse; }
        public void TypeKey(string text) { if(Transitioning) return; keyUntil = Time + .16; paw++; Add(text, false); }
        public void ClickMouse(string text, bool held) { if(Transitioning) return; mouseHeld = held; mouseUntil = Time + .16; Add(text, true); }
        public void ReleaseMouse() { mouseHeld = false; }
        void Add(string text, bool mouse) {
            if (particles.Count >= 35) particles.RemoveAt(0);
            particles.Add(new Particle { Text = text, Born = Time, X = mouse ? 350 : 150 + random.Next(100), Drift = random.Next(-28, 29), Mouse = mouse });
        }
        SolidColorBrush B(string color) {
            if (Kind == 1) {
                switch(color) {
                    case "#D4BC9B": color="#78889D"; break;
                    case "#F2E3C8": case "#F4E5CC": case "#F5E7CF": color="#98A7BB"; break;
                    case "#FFF0D7": color="#B1BDCD"; break;
                    case "#E4D1B3": color="#8E9FB5"; break;
                    case "#6D5354": case "#725756": color="#8C9BB1"; break;
                    case "#70565A": case "#766078": color="#6E8099"; break;
                    case "#59444B": color="#65768F"; break;
                    case "#AD8880": color="#B2B9C8"; break;
                    case "#53B9D9": color="#DEAF4E"; break;
                    case "#286F9E": color="#B27D31"; break;
                    case "#B6F4FC": color="#FBE7AD"; break;
                }
            } else if(Kind == 2) {
                switch(color) {
                    case "#D4BC9B": color="#9A8874"; break;
                    case "#F2E3C8": case "#F4E5CC": case "#F5E7CF": color="#B5A38A"; break;
                    case "#FFF0D7": color="#E4D6BB"; break;
                    case "#E4D1B3": color="#B3A087"; break;
                    case "#6D5354": case "#725756": color="#B2A087"; break;
                    case "#70565A": case "#766078": color="#877361"; break;
                    case "#59444B": color="#6E5B50"; break;
                    case "#AD8880": color="#DBC4A9"; break;
                    case "#53B9D9": color="#A1BD65"; break;
                    case "#286F9E": color="#6C8A3F"; break;
                    case "#B6F4FC": color="#E3EFB3"; break;
                }
            }
            var b = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); b.Freeze(); return b;
        }
        void Ellipse(DrawingContext d, string color, double x, double y, double rx, double ry) { d.DrawEllipse(B(color), null, new Point(x,y),rx,ry); }
        void Line(DrawingContext d, string color, double width, double x1,double y1,double x2,double y2) { d.DrawLine(new Pen(B(color),width) { StartLineCap=PenLineCap.Round, EndLineCap=PenLineCap.Round },new Point(x1,y1),new Point(x2,y2)); }
        void Shape(DrawingContext d, string fill, string path, string outline, double width) {
            d.DrawGeometry(B(fill), outline == null ? null : new Pen(B(outline), width), Geometry.Parse(path));
        }
        void Text(DrawingContext d, string text, double size, string color, double x, double y, bool center) {
            var t = new FormattedText(text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight,font,size,B(color),VisualTreeHelper.GetDpi(this).PixelsPerDip);
            d.DrawText(t,new Point(center ? x - t.Width / 2 : x,y));
        }
        protected override void OnRender(DrawingContext d) {
            base.OnRender(d);
            Paint(d,Time,Rest.Curl,Rest.Yawn);
        }
        public void Paint(DrawingContext d,double time,double curl,double yawn) {
            double breathe = Math.Sin(time * (2.2-curl*.7)) * (1.5+curl*.6);
            bool typing = !Paused && time < keyUntil, clicking = !Paused && (mouseHeld || time < mouseUntil);
            Ellipse(d,"#14000000",237,427,185,14);
            if(!Transitioning) DrawBody(d,time,breathe,0,0,false,curl,yawn);
            DrawDesk(d,typing,clicking);
            if(!Transitioning) DrawPaws(d,typing,clicking,0,curl);
            if(curl>.5 && !Transitioning) DrawSleepSigns(d,time,(curl-.5)*2);
            if(clicking) {
                Line(d,"#53C2C7",2,376,369,383,365); Line(d,"#53C2C7",2,376,381,387,381);
            }
            Text(d,Transitioning ? "猫咪正在交接地盘…" : curl>.95 ? "睡着啦 · 动动鼠标叫醒" : yawn>.1 ? "哈啊～ 有点困了" : Paused ? "已暂停 · 右键恢复" : new string[] { "SIAMESE / 暹罗", "BLUE CAT / 蓝猫", "TABBY / 狸花" }[Kind],11,"#788598",231,433,true);
            if (time < 8) {
                d.DrawRoundedRectangle(B("#EEFFFFFF"),null,new Rect(89,83,283,31),15,15);
                Text(d,"拖动猫咪移动 · 右键菜单 · 双击暂停",11,"#68758D",230,91,true);
            }
            for(int i=particles.Count-1;i>=0;i--) {
                Particle p=particles[i]; double age=time-p.Born;
                if(age>=2) { particles.RemoveAt(i); continue; }
                double progress=age/2, alpha=1-progress*progress;
                double x=p.X+p.Drift*progress, y=320-150*progress;
                d.PushOpacity(alpha);
                double scale=age<.13 ? .7+.3*Math.Sin(age/.13*Math.PI/2) : 1;
                d.PushTransform(new ScaleTransform(scale,scale,x,y));
                var ft=new FormattedText(p.Text,CultureInfo.CurrentUICulture,FlowDirection.LeftToRight,font,p.Mouse?18:23,B(p.Mouse?"#287B86":"#766091"),VisualTreeHelper.GetDpi(this).PixelsPerDip);
                double w=Math.Max(43,ft.Width+26);
                d.DrawRoundedRectangle(B(p.Mouse?"#ECF9F8":"#F5EFFF"),new Pen(B(p.Mouse?"#A4DCDE":"#D9C9EF"),1.3),new Rect(x-w/2,y-5,w,39),12,12);
                d.DrawText(ft,new Point(x-ft.Width/2,y+(p.Mouse?2:0)));
                d.Pop(); d.Pop();
            }
        }
        public void DrawDesk(DrawingContext d,bool typing,bool clicking) {
            // Desk mat, a full miniature keyboard, and a separate mouse.
            d.DrawRoundedRectangle(B("#CFD3DF"),new Pen(B("#9FA7BC"),1.5),new Rect(58,374,350,54),22,22);
            d.DrawRoundedRectangle(B("#66738E"),null,new Rect(79,365,229,51),10,10);
            d.DrawRoundedRectangle(B("#E7ECF6"),new Pen(B("#9BA7BF"),1.5),new Rect(78,359,229,50),9,9);
            for(int row=0;row<3;row++) for(int col=0;col<14;col++) {
                bool active = typing && (row * 14 + col == paw % 42);
                d.DrawRoundedRectangle(B(active ? "#72D9DA" : "#FBFCFF"),null,new Rect(85+col*15.3,365+row*11,12,8),2,2);
            }
            d.DrawRoundedRectangle(B("#B7C4DA"),null,new Rect(143,399,94,4),2,2);
            Ellipse(d,"#A8B3C6",350,396,23,24);
            d.DrawRoundedRectangle(B(clicking ? "#A6DCDD" : "#F7F5EF"),new Pen(B("#98A5B9"),1.5),new Rect(329,362,42,48),20,20);
            Line(d,"#C2CAD6",1,350,365,350,383);
            d.DrawRoundedRectangle(B(clicking ? "#4AA8B2" : "#9DAEC4"),null,new Rect(347,371,6,11),3,3);
        }
        public void DrawDeskPaws(DrawingContext d,int breed) {
            int saved=Kind; Kind=breed; DrawPaws(d,false,false,0); Kind=saved;
        }
        void DrawBody(DrawingContext d,double time,double breathe,double standing,double fur,bool scared,double curl=0,double yawn=0) {
            // A soft silhouette and warm cream coat, with a Siamese seal-point mask.

            // Interpolate the upright silhouette into a low, feline sleeping loaf.
            var tail=new StreamGeometry();
            using(var g=tail.Open()) {
                g.BeginFigure(P(316,371,316,350,curl),true,true);
                g.BezierTo(P(404,390,370,394,curl),P(416,287,260,407,curl),P(375,283,218,388,curl),true,false);
                g.BezierTo(P(350,278,193,379,curl),P(345,314,204,355,curl),P(367,319,226,366,curl),true,false);
                g.BezierTo(P(382,323,282,390,curl),P(366,358,329,374,curl),P(319,344,319,344,curl),true,false);
            }
            d.DrawGeometry(B("#766078"),null,tail);
            d.PushTransform(new ScaleTransform(1-standing*.1,1+standing*.16,228,400));
            d.PushTransform(new TranslateTransform(0,breathe-standing*18));
            Ellipse(d,"#D4BC9B",Mix(232,238,curl),Mix(339,342,curl),Mix(85,112,curl),Mix(73,46,curl));
            Ellipse(d,"#F2E3C8",Mix(225,246,curl),Mix(326,337,curl),Mix(72,101,curl),Mix(77,45,curl));
            Ellipse(d,"#FFF0D7",Mix(225,234,curl),Mix(344,354,curl),Mix(47,78,curl),Mix(51,30,curl));
            if(Kind==2 && curl>0) {
                d.PushOpacity(curl);
                Line(d,"#766455",5,281,306,276,326); Line(d,"#766455",5,306,313,298,334); Line(d,"#766455",5,325,326,314,342);
                d.Pop();
            }
            d.PushTransform(new TranslateTransform(-54*curl,95*curl-6*yawn));
            d.PushTransform(new ScaleTransform(1-.34*curl,1-.36*curl,228,225));
            d.PushTransform(new RotateTransform(-12*curl-4*yawn,228,225));
            DrawHead(d,time,fur,scared,curl,yawn);
            d.Pop();d.Pop();d.Pop();
            d.Pop();
            d.Pop();
        }
        static double Mix(double a,double b,double t) { return a+(b-a)*t; }
        static Point P(double ax,double ay,double bx,double by,double t) { return new Point(Mix(ax,bx,t),Mix(ay,by,t)); }
        void DrawHead(DrawingContext d,double time,double fur,bool scared,double curl,double yawn) {
            Shape(d,"#F4E5CC","M 134,228 L 125,126 Q 124,112 139,121 L 190,155 L 265,155 L 318,119 Q 332,111 330,130 L 321,232 Z","#64515A",3);
            Shape(d,"#59444B","M 136,137 L 146,194 L 181,165 Z",null,0);
            Shape(d,"#B47D87","M 141,144 L 148,179 L 168,165 Z",null,0);
            Shape(d,"#59444B","M 316,137 L 276,164 L 310,192 Z",null,0);
            Shape(d,"#B47D87","M 311,144 L 288,165 L 307,179 Z",null,0);
            Ellipse(d,"#F5E7CF",228,225,103,83);
            Shape(d,"#6D5354","M 149,208 C 156,173 199,171 228,192 C 257,171 301,175 309,210 C 326,252 279,290 228,290 C 174,289 133,251 149,208 Z",null,0);
            Ellipse(d,"#725756",178,227,37,37); Ellipse(d,"#725756",277,227,37,37);
            if(Kind == 2) {
                Shape(d,"#62574E","M 194,151 L 204,153 L 215,180 L 220,164 L 229,165 L 235,181 L 248,153 L 259,151 L 242,191 L 230,184 L 216,192 Z",null,0);
                Shape(d,"#766455","M 130,216 L 155,222 L 151,229 L 129,227 Z M 130,236 L 155,239 L 153,245 L 135,246 Z M 323,216 L 299,222 L 302,229 L 326,227 Z M 325,236 L 301,239 L 302,245 L 319,246 Z",null,0);
                Line(d,"#766455",4,198,305,207,315); Line(d,"#766455",4,252,305,243,315);
            }
            if(fur > 0) {
                d.PushOpacity(fur);
                Shape(d,"#F5E7CF","M 132,202 L 116,192 L 121,214 L 105,210 L 120,230 L 108,239 L 130,244 L 122,259 L 146,257 Z M 323,202 L 339,192 L 333,214 L 350,210 L 335,230 L 348,239 L 326,244 L 335,259 L 310,257 Z",null,0);
                Shape(d,"#D4BC9B","M 153,314 L 137,302 L 142,326 L 128,321 L 141,343 L 130,354 L 152,356 Z M 302,314 L 320,302 L 315,326 L 330,321 L 316,343 L 328,354 L 303,356 Z",null,0);
                d.Pop();
            }
            bool blink = fur < .2 && time % 5.8 > 5.61;
            Eye(d,184,224,blink,Math.Max(curl,yawn*.88)); Eye(d,272,224,blink,Math.Max(curl,yawn*.88));
            Ellipse(d,"#AD8880",210,263,23,17); Ellipse(d,"#AD8880",246,263,23,17);
            Shape(d,"#3F303B","M 219,253 Q 228,249 237,253 Q 236,260 228,264 Q 220,260 219,253 Z",null,0);
            Line(d,"#49353E",2,228,263,228,269);
            Shape(d,"#AD8880","M 215,268 Q 222,277 228,269 Q 236,278 243,268","#49353E",1.6);
            Line(d,"#79605E",1.4,184,260,137,253); Line(d,"#79605E",1.4,183,268,133,270);
            Line(d,"#79605E",1.4,272,260,319,253); Line(d,"#79605E",1.4,273,268,323,270);
            Ellipse(d,"#B78B80",161,247,12,5); Ellipse(d,"#B78B80",295,247,12,5);
            if(fur>.2) {
                // Facial features share the standing/head transforms.
                Line(d,"#49353E",3,161,202,196,210); Line(d,"#49353E",3,260,210,295,202);
                Ellipse(d,"#49353E",228,278,scared?13:9,scared?14:8);
                Shape(d,"#FFF9EE","M 219,271 L 224,280 L 226,271 Z M 231,271 L 234,280 L 238,271 Z",null,0);
            }
            if(yawn>.02) {
                Ellipse(d,"#49353E",228,277,8+12*yawn,2+22*yawn);
                Ellipse(d,"#C98F9E",228,279+12*yawn,7*yawn,4*yawn);
            }
        }
        void DrawSleepSigns(DrawingContext d,double time,double opacity) {
            for(int i=0;i<3;i++) {
                double phase=(time*.35+i/3.0)%1;
                d.PushOpacity(opacity*Math.Sin(phase*Math.PI)*.85);
                Text(d,i==2?"Z":"z",15+phase*12,"#8490AC",270+phase*47,270-phase*90,true);
                d.Pop();
            }
        }
        void DrawPaws(DrawingContext d,bool typing,bool clicking,double standing,double curl=0) {
            // Both paws reach the desk; the right paw taps the mouse on each click.
            if(curl>0) {
                d.PushOpacity(curl);
                Shape(d,"#766078","M 320,335 C 353,350 338,384 299,388 C 270,394 235,387 218,379 C 208,373 214,360 228,362 C 264,377 308,378 317,357 Q 320,349 313,345 Z",null,0);
                d.Pop();
            }
            double leftX=Mix(168,159,curl);
            double leftY=Mix(standing>0?356-standing*80:(typing&&paw%2==0?367:356),365,curl);
            double rightY=Mix(standing>0?351-standing*72:(clicking?384:(typing&&paw%2==1?369:351)),367,curl);
            Shape(d,"#E4D1B3",String.Format(CultureInfo.InvariantCulture,
                "M {0},{1} Q {2},{3} {4},{5} Q {6},{7} {8},{9} L {10},{11} Z",
                Mix(164,158,curl),Mix(312,355,curl),Mix(143,144,curl),Mix(319,352,curl),leftX-22,leftY-3,
                leftX-1,leftY+22*(1-curl),leftX+22,leftY,Mix(193,177,curl),Mix(331,355,curl)),null,0);
            Ellipse(d,"#70565A",leftX,leftY,24,15-3*curl);
            for(int i=0;i<3;i++) Line(d,"#493C49",1,leftX-10+i*9,leftY+4,leftX-10+i*9,leftY+9);
            double rightX=Mix(standing>0?290:(typing&&!clicking?253:346),202,curl);
            Shape(d,"#E4D1B3",String.Format(CultureInfo.InvariantCulture,
                "M {0},{1} Q {2},{3} {4},{5} L {6},{7} Q {8},{9} {10},{11} Z",
                Mix(273,218,curl),Mix(312,350,curl),Mix(315,230,curl),Mix(314,350,curl),rightX+15,rightY-8,
                rightX-18,rightY+5,Mix(286,220,curl),Mix(352,367,curl),Mix(262,210,curl),Mix(337,357,curl)),null,0);
            Ellipse(d,"#70565A",rightX,rightY,23,14-2*curl);
            for(int i=0;i<3;i++) Line(d,"#493C49",1,rightX-10+i*9,rightY+3,rightX-10+i*9,rightY+8);
        }
        public void DrawActor(DrawingContext d,int breed,Point feet,double scale,double standing,double fur,double tilt,double time,int facing,bool scared) {
            int saved=Kind; Point savedPointer=Pointer;
            Kind=breed; Pointer=new Point(facing>0?650:-200,210);
            d.PushTransform(new TranslateTransform(feet.X,feet.Y));
            d.PushTransform(new RotateTransform(tilt));
            d.PushTransform(new ScaleTransform(scale,scale));
            d.PushTransform(new TranslateTransform(-228,-400));
            Ellipse(d,"#18000000",228,412,82,10);
            DrawBody(d,time,Math.Sin(time*9)*1.4,standing,fur,scared);
            DrawPaws(d,false,false,standing);
            d.Pop();d.Pop();d.Pop();d.Pop();
            Pointer=savedPointer; Kind=saved;
        }
        void Eye(DrawingContext d,double x,double y,bool blink,double sleepy=0) {
            if(sleepy>.95) {
                var arc=new StreamGeometry();
                using(var g=arc.Open()) { g.BeginFigure(new Point(x-20,y),false,false); g.QuadraticBezierTo(new Point(x,y+12),new Point(x+20,y),true,false); }
                d.DrawGeometry(null,new Pen(B("#49353E"),3) { StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round },arc);
                return;
            }
            d.PushTransform(new ScaleTransform(1,Math.Max(.08,1-sleepy*.9),x,y));
            if(blink) { Line(d,"#352F40",4,x-21,y,x+21,y); d.Pop(); return; }
            Ellipse(d,"#332F42",x,y,26,23);
            Ellipse(d,"#D6F4F5",x,y,23,20);
            double dx=Pointer.X-x, dy=Pointer.Y-y;
            double len=Math.Max(1,Math.Sqrt(dx*dx+dy*dy));
            double px=x+dx/len*Math.Min(9,len/32), py=y+dy/len*Math.Min(7,len/40);
            Ellipse(d,"#53B9D9",px,py,13,17); Ellipse(d,"#286F9E",px,py+1,9,13);
            Ellipse(d,"#172A43",px,py,5.7,13); Ellipse(d,"#FFFFFF",px-4,py-6,4.5,5);
            Ellipse(d,"#B6F4FC",px+5,py+6,2,2);
            d.Pop();
        }
    }
    static class Native {
        public delegate IntPtr Hook(int code,IntPtr message,IntPtr data);
        [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X,Y; }
        [StructLayout(LayoutKind.Sequential)] public struct LASTINPUTINFO { public uint cbSize,dwTime; }
        [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO info);
        [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left,Top,Right,Bottom; }
        [StructLayout(LayoutKind.Sequential)] public struct MONITORINFO { public int cbSize; public RECT rcMonitor,rcWork; public uint flags; }
        [DllImport("user32.dll")] public static extern IntPtr MonitorFromPoint(POINT point,uint flags);
        [DllImport("user32.dll",CharSet=CharSet.Auto)] public static extern bool GetMonitorInfo(IntPtr monitor,ref MONITORINFO info);
        [StructLayout(LayoutKind.Sequential)] public struct KeyboardData { public uint vkCode,scanCode,flags,time; public IntPtr extra; }
        [DllImport("user32.dll")] public static extern IntPtr SetWindowsHookEx(int id,Hook callback,IntPtr module,uint thread);
        [DllImport("user32.dll")] public static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32.dll")] public static extern IntPtr CallNextHookEx(IntPtr hook,int code,IntPtr message,IntPtr data);
        [DllImport("kernel32.dll",CharSet=CharSet.Auto)] public static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out POINT point);
        [DllImport("user32.dll")] public static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] public static extern short GetKeyState(int key);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll")] public static extern int SetWindowLong(IntPtr hwnd,int index,int value);
    }
}
