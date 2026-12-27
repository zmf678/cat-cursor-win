using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
using CatCursorWin.Paw;

namespace CatCursorWin
{
    // No global input, audio playback, registry writes or access to a user's settings file.
    internal sealed partial class PawCompanion
    {
        internal Cat TestedModel { get { return _model; } }
        internal Effects UseSilentAudio()
        {
            _effects = new Effects(true);
            _effects.SetVolume(35);
            return _effects;
        }
    }

    internal static partial class CompanionTests
    {
        private static int rendered;
        private static readonly string[] Commands = { "pawLeft", "pawRight", "pawBoth", "roll", "stretch",
            "loading", "purr360", "spinFall", "sleep", "meow", "pounce", "wash", "knead", "earScratch", "peekBug" };

        private static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidDataException(reason);
        }

        [STAThread]
        private static int Main(string[] args)
        {
            try
            {
                NativeMethods.EnablePerMonitorDpiAwareness();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                VerifySongbaoRoll();
                VerifyPanel();
                VerifySettingsAndClassic();
                VerifyUpgradeProfiles();
                VerifyResources(args[0]);
                VerifyActions();
                VerifyMovement();
                VerifyDoro();
                VerifyMandarin();
                VerifyPhoebe();
                VerifyDoroVoices();
                VerifyNuonuo();
                VerifySongbao(args[0]);
                using(var model=new Cat(2)) Check(model.CheckBun(),"Doro bun tint or drift");
                CompareMotion();
                var film=Environment.GetEnvironmentVariable("CAT_SONGBAO_FILM");
                if(!String.IsNullOrEmpty(film))PawCompanion.ExportSongbaoFilm(film);
                Console.WriteLine("PASS - " + rendered + " DIB frames, 15 choices, 15 shared gestures, 7 additional actions + turn, 11 cues and 33 voice clips, 4 DPI scales");
                return 0;
            }
            catch (Exception e)
            {
                Console.Error.WriteLine(e);
                return 1;
            }
        }

        private static void VerifySettingsAndClassic()
        {
            Random rng = new Random(7);
            foreach (CatCoat coat in Enum.GetValues(typeof(CatCoat)))
            {
                var saved = new CatState { Coat = coat, Mode = FollowMode.Sticky, Scale = 1.35f, SoundEnabled = false };
                var s = new CatState();
                SettingsStore.Parse(s, SettingsStore.Serialize(saved).Split('\n'));
                Check(s.Coat == coat && s.Mode == FollowMode.Sticky && !s.SoundEnabled && s.Scale == 1.35f, "INI " + coat);
                for (int i = 0; i < 30; i++)
                {
                    var next = s.Random3D(rng);
                    Check(next != coat && next >= CatCoat.PawBlack && next <= CatCoat.PawSiamese, "Random cat");
                }
                using (Icon icon = IconBuilder.CreateCatIcon(coat))
                    Check(icon.Handle != IntPtr.Zero, "Tray icon " + coat);
            }
            var classic = new CatState();
            SettingsStore.Parse(classic, new string[] { "Coat=doro", "Sound=0", "Mode=Companion" });
            Check(!classic.Is3D && classic.Coat == CatCoat.Doro && !classic.SoundEnabled, "Legacy Doro");
            SettingsStore.Parse(classic, new string[] { "Coat=32767", "Scale=NaN" });
            Check(classic.Coat == CatCoat.Black && classic.Scale == 1, "Bad INI");
            classic.InitializeAt(500, 500);
            var hover = new MouseSnapshot { CursorX = classic.X, CursorY = classic.Y };
            float facing = classic.Facing;
            for (int i = 0; i < 120; i++)
            {
                classic.Update(.016f, hover);
                Check(classic.Facing == facing, "Center jitter");
            }
            using (var renderer = new CatRenderer())
            using (var canvas = new Bitmap(CatRenderer.CanvasSize, CatRenderer.CanvasSize))
            {
                foreach (CatCoat coat in new[] { CatCoat.Black, CatCoat.Orange, CatCoat.Doro, CatCoat.Frog })
                {
                    var m = new CatState { Coat = coat, SoundEnabled = false };
                    m.InitializeAt(400,400);
                    var input = new MouseSnapshot { CursorX = 400, CursorY = 400 };
                    for (int k = 0; k < 10; k++)
                    {
                        CatAction action = k == 9 && coat == CatCoat.Frog ? CatAction.Laugh : PawCompanion.Actions[k];
                        m.TriggerDemoAction(action);
                        for (int f = 0; f < 9; f++) m.Update(.02f, input);
                        Check(m.Action == action, "Classic " + coat + " / " + action);
                        renderer.Render(canvas, m);
                    }
                }
            }
        }

        private static void VerifyResources(string exe)
        {
            Assembly assembly = Assembly.Load(File.ReadAllBytes(exe));
            using (var stream = assembly.GetManifestResourceStream("PawCursor.LICENSE.txt"))
            using (var reader = new StreamReader(stream))
                Check(reader.ReadToEnd().Contains("Copyright (c) 2026 miniongk"), "PawCursor notice");
            var embeddedVoice = new HashSet<string>();
            foreach (string resource in assembly.GetManifestResourceNames())
                if (resource.StartsWith("Phoebe") && resource.EndsWith(".wav")) embeddedVoice.Add(resource);
            Check(embeddedVoice.SetEquals(new[]{"PhoebeWow.wav","PhoebeChirp.wav","PhoebeBa.wav"}),"Unexpected voice resources");
            using(var voice=assembly.GetManifestResourceStream("NuonuoCall.wav"))
            using(var art=assembly.GetManifestResourceStream("Nuonuo.gif"))
                Check(voice!=null && voice.Length>60000 && art!=null && art.Length>300000, "Nuonuo assets");
            foreach (var take in PawCompanion.NuoFiles)
                using(var stream=assembly.GetManifestResourceStream("Nuonuo"+take+".wav"))
                    Check(stream!=null && stream.Length>25000,"Nuonuo take "+take);
            foreach (var name in DoroVoice.Sounds)
                using(var stream=assembly.GetManifestResourceStream(name+".wav"))
                    Check(stream!=null && stream.Length>28000,"Doro speech "+name);
            foreach (var name in PhoebeVoice.Sounds)
                using (var stream=assembly.GetManifestResourceStream(name+".wav"))
                    Check(stream!=null && stream.Length>40000, "Missing speech "+name);
            foreach (var name in Effects.Names)
                using (var stream = assembly.GetManifestResourceStream(name + ".wav"))
                    Check(stream != null && stream.Length > 44, "Audio " + name);
            using (var audio = new Effects(true))
            {
                audio.SetVolume(35);
                int t = 0;
                foreach (var state in new[] { "stretch", "idle", "spinFall", "roll", "pet", "sleep" })
                    audio.Step(state, ++t, false, 0, false);
                for (int i = 1; i <= 3; i++) audio.Step("idle", ++t, false, i, false);
                audio.Step("meow", ++t, false, 0, true);
                audio.Step("idle", ++t, true, 0, true);
                Check(audio.Tested.SetEquals(Effects.Names), "Cue dispatch");
                audio.SetVolume(0);
                audio.Tested.Clear();
                audio.Step("pet", ++t, false, 0, false);
                Check(audio.Tested.Count == 0, "Muted");
            }
        }

        private static unsafe long Pixels(LayeredSurface surface)
        {
            int w = surface.Width, count = 0;
            int* pixel = (int*)surface.Pixels;
            long hash = 0;
            for (int y = 0; y < w; y++)
                for (int x = 0; x < w; x++)
                {
                    int value = pixel[y*w+x];
                    if ((uint)value >> 24 <= 80) continue;
                    Check(x > 0 && y > 0 && x < w-1 && y < w-1, "Clipped character");
                    count++;
                    hash = unchecked(hash * 31 + value);
                }
            Check(count > 320, "Empty frame");
            rendered++;
            return hash;
        }

        private static void VerifyActions()
        {
            var area = new Rectangle(-1920,-1080,3840,2160);
            var snap = new MouseSnapshot { CursorX = -450, CursorY = -350 };
            var s = new CatState { SoundEnabled = false };
            var colors = new HashSet<long>();
            double now = 0;
            using (var paw = new PawCompanion())
            {
                foreach (float unit in new float[] { .75f, 1.0f, 1.35f, 2.7f })
                using (var dib = new LayeredSurface(PawCompanion.CanvasSide(unit), PawCompanion.CanvasSide(unit)))
                {
                    for (int id = 0; id < PawCompanion.Names.Length - (int)CatCoat.PawBlack; id++)
                    {
                        s.Coat = CatCoat.PawBlack + id;
                        paw.Reset();
                        paw.Preview(CatAction.Sit);
                        for (int i = 0; i < 30; i++) paw.Step(s, snap, area, unit, now += .02, .02, false, false);
                        Point at = paw.RenderDesktop(dib, s);
                        Check(Math.Abs(at.X + dib.Width*.5 - snap.CursorX) < unit*60 &&
                            Math.Abs(at.Y + dib.Height*.7 - snap.CursorY) < unit*60, "Virtual desktop origin");
                        long color = Pixels(dib);
                        if (unit == 1) colors.Add(color);
                        Check(paw.ActionName == "sit", "Resting pose");
                        for (int i = 0; i < Commands.Length; i++)
                        {
                            paw.Preview(PawCompanion.Actions[i]);
                            int hits = 0;
                            for (int frame = 0; frame < 36; frame++)
                            {
                                paw.Step(s, snap, area, unit, now += .02, .02, false, false);
                                if (frame == 1) Check(paw.ActionName == Commands[i], "Preview " + Commands[i] + " got " + paw.ActionName);
                                if (paw.Animal.hit != 0 && i < 3)
                                {
                                    hits++;
                                    Check(paw.Animal.hit == i+1, "Wrong paw");
                                }
                                if (frame != 9 && frame != 16 && frame != 28) continue;
                                s.ShowBones = frame == 28;
                                paw.RenderDesktop(dib,s);
                                Pixels(dib);
                                s.ShowBones = false;
                            }
                            if (i < 3) Check(hits == 1, "Missing or duplicate hit");
                        }
                    }
                }
            }
            Check(colors.Count == 11, "Coat uniqueness");
        }

        private static void VerifyMovement()
        {
            foreach (CatCoat coat in new[] { CatCoat.PawWhite, CatCoat.Doro3D, CatCoat.Phoebe3D, CatCoat.Nuonuo3D, CatCoat.Songbao3D })
            using (var paw = new PawCompanion())
            {
                var s = new CatState { Coat = coat };
                var area = new Rectangle(0,0,1920,1080);
                var snap = new MouseSnapshot { CursorX = 250, CursorY = 450 };
                double time = 0;
                Action tick = delegate { paw.Step(s, snap, area, 1, time += .016, .016, false, false); };
                for (int i = 0; i < 230; i++) tick();
                Check(paw.ActionName == "sit", "Sit");
                double cx = paw.Animal.x, cy = paw.Animal.y;
                for (int i = 0; i < 65; i++)
                {
                    snap.CursorX = (float)(cx + 15 * Math.Sin(i * .19));
                    snap.CursorY = (float)cy - 36;
                    tick();
                }
                Check(paw.ActionName == "pet" && paw.Animal.pose.hearts > 0, "Stroking");
                Check(Math.Abs(paw.Animal.x-cx) < .5 && Math.Abs(paw.Animal.y-cy) < .5, "Sliding on pet");
                snap.CursorX = 1600;
                bool ran = false;
                for (int i = 0; i < 220; i++) { tick(); ran |= paw.ActionName == "run"; }
                Check(ran && Math.Abs(paw.Animal.x - snap.CursorX) < 95, "Pursuit");
                for (int i = 0; i < 1260; i++) tick();
                Check(paw.ActionName == "sleep", "Sleep: " + paw.ActionName);
                snap.CursorX += 4;
                tick();
                Check(paw.ActionName == "sleep", "Nudge");
                snap.CursorX -= 200;
                tick();
                Check(paw.ActionName == "wake", "Wake up");
                paw.Reset();
                snap.IsDragging = true;
                for (int i = 0; i < 40; i++) tick();
                Check(paw.Animal.ball && paw.Animal.pose.stretch > .5, "Yarn");
                snap.IsDragging = false;
                snap.ScrollDelta = 120;
                tick();
                Check(paw.ActionName == "roll" && !paw.Animal.ball, "Wheel");
                snap.ScrollDelta = 0;
                s.Mode = FollowMode.Sticky;
                paw.Reset();
                for (int i = 0; i < 90; i++) tick();
                Check(Math.Abs(paw.Animal.x-snap.CursorX-26)<1 && Math.Abs(paw.Animal.y-snap.CursorY-24)<1, "Sticky");
            }
        }

        private sealed class TestLayer : Form
        {
            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.Style = NativeMethods.WS_POPUP;
                    cp.ExStyle |= NativeMethods.WS_EX_LAYERED | NativeMethods.WS_EX_NOACTIVATE |
                        NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TRANSPARENT;
                    return cp;
                }
            }
        }

        private static void VerifyDoro()
        {
            var settings = new CatState { Coat = CatCoat.Doro3D, SoundEnabled = false };
            var snap = new MouseSnapshot { CursorX = 150, CursorY = 225 };
            double now = 0;
            using (var paw = new PawCompanion())
            using (var dib = new LayeredSurface(224,224))
            using (var form = new SettingsPopupForm(settings, paw, () => true, () => false,
                c => settings.Coat=c, delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},paw.Preview,delegate{}))
            {
                form.Location = new Point(-10000,-10000);
                form.Opacity = 0;
                form.TopMost = false;
                form.Show();
                Action tick = delegate {
                    paw.Step(settings, snap, PawCompanion.StageArea, 1, now += 1.0/60, 1.0/60, true, false);
                };
                tick();
                foreach (var commands in new[] { Commands, new string[] { "idle", "walk", "run", "sit", "lieDown", "wake", "pet" } })
                {
                    int index = 0;
                    foreach (Button button in form.Controls)
                    {
                        if (!button.Visible || !button.AccessibleName.StartsWith("试玩")) continue;
                        button.PerformClick();
                        for(int n=0;n<10;n++) tick();
                        if (commands[index]=="stretch") Check(button.Text=="推橘子", "Doro drag button");
                        Check(paw.ActionName == commands[index], "Preview mismatch " + button.Text + " got " + paw.ActionName);
                        paw.RenderDesktop(dib, settings);
                        Pixels(dib);
                        index++;
                    }
                    Check(index == commands.Length, "Doro buttons");
                    foreach (Button button in form.Controls)
                        if (button.Visible && (button.Text=="动作和语音" || button.Text=="返回互动")) button.PerformClick();
                }
                foreach (Button button in form.Controls)
                    if (button.Visible && button.Text == "转一圈") button.PerformClick();
                var angles = new HashSet<int>();
                for (int n = 0; n < 186; n++)
                {
                    tick();
                    angles.Add((int)((paw.RenderPose.yaw - paw.Animal.pose.yaw)*12/Math.PI));
                    if(n % 3 != 0) continue;
                    paw.RenderDesktop(dib, settings);
                    Pixels(dib);
                }
                Check(angles.Count >= 24 && paw.RenderPose.yaw == paw.Animal.pose.yaw, "Turn and return");
                using (var win = new TestLayer())
                {
                    Check(dib.Present(win.Handle, -10000,-10000), "Win32 Doro layer");
                    settings.Coat = CatCoat.PawSiamese;
                    paw.Reset();
                    tick();
                    paw.RenderDesktop(dib,settings);
                    Check(dib.Present(win.Handle, -10000,-10000), "Win32 cat layer");
                }
                form.Hide();
            }
        }

        // Independent drivers get identical mouse samples and RNG seeds. Compare the complete
        // blended animation first and then the upright skin's ground and prop contacts.
        private static void CompareMotion()
        {
            int pairs = 0;
            var black = new CatState { Coat = CatCoat.PawBlack, SoundEnabled=false };
            var doro = new CatState { Coat = CatCoat.Doro3D, SoundEnabled=false };
            var phoebe = new CatState { Coat=CatCoat.Phoebe3D, SoundEnabled=false };
            var nuo = new CatState { Coat=CatCoat.Nuonuo3D, SoundEnabled=false };
            var area = new Rectangle(-1000, 0, 2400, 1200);
            var actions = new HashSet<string>();
            using (var catModel = new Cat(2))
            using (var doroModel = new Cat(2))
            using (var phoebeModel = new Cat(2))
            using (var nuoModel = new Cat(2))
            using (var dib = new LayeredSurface(224,224))
            using (var alt = new LayeredSurface(224,224))
            using (var g = Graphics.FromImage(dib.Bitmap))
            using (var other = Graphics.FromImage(alt.Bitmap))
            foreach (int rate in new[]{30,60,120})
            using (var a = new PawCompanion(36))
            using (var b = new PawCompanion(36))
            using (var c = new PawCompanion(36))
            using (var d = new PawCompanion(36))
            {
                double time = 0, dt = 1.0/rate;
                Action<MouseSnapshot,bool> frame = delegate(MouseSnapshot input, bool render)
                {
                    time += dt;
                    a.Step(black,input,area,1,time,dt,false,false);
                    b.Step(doro,input,area,1,time,dt,false,false);
                    c.Step(phoebe,input,area,1,time,dt,false,false);
                    d.Step(nuo,input,area,1,time,dt,false,false);
                    Check(b.Animal.pose.Equals(d.Animal.pose),"Nuonuo motion drift");
                    Check(b.Animal.pose.Equals(c.Animal.pose), "Phoebe motion drift");
                    if (!doroModel.CheckJoint(b.RenderPose,Cat.Doro,time) ||
                        !phoebeModel.CheckJoint(c.RenderPose,Cat.Phoebe,time) ||
                        !nuoModel.CheckJoint(d.RenderPose,Cat.Nuonuo,time))
                        throw new InvalidDataException("Detached joint "+b.ActionName+" at "+rate+" fps / "+time);
                    Check(a.ActionName==b.ActionName && a.Animal.hit==b.Animal.hit && a.Animal.voice==b.Animal.voice &&
                        a.Animal.ball==b.Animal.ball && a.Animal.x==b.Animal.x && a.Animal.y==b.Animal.y &&
                        a.Animal.pose.Equals(b.Animal.pose), "Motion drift at " + rate + "fps / " + time);
                    actions.Add(a.ActionName);
                    pairs++;
                    if(!render) return;
                    g.Clear(Color.Transparent); other.Clear(Color.Transparent);
                    catModel.DrawDirect(dib.Pixels,224,g,112,157,1,black.FurIndex,a.RenderPose,time);
                    doroModel.DrawDirect(alt.Pixels,224,other,112,157,1,doro.FurIndex,b.RenderPose,time);
                    Check(doroModel.BipedReady(b.ActionName), "Biped geometry " + b.ActionName);
                    Check(Pixels(dib)!=Pixels(alt),"Missing skin variation");
                };
                for(int i=0;i<rate*7;i++)
                {
                    var m = new MouseSnapshot { CursorX=-600+(float)(Math.Min(i*dt,2.2)*570),
                        CursorY=350+(float)(120*Math.Sin(4*Math.Min(2.2,i*dt))) };
                    m.LeftClicked=i==rate*3;
                    m.RightClicked=i==rate*4;
                    m.MiddleClicked=i==rate*5;
                    m.IsDragging=i>rate*5.6 && i<rate*6.35;
                    m.ScrollDelta=i==rate*6+rate/2?120:0;
                    frame(m, i%(rate/3)==0);
                }
                var snap=new MouseSnapshot { CursorX=654, CursorY=420 };
                foreach (var action in new[] {CatAction.Idle,CatAction.Walk,CatAction.Run,CatAction.Sit,
                    CatAction.LeftClick,CatAction.RightClick,CatAction.MiddleClick,CatAction.Drag,CatAction.Pounce,
                    CatAction.ShakeGently,CatAction.ShakeHard,CatAction.Scroll,CatAction.Meow,CatAction.Wash,
                    CatAction.Scratch,CatAction.Butterfly,CatAction.Knead,CatAction.Pet,CatAction.Load,CatAction.LieDown,
                    CatAction.Sleep,CatAction.WakeUp})
                {
                    a.Preview(action); b.Preview(action); c.Preview(action); d.Preview(action);
                    int count=action==CatAction.ShakeHard ? 4*rate : action==CatAction.Pounce ? rate : 2*rate;
                    for (int i=0;i<count;i++) frame(snap,i%(rate/3)==0 || (i==rate/8 && CatState.IsClick(action)));
                }
            }
            foreach(string command in Commands) Check(actions.Contains(command),"Missing action " + command);
            Console.WriteLine("PASS - shared gait and gesture timing, " + (3*pairs) +
                " Doro/Phoebe/Nuonuo neck checks at 30, 60 and 120 fps");
        }

        private static void VerifyMandarin()
        {
            var area = new Rectangle(0,0,1920,1080);
            var input = new MouseSnapshot { CursorY=540 };
            using(var pawn = new PawCompanion(261))
            using(var surface = new LayeredSurface(336,336))
            {
                double clock=0;
                foreach(var coat in new[]{CatCoat.Doro3D,CatCoat.PawBlack,CatCoat.Doro3D})
                {
                    var state = new CatState { Coat=coat, SoundEnabled=false };
                    pawn.Reset();
                    int rotating=0, fruit=0, leaves=0, yarn=0;
                    double previous=0;
                    for (int n=0;n<156;n++)
                    {
                        input.CursorX=1280-Math.Min(n,116)*4;
                        input.LeftDown=input.IsDragging=n<116;
                        pawn.Step(state,input,area,1.5f,clock+=1.0/60,1.0/60,false,false);
                        if (n%3!=0) continue;
                        pawn.RenderDesktop(surface,state);
                        Pixels(surface);
                        Cat model=pawn.TestedModel;
                        if(n>26 && n<114)
                        {
                            Check(pawn.Animal.ball && model.VisibleProp,"Lost toy");
                            if (Math.Abs(model.FruitRoll-previous)>.01) rotating++;
                            previous=model.FruitRoll;
                            if(model.VisibleOrange)fruit++;
                            if(model.VisibleLeaf)leaves++;
                            if(model.VisibleYarn)yarn++;
                        }
                        if(n>140) Check(!model.VisibleProp && !pawn.Animal.ball && model.FruitRoll==0, "Release");
                    }
                    if(state.IsDoro3D) Check(fruit>20 && leaves>0 && rotating>18 && yarn==0,"Orange, leaf and rotation");
                    else Check(yarn>20 && fruit==0 && leaves==0 && rotating==0,"Cat keeps yarn");
                }
            }
            Console.WriteLine("PASS - Doro orange and leaf, rolling, release, black yarn, switch back");
        }

        private static void VerifyPhoebe()
        {
            double now = 0;
            var s = new CatState { Coat=CatCoat.Phoebe3D };
            var snap = new MouseSnapshot { CursorX=159, CursorY=220 };
            using (var host=new Panel { Size=new Size(1400,1112) })
            using (var paw=new PawCompanion(74))
            using (var form=new SettingsPopupForm(s, paw, () => true, () => false, c => s.Coat=c,
                delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},paw.Preview,delegate{}))
            using (var dib=new LayeredSurface(224,224))
            {
                form.TopMost=false;
                form.TopLevel=false;
                host.Controls.Add(form);
                host.CreateControl();
                form.Visible=true;
                var fx=paw.UseSilentAudio();
                Action tick=delegate {
                    paw.Step(s,snap,PawCompanion.StageArea,1,now+=1.0/60,1.0/60,true,true);
                };
                tick();
                foreach(Button b in form.Controls)
                    if(b.Text=="动作和语音") b.PerformClick();
                int count=0;
                foreach(Button b in form.Controls)
                {
                    if(!b.Visible || !b.AccessibleName.StartsWith("点播")) continue;
                    foreach(Button other in form.Controls)
                        if(other.Visible && b!=other)Check(!b.Bounds.IntersectsWith(other.Bounds),"Voice overlap");
                    fx.Tested.Clear();
                    b.PerformClick();
                    var clip=PhoebeVoice.Get(count++);
                    bool open=false,closed=false;
                    for(int frame=0;frame<94;frame++)
                    {
                        tick();
                        var pose=paw.RenderPose;
                        if(frame==8)Check(pose.words==b.Text && pose.words==clip.title,"Voice label");
                        open|=pose.mouth>.42;
                        closed|=frame>4 && frame<clip.seconds*60 && pose.mouth<.22;
                        if(frame%9==3)
                        {
                            paw.RenderDesktop(dib,s); Pixels(dib);
                        }
                    }
                    Check(fx.Tested.SetEquals(new[]{clip.sound}) && open && closed &&
                        paw.RenderPose.words==null,"Playback or mouth "+clip.title);
                }
                Check(count==3,"All voice buttons");
                foreach (var action in new[]{CatAction.Meow,CatAction.MiddleClick,CatAction.Drag})
                {
                    paw.Reset();
                    fx.Tested.Clear();
                    paw.Preview(action);
                    for(int frame=0;frame<45;frame++)tick();
                    int id=action==CatAction.Meow?0:action==CatAction.MiddleClick?1:2;
                    Check(fx.Tested.SetEquals(new[]{PhoebeVoice.Sounds[id]}),"Gesture voice "+action);
                    paw.RenderDesktop(dib,s);
                    if(action==CatAction.Drag)
                        Check(paw.TestedModel.VisibleSnow && !paw.TestedModel.VisibleLeaf &&
                            !paw.TestedModel.VisibleYarn && !paw.TestedModel.VisibleOrange,"Snowball");
                }
                paw.Reset();
                fx.Tested.Clear();
                paw.Preview(CatAction.Pet);
                for(int frame=0;frame<50;frame++)tick();
                Check(fx.Tested.Count==0 && paw.RenderPose.words==null && paw.RenderPose.hearts>0,"Silent pet");
                s.SoundEnabled=false;
                fx.Tested.Clear();
                paw.Preview(CatAction.PhoebeWow);
                for(int frame=0;frame<16;frame++)tick();
                Check(fx.Tested.Count==0 && paw.RenderPose.words==PhoebeVoice.Titles[0],"Muted captions");
                paw.Reset();
                s.Coat=CatCoat.Doro3D;
                form.RefreshUi();
                tick();
                Check(paw.RenderPose.words==null && !paw.Animal.ball,"Voice reset");
                foreach(Button b in form.Controls)
                    Check(!b.Visible || !b.AccessibleName.StartsWith("点播") || Array.IndexOf(DoroVoice.Titles,b.Text)>=0,"Voice menu leak");
            }
            Console.WriteLine("PASS - Phoebe preview, lip timing, gesture voices, mute, snowball and switching");
        }

        private static void VerifyDoroVoices()
        {
            foreach (var coat in new[]{CatCoat.Doro,CatCoat.Doro3D})
            using (var paw=new PawCompanion(261))
            using (var host=new Panel { Size=new Size(1400,1112) })
            {
                var s=new CatState { Coat=coat, SoundEnabled=true, OnStage=true };
                s.InitializeAt(150,221);
                var fx=paw.UseSilentAudio();
                int meows=0;
                s.OnMeowRequested+=delegate {meows++;};
                double now=0;
                var mouse=new MouseSnapshot{CursorX=143,CursorY=220};
                Action tick=delegate {
                    now+=1.0/60;
                    if(s.Is3D)paw.Step(s,mouse,PawCompanion.StageArea,1,now,1.0/60,true,true);
                    else {s.Update(1/60f,mouse);paw.StepClassicDoro(s,now,true);}
                };
                Action<CatAction> demo=delegate(CatAction a) {
                    if(s.Is3D)paw.Preview(a);else s.TriggerDemoAction(a);
                };
                Func<string> words=()=>s.Is3D?paw.RenderPose.words:s.DoroWords;
                Func<double> mouth=()=>s.Is3D?paw.RenderPose.mouth:s.DoroMouth;
                using (var form=new SettingsPopupForm(s,paw,()=>true,()=>false,c=>s.Coat=c,
                    delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},demo,delegate{}))
                {
                    form.TopMost=false;form.TopLevel=false;
                    host.Controls.Add(form);host.CreateControl();form.Visible=true;
                    tick();
                    foreach(Button tile in form.Controls)
                        if(tile.Visible && tile.Text=="动作和语音")tile.PerformClick();
                    int count=0;
                    for(int pass=0;pass<2;pass++)
                    foreach(Button tile in form.Controls)
                    {
                        if(!tile.Visible || !tile.AccessibleName.StartsWith("点播"))continue;
                        int index=count++%3;
                        var cue=DoroVoice.Get(index,pass!=0);
                        Check(tile.Text==cue.title,"Wrong labels "+coat);
                        fx.Tested.Clear();
                        tile.PerformClick();
                        bool open=false,closed=false;
                        for(int n=0;n<114;n++)
                        {
                            tick();
                            if(n==6)Check(words()==cue.title,"Missing speech "+coat);
                            open|=mouth()>.38;
                            closed|=n>1 && n<cue.seconds*60 && mouth()<.2;
                        }
                        Check(open && closed && words()==null && fx.Tested.SetEquals(new[]{cue.sound}),
                            "Voice, mouth or duplicate effect "+coat+" "+cue.sound+" ["+string.Join(",",fx.Tested)+"]");
                    }
                    Check(count==6,"All Doro buttons");
                    foreach(var trigger in new[]{"middle","rapid","volume","orange"})
                    {
                        paw.Reset();
                        fx.Tested.Clear();
                        if(trigger=="orange" && !s.Is3D)demo(CatAction.DoroOrange);
                        for(int n=0;n<120;n++)
                        {
                            mouse.MiddleClicked=n==0 && trigger=="middle";
                            mouse.LeftClicked=trigger=="rapid" && n<25 && n%5==0;
                            mouse.VolumePressed=trigger=="volume" && n==0;
                            mouse.IsDragging=trigger=="orange" && s.Is3D && n<74;
                            tick();
                        }
                        bool called=trigger=="middle"?fx.Tested.Contains("DoroCheer"):
                            trigger=="orange"?fx.Tested.Contains("DoroOrange")||fx.Tested.Contains("DoroSoft"):
                            fx.Tested.Contains("DoroHello")||fx.Tested.Contains("DoroReply");
                        Check(called && meows==0 && !fx.Tested.Contains("meow"),"Doro trigger "+coat+" "+trigger);
                    }
                    s.SoundEnabled=false;
                    fx.Tested.Clear();
                    demo(CatAction.DoroCheer);tick();
                    Check(words()==DoroVoice.Titles[1] && fx.Tested.Count==0,"Muted Doro");
                    paw.Reset();
                    s.Coat=CatCoat.PawBlack;form.RefreshUi();tick();
                    Check(paw.RenderPose.words==null,"Doro caption after switch");
                    foreach(Button b in form.Controls)
                        Check(!b.Visible||!b.AccessibleName.StartsWith("点播"),"Doro menu after switch");
                }
            }
            Console.WriteLine("PASS - both Doros, 5 recordings, gesture cues, muting, captions and switching");
        }

        private static void VerifyUpgradeProfiles()
        {
            var temp = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "CatCursor-" + Guid.NewGuid().ToString("N")));
            string main = Path.Combine(temp.FullName, "settings.ini");
            string preview = Path.Combine(temp.FullName, "settings-songbao.ini");
            try
            {
                var state = new CatState();
                SettingsStore.LoadProfile(state, main);
                Check(state.IsSongbao, "New profile");
                const string original = "Coat=Songbao3D\nMode=Sticky\nScale=1.35\nSound=0";
                File.WriteAllText(preview, original);
                SettingsStore.LoadProfile(state, main);
                Check(state.IsSongbao && state.Mode==FollowMode.Sticky && state.Scale==1.35f && !state.SoundEnabled,
                    "Songbao preview fallback");
                File.WriteAllText(main, "Coat=Nuonuo3D\nMode=Companion\nScale=0.75\nSound=1");
                SettingsStore.LoadProfile(state, main);
                Check(state.IsNuonuo && state.Mode==FollowMode.Companion && state.Scale==.75f && state.SoundEnabled,
                    "Main profile priority");
                Check(File.ReadAllText(preview)==original, "Preview settings overwritten");
            }
            finally
            {
                File.Delete(main); File.Delete(preview); temp.Delete();
            }
        }

        private static void VerifySongbao(string exe)
        {
            var app=Assembly.Load(File.ReadAllBytes(exe));
            var s=new CatState {Coat=CatCoat.Songbao3D, SoundEnabled=true};
            var snap=new MouseSnapshot {CursorX=144,CursorY=220};
            double now=0;
            using(var host=new Panel { Size=new Size(1440,1140) })
            using(var paw=new PawCompanion(502))
            using(var form=new SettingsPopupForm(s,paw,()=>true,()=>false,c=>s.Coat=c,delegate{},delegate{},delegate{},
                delegate{},delegate{},delegate{},delegate{},paw.Preview,delegate{}))
            using(var dib=new LayeredSurface(224,224))
            {
                var fx=paw.UseSilentAudio();
                form.TopMost=false;form.TopLevel=false;host.Controls.Add(form);
                host.CreateControl();form.Visible=true;form.LayoutForScale(1.5f);
                Action tick=delegate {
                    paw.Step(s,snap,PawCompanion.StageArea,1,now+=1.0/60,1.0/60,true,true);
                };
                Action<string> capture=delegate(string name) {
                    var dir=Environment.GetEnvironmentVariable("CAT_SONGBAO_QA");
                    if(string.IsNullOrEmpty(dir))return;
                    using(var bmp=new Bitmap(form.Width,form.Height))
                    {
                        form.DrawToBitmap(bmp,form.ClientRectangle);
                        bmp.Save(Path.Combine(dir,name+".png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                };
                for(int i=0;i<55;i++)tick();
                capture("panel");
                foreach(Button b in form.Controls)if(b.Text=="动作和语音")b.PerformClick();
                int group=0;
                foreach(Button b in form.Controls)
                {
                    if(!b.Visible || !b.AccessibleName.StartsWith("点播松宝"))continue;
                    Check(b.Text==SongbaoVoice.Titles[group],"Songbao context");
                    for(int index=0;index<3;index++)
                    {
                        var voice=SongbaoVoice.Get(group,index);
                        using(var stream=app.GetManifestResourceStream(voice.sound+".wav"))
                            Check(stream!=null && stream.Length==voice.pcm.Length && voice.seconds>.45 && voice.seconds<2.35,"Songbao PCM");
                        fx.Tested.Clear();b.PerformClick();
                        bool moving=false,sticker=false;
                        for(int frame=0;frame<142;frame++)
                        {
                            tick();var pose=paw.RenderPose;
                            moving|=pose.mouth>.26;
                            sticker|=pose.sticker>.2;
                            if(frame==24 && group==1 && index==0)capture("sticker");
                            if(frame%24==0){paw.RenderDesktop(dib,s); Pixels(dib);}
                        }
                        Check(fx.Tested.SetEquals(new[]{voice.sound}) && moving && sticker==(group==1)
                              && paw.RenderPose.sticker==0, "Songbao reply "+voice.sound);
                    }
                    group++;
                }
                Check(group==5,"Songbao reply buttons");
                // Leave the shared panel open while switching from five groups
                // to ten individual recordings and then back to Songbao.
                s.Coat=CatCoat.Nuonuo3D; paw.Reset(); form.RefreshUi(); tick();
                foreach(Button b in form.Controls)
                    if(b.Visible && b.Text=="10 段原声") b.PerformClick();
                int takes=0;
                foreach(Button b in form.Controls)
                {
                    if(!b.Visible)continue;
                    if(b.AccessibleName.StartsWith("糯糯原声 "))takes++;
                    Check(!b.AccessibleName.StartsWith("点播松宝"),"Songbao tab leaked");
                }
                Check(takes==10,"Nuonuo take buttons after Songbao");
                capture("nuonuo");
                s.Coat=CatCoat.Songbao3D; paw.Reset(); form.RefreshUi(); tick();
                foreach(Button b in form.Controls)
                    Check(!b.Visible || !b.AccessibleName.StartsWith("糯糯原声 "),"Nuonuo tab leaked");
                fx.Tested.Clear();
                paw.Preview(CatAction.Drag);
                for(int i=0;i<33;i++)tick();
                paw.RenderDesktop(dib,s);Pixels(dib);
                Check(paw.TestedModel.VisibleProp && fx.Tested.Contains("Songbao51"),"Cone");
                capture("pinecone");
                paw.Reset();fx.Tested.Clear();tick();
                snap.MiddleClicked=true;tick();snap.MiddleClicked=false;
                for(int i=0;i<29;i++)tick();
                Check(paw.RenderPose.sticker>0 && fx.Tested.SetEquals(new[]{"Songbao21"}),"Middle click");
                for(int i=0;i<45;i++){snap.MiddleClicked=i%9==0;tick();}
                Check(fx.Tested.Count==1,"Songbao repeated sounds");
                snap.MiddleClicked=false;
                s.SoundEnabled=false;fx.Tested.Clear();paw.Preview(CatAction.SongSticker);
                for(int i=0;i<29;i++)tick();
                Check(fx.Tested.Count==0 && paw.RenderPose.sticker>0,"Quiet reward");
                s.Coat=CatCoat.PawWhite;tick();
                Check(paw.RenderPose.sticker==0,"Songbao reward leaked");
                s.Coat=CatCoat.Songbao3D;paw.Reset();paw.Preview(CatAction.Turn);
                bool away=false;
                for(int i=0;i<188;i++)
                {
                    tick();away|=Math.Cos(paw.RenderPose.yaw)<-.96;
                    if(i%7==0){paw.RenderDesktop(dib,s);Pixels(dib);}
                }
                Check(away,"Songbao missing rear");
                var watch=System.Diagnostics.Stopwatch.StartNew();
                for(int i=0;i<100;i++){tick();paw.RenderDesktop(dib,s);}
                Console.WriteLine("PASS - Songbao, 15 embedded short replies, panel, mouth, sticker, middle, mute, throttle, cone and turn. DIB ms/frame: "+
                    (watch.Elapsed.TotalMilliseconds/100).ToString("F2"));
            }
        }

        private static void VerifyNuonuo()
        {
            var s=new CatState {Coat=CatCoat.Nuonuo3D,SoundEnabled=true};
            var mouse=new MouseSnapshot {CursorX=159,CursorY=220};
            double now=0;
            using(var a=new PawCompanion(21))
            using(var m=new Cat(2))
            using(var dib=new LayeredSurface(224,224))
            {
                var fx=a.UseSilentAudio();
                Check(m.CheckNuoArt(dib),"Nuonuo front art, boots or dark rear seams");
                Action tick=delegate {a.Step(s,mouse,PawCompanion.StageArea,1,now+=1.0/60,1.0/60,true,true);};
                tick();
                a.Preview(CatAction.NuoTurn);
                bool rear=false,cry=false,voice=false,lip=false;
                for(int n=0;n<385;n++)
                {
                    tick();
                    var pose=a.RenderPose;
                    Check(m.CheckJoint(pose,Cat.Nuonuo,now),"Nuonuo neck in turn");
                    rear|=Math.Cos(pose.yaw)<-.99;
                    cry|=pose.tears>.9 && Math.Abs(pose.yaw)<.12;
                    voice|=pose.words=="糯糯——";
                    lip|=pose.mouth>.38;
                    if(n%9==0){a.RenderDesktop(dib,s);Pixels(dib);}
                }
                Check(rear && cry && voice && lip && fx.Tested.SetEquals(new[]{"NuonuoLong"}),"Nuonuo turn or voice");
                a.Preview(CatAction.NuoDance);
                for(int i=0;i<25;i++)tick();
                Check(Math.Abs(a.RenderPose.sway)>.1,"Nuonuo sway");
                fx.Tested.Clear();
                a.Preview(CatAction.Drag);
                for(int i=0;i<37;i++)tick();
                a.RenderDesktop(dib,s);Pixels(dib);
                Check(a.TestedModel.HasRemote && fx.Tested.Count==0,"Nuonuo remote");
                s.SoundEnabled=false;
                a.Preview(CatAction.NuoCall);tick();
                Check(fx.Tested.Count==0 && a.RenderPose.words=="糯糯","Nuonuo muted");
                a.Reset();
                s.Coat=CatCoat.Phoebe3D;tick();
                Check(a.RenderPose.words==null && a.RenderPose.tears==0,"No Nuonuo carryover");
            }
            using(var host=new Panel{Size=new Size(1400,1112)})
            using(var player=new PawCompanion(24))
            using(var form=new SettingsPopupForm(s,player,()=>true,()=>false,c=>s.Coat=c,
                delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},player.Preview,delegate{}))
            {
                s.Coat=CatCoat.Nuonuo3D;s.SoundEnabled=true;
                form.TopLevel=false;form.TopMost=false;host.Controls.Add(form);host.CreateControl();
                form.Visible=true;form.RefreshUi();
                var fx=player.UseSilentAudio();
                Action tick=delegate{player.Step(s,mouse,PawCompanion.StageArea,1,now+=1/60.0,1/60.0,true,true);};
                tick();
                foreach(Button tile in form.Controls)
                    if(tile.Visible && tile.Text=="10 段原声")tile.PerformClick();
                int count=0;
                foreach(Button tile in form.Controls)
                {
                    if(!tile.Visible||!tile.AccessibleName.StartsWith("糯糯原声 "))continue;
                    foreach(Control other in form.Controls)
                        if(other.Visible && tile!=other)Check(!other.Bounds.IntersectsWith(tile.Bounds),"Take overlap");
                    tile.PerformClick();tick();
                    var clip=PawCompanion.NuoClip(count++);
                    Check(fx.Tested.Contains(clip.sound) && player.RenderPose.words==clip.title,"Take mismatch "+tile.Text);
                }
                Check(count==10 && fx.Tested.Count==10,"All Nuonuo previews");
                for(int i=0;i<10;i++)
                {
                    fx.Tested.Clear();player.Preview(CatAction.NuoCall);tick();
                    Check(fx.Tested.SetEquals(new[]{PawCompanion.NuoClip(i).sound}),"Cycle "+i);
                }
                foreach(var demo in new[]{CatAction.NuoDance,CatAction.MiddleClick,CatAction.Scratch,CatAction.Pet})
                {
                    player.Reset();fx.Tested.Clear();player.Preview(demo);
                    for(int n=0;n<74;n++)tick();
                    string expected=demo==CatAction.NuoDance?"Bright":demo==CatAction.MiddleClick?"Excited":
                        demo==CatAction.Scratch?"Ask":"Gentle";
                    Check(fx.Tested.SetEquals(new[]{"Nuonuo"+expected}),"Nuonuo gesture "+demo);
                }
                player.Reset();s.Coat=CatCoat.Phoebe3D;form.RefreshUi();tick();
                foreach(Button tile in form.Controls)
                    Check(!tile.Visible || !tile.AccessibleName.StartsWith("糯糯原声 "),"Nuonuo UI leak");
            }
            Console.WriteLine("PASS - 10 Nuonuo voices, manual selection, cycle, gestures, mute, switch, tears, remote");
        }

        private static void VerifyPanel()
        {
            var s = new CatState();
            // A top-level window can be limited by the runner's virtual monitor.
            // Exercise the full requested DPI even when it exceeds the work area.
            using (var host = new Panel { Size = new Size(1400, 1112) })
            using (var paw = new PawCompanion())
            using (var form = new SettingsPopupForm(s, paw, () => true, () => false, c => s.Coat=c,
                delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},delegate{},paw.Preview,delegate{}))
            {
                form.TopMost = false;
                form.TopLevel = false;
                host.Controls.Add(form);
                host.CreateControl();
                form.Visible = true;
                foreach (float scale in new[] { 1f, 1.25f, 1.5f, 2f })
                {
                    form.LayoutForScale(scale);
                    Size expected = new Size((int)Math.Round(700*scale), (int)Math.Round(556*scale));
                    // Form.SetBoundsCore clamps even a child to MaxWindowTrackSize.
                    // Only when the monitor imposes that limit, resize the offscreen
                    // child directly and drop the clip region created at the smaller size.
                    Size limit = SystemInformation.MaxWindowTrackSize;
                    if (expected.Width > limit.Width || expected.Height > limit.Height)
                    {
                        const uint keepZOrder = 0x0004;
                        Check(NativeMethods.SetWindowPos(form.Handle, IntPtr.Zero, 0, 0,
                            expected.Width, expected.Height, keepZOrder | NativeMethods.SWP_NOMOVE |
                            NativeMethods.SWP_NOACTIVATE), "Resize offscreen panel");
                        form.Region = null;
                    }
                    Check(form.ClientSize == expected, "Panel size " + form.ClientSize +
                        " at " + scale + "x, expected " + expected);
                    foreach (CatCoat coat in new[] { CatCoat.Doro3D, CatCoat.Phoebe3D, CatCoat.Nuonuo3D, CatCoat.Songbao3D, CatCoat.Doro, CatCoat.Black, CatCoat.Frog, CatCoat.PawCalico })
                    {
                        s.Coat = coat;
                        form.RefreshUi();
                        int actions = 0;
                        foreach (Control tile in form.Controls)
                        {
                            if (!tile.Visible) continue;
                            Check(form.ClientRectangle.Contains(tile.Bounds), "Panel bounds " + tile.Text + " " + tile.Bounds + " in " + form.ClientRectangle + " at " + scale + "x");
                            foreach (Control b in form.Controls)
                                if (b.Visible && tile != b) Check(!b.Bounds.IntersectsWith(tile.Bounds), "Overlap " + tile.Text);
                            if (tile.AccessibleName.StartsWith("试玩")) actions++;
                            if (tile.Text=="推橘子" || tile.Text=="毛线球" || tile.Text=="推雪球")
                                Check(tile.Text==(s.IsPhoebe ? "推雪球" : s.IsDoro3D ? "推橘子" : "毛线球"), "Stale drag label");
                        }
                        Check(actions == (s.Is3D ? 15 : 10), "Action count");
                        using (var image = new Bitmap(form.Width,form.Height))
                            form.DrawToBitmap(image, form.ClientRectangle);
                    }
                }
                form.Hide();
            }
        }
    }
}

namespace CatCursorWin.Paw
{
    internal sealed partial class Cat
    {
        internal bool VisibleProp { get { return yarnRadius>0; } }
        internal bool HasRemote { get { return Array.IndexOf(parts,NuonuoMesh.Control)>=0; } }

        internal bool CheckNuoArt(LayeredSurface dib)
        {
            var rest=Posture.Stand();
            rest.biped=DoroPose.Rest();
            using(var g=Graphics.FromImage(dib.Bitmap))
            {
                DrawDirect(dib.Pixels,dib.Width,g,112,157,1,Nuonuo,rest,0);
                int eyes=0,shoes=0;
                for(int i=0;i<parts.Length;i++)
                {
                    int c=pixels[i], r=c>>16&255, green=c>>8&255, blue=c&255;
                    if(parts[i]==NuonuoMesh.Shoe && r<100 && green<85)shoes++;
                    if(parts[i]==NuonuoMesh.Skin && r>150 && r>green+45 && blue>green+17)eyes++;
                }
                if(shoes<20 || eyes<12)return false;
                rest.yaw=Math.PI;
                DrawDirect(dib.Pixels,dib.Width,g,112,157,1,Nuonuo,rest,0);
                for(int i=0;i<parts.Length;i++)
                    if(parts[i]>=NuonuoMesh.Crown && parts[i]<=NuonuoMesh.CurlB &&
                        ((pixels[i]>>8)&255)<85)return false;
                return true;
            }
        }
        internal bool VisibleLeaf { get { return Array.IndexOf(parts,(byte)FruitLeaf)>=0; } }
        internal bool VisibleOrange { get { return CountToyPixels(Doro)>20; } }
        internal bool VisibleYarn { get { return CountToyPixels(0)>20; } }
        internal bool VisibleSnow { get { return CountToyPixels(Phoebe)>20; } }
        private int CountToyPixels(int toy)
        {
            int count=0;
            for(int i=0;i<parts.Length;i++)
            {
                if (parts[i]!=Yarn)continue;
                int r=pixels[i]>>16&255,g=pixels[i]>>8&255,b=pixels[i]&255;
                if(toy==Doro && r>190 && g>60 && g>b+30) count++;
                if(toy==0 && r>160 && r>g+30 && b>g+30) count++;
                if(toy==Phoebe && b>222 && g>182 && g>r+5 && b>g+5) count++;
            }
            return count;
        }

        // Intersect a horizontal plane with a closed ring mesh. Count ray
        // crossings in XZ; hair or an arm in front cannot conceal a gap here.
        static bool ContainsJoint(DoroMesh.Solid part,V point)
        {
            const int ring=DoroMesh.Ring;
            for(int row=1;row<part.rows;row++)
            {
                int lo=(row-1)*ring, hi=row*ring;
                double top=part.points[lo].y, bottom=part.points[hi].y;
                if(point.y>top || point.y<bottom || top<=bottom)continue;
                double t=(top-point.y)/(top-bottom);
                bool inside=false;
                V prev=V.Mix(part.points[hi-1],part.points[hi+ring-1],t);
                for(int i=0;i<ring;i++)
                {
                    V next=V.Mix(part.points[lo+i],part.points[hi+i],t);
                    if((prev.z>point.z)!=(next.z>point.z) &&
                        point.x<prev.x+(next.x-prev.x)*(point.z-prev.z)/(next.z-prev.z))
                        inside=!inside;
                    prev=next;
                }
                return inside;
            }
            return false;
        }

        internal bool CheckJoint(Posture pose,int type,double time)
        {
            p=pose; coat=type; beat=time;
            SolveDoro();
            var skin=coat==Nuonuo?NuonuoMesh.Parts[0]:coat==Doro ? DoroMesh.Parts[0] : PhoebeMesh.Parts[0];
            V local=face.Inverse(neckJoint-head);
            if(!ContainsJoint(skin,local) || Math.Abs(local.x)>.01)return false;
            V root=torso.Inverse(neckJoint-chest);
            if(coat==Doro)
            {
                if((root-V.Y*2).Length>9.3)return false;
            }
            else if(coat==Nuonuo)
            {
                double t=(neckJoint-chest).Dot(hips-chest)/(hips-chest).Squared;
                root.y=35.2-17.8*t;
                if(!ContainsJoint(Array.Find(NuonuoMesh.Parts,part=>part.part==NuonuoMesh.Shirt),root))return false;
            }
            else
            {
                double t=(neckJoint-chest).Dot(hips-chest)/(hips-chest).Squared;
                root.y=(184-326-98*t)*PhoebeMesh.Unit;
                var coatMesh=Array.Find(PhoebeMesh.Parts,part => part.part==PhoebeMesh.Coat);
                if(!ContainsJoint(coatMesh,root))return false;
            }
            if(p.biped.scratch>.95 && p.biped.carry<.01)
            {
                V hand=face.Inverse(paws[0]-head);
                if(hand.x<19 || hand.x>28 || hand.y>0 || hand.y<-14)return false;
            }
            return true;
        }

        internal bool CheckBun()
        {
            // Transform the same points on the actual bun into camera space.
            // Neither yaw nor the hair/ear animation may repaint the surface.
            coat=Doro;
            var bun=Array.Find(DoroMesh.Parts,b=>b.part==DoroMesh.Flower);
            if(bun.bone!=4)return false;
            var initial=new int[bun.points.Length];
            int pink=0;
            for(int n=0;n<72;n++)
            {
                p=Posture.Stand();
                p.yaw=Ease.Tau*n/72;
                p.look=new V(.24*Math.Sin(n),.21*Math.Cos(n),.14*Math.Sin(n*.7));
                p.tiltTip=Math.Sin(n*.4);p.earL=Math.Cos(n*.6);
                SolveDoro();
                for(int k=0;k<bun.points.Length;k++)
                {
                    V xyz=head+face.Transform(bun.points[k]);
                    int c=DoroPigment(w*40+60,xyz.x,xyz.y,xyz.z,DoroMesh.Flower,0);
                    if(n==0)
                    {
                        initial[k]=c;
                        int r=(c>>16)&255,g=(c>>8)&255;
                        if(r<125 || r<=g)return false;
                        if(r>206) pink++;
                    }
                    else if(Math.Abs(((c>>16)&255)-((initial[k]>>16)&255))>1)return false;
                }
            }
            return pink>initial.Length*.60;
        }

        internal bool BipedReady(string state)
        {
            if(!p.biped.active || coat!=Doro) return false;
            if(head.Squared>30000 || double.IsNaN(head.Squared))return false;
            for(int i=0;i<4;i++)
            {
                if (double.IsNaN(paws[i].Squared) || paws[i].Squared>25000) return false;
                if (paws[i].y>0.01) return false;
            }
            if(state=="idle" && p.biped.crouch<.01 && Math.Abs(p.roll)<.001 && Math.Abs(p.pitch)<.001 &&
                Math.Abs(p.biped.bob)<.001 && p.offset.Squared<.001 && p.biped.carry<.01 && p.biped.shoulders.y>34.8)
            {
                if(paws[2].y < -7 || paws[3].y < -7 || chest.y>=hips.y) return false;
            }
            if(state=="stretch" && p.stretch>.87)
            {
                if(yarnRadius<9 || (paws[0]-yarnPos).Length>18 || (paws[1]-yarnPos).Length>18)return false;
            }
            return true;
        }
    }
}
