using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VsFluid;
public static class PolishChecks
{
    static readonly List<string> results=new();
    static IEnumerable<T> Children<T>(DependencyObject root) where T:DependencyObject { if(root is T match)yield return match;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)foreach(var child in Children<T>(VisualTreeHelper.GetChild(root,i)))yield return child; }
    static void Check(bool condition,string name){if(!condition)throw new Exception(name);results.Add("PASS "+name);}
    static Button Button(Window window,string label)=>Children<Button>(window).First(b=>System.Windows.Automation.AutomationProperties.GetName(b)==label || b.Content?.ToString()==label);
    static void Click(Button button){Check(button.IsEnabled,"Enabled: "+button.ToolTip);button.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));}
    static void Modal(MainWindow owner,string name,Action<Window> check)
    {
        Exception? failure=null;var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};
        timer.Tick+=(_,_)=>{var dialog=Application.Current.Windows.OfType<Window>().FirstOrDefault(w=>w!=owner);if(dialog is null)return;timer.Stop();try{check(dialog);}catch(Exception e){failure=e;}finally{if(dialog.IsVisible)dialog.Close();}};
        timer.Start();typeof(MainWindow).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)!.Invoke(owner,null);timer.Stop();if(failure!=null)throw failure;
    }
    static async Task CheckScrolling()
    {
        var content = new Border { Width=100, Height=100 };
        var viewer = new ScrollViewer { Content=content, VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Auto };
        var host = new Window { Content=viewer, Width=360, Height=260, Left=-20000, Top=-20000, ShowInTaskbar=false };
        host.Show();
        try
        {
            await Task.Delay(100);
            var bars = Children<System.Windows.Controls.Primitives.ScrollBar>(viewer).ToArray();
            var vertical=bars.Single(b=>b.Orientation==Orientation.Vertical);
            var horizontal=bars.Single(b=>b.Orientation==Orientation.Horizontal);
            Check(!vertical.IsVisible && !horizontal.IsVisible,"No bars when content fits");
            content.Height=1200;
            content.Width=800;
            host.UpdateLayout();
            await Task.Delay(120);
            Check(vertical.IsVisible && horizontal.IsVisible && horizontal.ActualWidth>200 && vertical.ActualHeight>150,"Overflow creates full-length tracks on both axes");
            bool autoHide=(bool)typeof(App).Assembly.GetType("VsFluid.SmartScrollbars")!.GetProperty("AutoHide",BindingFlags.NonPublic|BindingFlags.Static)!.GetValue(null)!;
            Check(vertical.Opacity==(autoHide ? 0 : 1),"Initial opacity follows Windows accessibility preference");
            double width=viewer.ViewportWidth, height=viewer.ViewportHeight;
            viewer.ScrollToVerticalOffset(120);
            await Task.Delay(180);
            Check(vertical.Value>0 && vertical.Opacity>0.9,"Scrolling reveals vertical thumb");
            Check(horizontal.Opacity==(autoHide ? 0 : 1),"Idle axis stays independent");
            await Task.Delay(430);
            viewer.ScrollToVerticalOffset(240);
            viewer.ScrollToHorizontalOffset(90);
            await Task.Delay(600);
            Check(vertical.Opacity>0.9 && horizontal.Opacity>0.9,"Further scrolling renews both thumbs");
            await Task.Delay(750);
            Check(vertical.Opacity==(autoHide ? 0 : 1) && horizontal.Opacity==vertical.Opacity,"Idle thumbs settle after scrolling");
            Check(viewer.ViewportWidth==width && viewer.ViewportHeight==height,"Fading causes no layout shift");
            content.Width=content.Height=80;
            host.UpdateLayout();
            Check(!vertical.IsVisible && !horizontal.IsVisible,"Both tracks collapse when overflow ends");
        }
        finally { host.Close(); }
    }

    public static async Task Run(MainWindow window,string output)
    {
        try
        {
            await CheckScrolling();
            var strip=(StackPanel)typeof(MainWindow).GetField("strip",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(window)!;
            var page = window.Tabs[0];
            var target = App.Preferences.Bookmarks[0];
            var setIcon = typeof(BrowserTab).GetMethod("SetIcon", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var urlProperty = typeof(BrowserTab).GetProperty(nameof(BrowserTab.Url))!;
            var pixels = Enumerable.Repeat(unchecked((int)0xff2587ab), 32 * 32).ToArray();
            var icon = BitmapSource.Create(32, 32, 96, 96, PixelFormats.Bgra32, null, pixels, 128);
            icon.Freeze();
            var agent = window.NewTab(new AgentSession());
            urlProperty.SetValue(agent, target.Url);
            var original = target.Thumbnail;
            setIcon.Invoke(agent, new object?[] { icon });
            Check(target.Thumbnail == original, "Agent favicon stays private");
            window.CloseTab(agent);
            var active = window.Selected;
            var header = strip.Children[0];
            urlProperty.SetValue(page, target.Url);
            setIcon.Invoke(page, new object?[] { icon });
            window.UpdateLayout();
            Check(window.Selected == active && strip.Children[0] == header && Children<Image>(header).Any(i => i.Source == icon), "Background tab updates its existing header");
            var saved = System.Text.Json.JsonSerializer.Deserialize<Preferences>(File.ReadAllText(Path.Combine(App.DataPath,"preferences.json")))!;
            Check(saved.Bookmarks[0].Icon is { PixelWidth: 32, IsFrozen: true }, "Personal bookmark favicon survives preferences reload");
            Check(Children<Image>(window.Selected!.Surface).Any(i => i.Source == icon), "Open Start Page receives bookmark icon");
            setIcon.Invoke(page, new object?[] { null });
            Check(Children<FluidMark>(header).Any(), "Missing favicon restores logo");
            Check(new Bookmark("Invalid","https://example.org/"){Thumbnail="!!"}.Icon == null, "Malformed bookmark icon ignored");
            urlProperty.SetValue(page, "");
            target.Thumbnail = original;
            App.SavePreferences();
            var scroll=(ScrollViewer)typeof(MainWindow).GetField("tabScroll",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(window)!;
            foreach(int count in new[]{1,2,4})
            {
                while(window.Tabs.Count>count)window.CloseTab(window.Tabs.Last());while(window.Tabs.Count<count)window.NewTab();window.UpdateLayout();await Task.Delay(50);
                var last=(FrameworkElement)strip.Children[strip.Children.Count-1];var right=last.TranslatePoint(new Point(last.ActualWidth,0),scroll).X;
                Check(Math.Abs(scroll.ActualWidth-right)<5,"Tab strip ends beside + with "+count+" tabs");
                var closeTab=Children<Button>(last).First();
                var label=Children<TextBlock>(last).Last();
                var width=label.ActualWidth;
                Check(closeTab.Visibility==Visibility.Hidden,"Idle tab hides close control at count "+count);
                last.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=Mouse.MouseEnterEvent});
                window.UpdateLayout();
                var corner=closeTab.TranslatePoint(new Point(),last);
                Check(closeTab.IsVisible && corner.Y>=4 && last.ActualWidth-corner.X-closeTab.ActualWidth>=4 &&
                    last.ActualHeight-corner.Y-closeTab.ActualHeight>=4 && label.ActualWidth==width,"Hover shows inset close control without moving title at count "+count);
                if(count==4) VisualAudit.Capture(window,"tab-hover");
                last.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=Mouse.MouseLeaveEvent});
                Check(!closeTab.IsVisible,"Leaving tab hides close control at count "+count);
            }
            Modal(window,"Settings",dialog=>{
                var choices=Children<RadioButton>(dialog).ToArray();Check(choices.Length==8,"All three appearances and five search engines visible");
                foreach(var choice in choices){choice.IsChecked=true;Check(choice.IsChecked==true,"Select "+choice.Content);}
                choices.First(c=>c.Content?.ToString()=="Light").IsChecked=true;choices.First(c=>c.Content?.ToString()=="Bing").IsChecked=true;Click(Button(dialog,"Save preferences"));
            });
            Check(App.Preferences.Appearance=="Light" && App.Preferences.Search=="Bing" && !App.Dark,"Save applies both settings");
            Modal(window,"Settings",dialog=>{Children<RadioButton>(dialog).First(c=>c.Content?.ToString()=="Dark").IsChecked=true;Click(Button(dialog,"Cancel"));});
            Check(App.Preferences.Appearance=="Light" && !App.Dark,"Cancel discards preference changes");
            Modal(window,"Settings",dialog=>{Children<RadioButton>(dialog).First(c=>c.Content?.ToString()=="Dark").IsChecked=true;Children<RadioButton>(dialog).First(c=>c.Content?.ToString()=="DuckDuckGo").IsChecked=true;Click(Button(dialog,"Save preferences"));});
            Check(Button(window,"Settings (Ctrl+,)").IsVisible,"Settings gear visible");
            Modal(window,"OpenUpdates",dialog=>{
                Check(Button(dialog,"Check for updates").IsVisible,"Updates opens directly");
                VisualAudit.Capture(dialog,"updates");
                Check(!Children<TextBox>(dialog).Any(t=>t.IsVisible),"Updates shows no source editor");
                Check(!Children<TextBlock>(dialog).Any(t=>t.IsVisible && t.Text.Contains("feed",StringComparison.OrdinalIgnoreCase)),"Updates hides feed instructions");
                Click(Button(dialog,"Notifications"));
                VisualAudit.Capture(dialog,"settings-notifications");
                Click(Button(dialog,"History"));
                VisualAudit.Capture(dialog,"settings-history");
                Check(Button(dialog,"Clear saved suggestions").IsVisible,"History controls reachable");
                Click(Button(dialog,"General"));
                Check(Children<RadioButton>(dialog).Any(t=>t.IsVisible),"Return to General");
                Click(Button(dialog,"Cancel"));
            });
            var service=typeof(App).Assembly.GetType("VsFluid.Updates")!;
            var parse=service.GetMethod("Parse",BindingFlags.Static|BindingFlags.NonPublic)!;
            var manifest=new Uri("https://releases.example.invalid/windows.json");
            var bytes=System.Text.Encoding.UTF8.GetBytes("test fixture");
            var checksum=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
            object? Release(string version,string host="releases.example.invalid")=>parse.Invoke(null,new object[]{manifest,
                System.Text.Json.JsonSerializer.Serialize(new {version,package="https://"+host+"/app.msix",sha256=checksum})});
            Check(Release("0.0.1")==null && Release("99.0.0")!=null,"Ignore old build and recognize newer release");
            try { Release("99.0.0","other.example.invalid"); throw new Exception("Unexpected package origin accepted"); }
            catch(TargetInvocationException ex) when(ex.InnerException is InvalidDataException){Check(true,"Reject cross-origin package");}
            var verify=service.GetMethod("VerifyAndSave",BindingFlags.Static|BindingFlags.NonPublic)!;
            string targetFile=Path.Combine(output,"integrity-test.bin");
            Task Stage(byte[] data)=>(Task)verify.Invoke(null,new object[]{new MemoryStream(data),targetFile,checksum,CancellationToken.None,null!})!;
            await Stage(bytes);
            try { await Stage(new byte[]{1}); throw new Exception("Checksum mismatch accepted"); }
            catch(InvalidDataException){Check(File.ReadAllBytes(targetFile).SequenceEqual(bytes) && !Directory.EnumerateFiles(output,"*.part").Any(),"Corrupt package discarded and previous file preserved");}
            File.Delete(targetFile);
            var packageCheck=service.GetMethod("CheckPackage",BindingFlags.Static|BindingFlags.NonPublic)!;
            void InspectPackage(string name,string version,bool signed,bool accepted)
            {
                using var data=new MemoryStream();
                using(var archive=new System.IO.Compression.ZipArchive(data,System.IO.Compression.ZipArchiveMode.Create,true))
                {
                    if(signed) archive.CreateEntry("AppxSignature.p7x");
                    using var writer=new StreamWriter(archive.CreateEntry("AppxManifest.xml").Open());
                    writer.Write($"<Package xmlns='urn:test'><Identity Name='{name}' Version='{version}' Publisher='CN=Vainsoft' ProcessorArchitecture='x64'/></Package>");
                }
                data.Position=0;
                try { packageCheck.Invoke(null,new object[]{data,"2.0.0"}); Check(accepted,"Matching VSAS package metadata"); }
                catch(TargetInvocationException ex) when(!accepted && ex.InnerException is InvalidDataException)
                { Check(true,$"Invalid VSAS package rejected ({name}, {version}, signature entry {signed})"); }
            }
            InspectPackage("Vainsoft.vsFluid","2.0.0.0",true,true);
            InspectPackage("Other.App","2.0.0.0",true,false);
            InspectPackage("Vainsoft.vsFluid","1.0.0.0",true,false);
            InspectPackage("Vainsoft.vsFluid","2.0.0.0",false,false);
            string? originalVsas=Environment.GetEnvironmentVariable("VSFLUID_VSAS_FEED");
            string? originalFeed=Environment.GetEnvironmentVariable("VSFLUID_UPDATE_FEED");
            try
            {
                Environment.SetEnvironmentVariable("VSFLUID_UPDATE_FEED",null);
                Environment.SetEnvironmentVariable("VSFLUID_VSAS_FEED",manifest.AbsoluteUri);
                Modal(window,"OpenUpdates",dialog=>{
                    Check(Button(dialog,"Check for updates").IsEnabled,"Managed VSAS feed enables manual checks");
                    Check(!Children<TextBox>(dialog).Any(t=>t.IsVisible) && !Children<TextBlock>(dialog).Any(t=>t.Text.Contains(manifest.Host)),"Managed URL stays hidden");
                    Check(Children<TextBlock>(dialog).Any(t=>t.Text=="VSAS updates"),"VSAS source identified in Settings");
                    VisualAudit.Capture(dialog,"vsas");
                    Click(Button(dialog,"Cancel"));
                });
                Environment.SetEnvironmentVariable("VSFLUID_UPDATE_FEED","https://override.example.invalid/feed");
                Check((string?)service.GetProperty("Feed",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)=="https://override.example.invalid/feed","Explicit update override takes priority");
            }
            finally
            {
                Environment.SetEnvironmentVariable("VSFLUID_VSAS_FEED",originalVsas);
                Environment.SetEnvironmentVariable("VSFLUID_UPDATE_FEED",originalFeed);
            }
            int bookmarks=App.Preferences.Bookmarks.Count;
            Modal(window,"AddBookmark",dialog=>{
                var fields=Children<TextBox>(dialog).ToArray();var add=Button(dialog,"Add bookmark");Check(!add.IsEnabled,"Empty bookmark cannot be saved");fields[0].Text="Visual test";fields[1].Text="javascript:alert(1)";Check(!add.IsEnabled,"Unsafe bookmark remains disabled");fields[1].Text="https://example.com/";Check(add.IsEnabled,"Valid bookmark enables save");Click(add);
            });
            Check(App.Preferences.Bookmarks.Count==bookmarks+1,"Bookmark saved once");App.Preferences.Bookmarks.RemoveAll(b=>b.Name=="Visual test");App.SavePreferences();window.RefreshTheme();
            Modal(window,"SearchTabs",dialog=>{var field=Children<TextBox>(dialog).First();var list=Children<ListBox>(dialog).First();field.Text="nothing-matches-this-title";Check(list.Items.Count==0,"Tab search empty state");field.Text="Start";Check(list.Items.Count==window.Tabs.Count,"Tab search restores matching pages");});
            Modal(window,"About",dialog=>VisualAudit.Capture(dialog,"about"));
            foreach(var method in new[]{"More","More-light","ShowBookmarks"})
            {
                Ui.Theme(method!="More-light");
                typeof(MainWindow).GetMethod(method.Split('-')[0],BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(window,null);await Task.Delay(100);
                var menu=PresentationSource.CurrentSources.OfType<PresentationSource>().SelectMany(p=>p.RootVisual is null?Array.Empty<ContextMenu>():Children<ContextMenu>(p.RootVisual)).FirstOrDefault(m=>m.IsOpen);
                Check(menu!=null,"Open "+method+" menu"); if(menu!=null){
                    if(method.StartsWith("More"))
                    {
                        var labels=Children<TextBlock>(menu).Where(t=>t.Text.Length>0).ToArray();
                        Check(labels.Any(t=>t.Text=="Settings") && labels.Any(t=>t.Text=="Ctrl+,"),method+" renders labels and shortcuts");
                        double L(Brush brush)
                        {
                            var c=((SolidColorBrush)brush).Color;
                            return .2126*c.ScR+.7152*c.ScG+.0722*c.ScB;
                        }
                        foreach(var surface in new[]{menu.Background,(Brush)menu.FindResource("MenuHighlight")})
                        {
                            var bg=L(surface);
                            Check(labels.All(t=>(Math.Max(bg,L(t.Foreground))+.05)/(Math.Min(bg,L(t.Foreground))+.05)>=4.5),method+" readable on "+surface);
                        }
                    }
                    var bitmap=new RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth),(int)Math.Ceiling(menu.ActualHeight),96,96,PixelFormats.Pbgra32);bitmap.Render(menu);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var file=File.Create(Path.Combine(output,method+".png")))png.Save(file);menu.IsOpen=false;}
            }
            var maximize=Button(window,"Maximize");Click(maximize);await Task.Delay(150);Check(window.WindowState==WindowState.Maximized,"Maximize command");Click(maximize);await Task.Delay(150);Check(window.WindowState==WindowState.Normal,"Restore command");Click(Button(window,"Minimize"));await Task.Delay(150);Check(window.WindowState==WindowState.Minimized,"Minimize command");window.WindowState=WindowState.Normal;await Task.Delay(100);
            var other=new MainWindow{ShowInTaskbar=false,Left=-20000,Top=-20000};other.Show();await Task.Delay(50);Click(Button(other,"Close window"));Check(!Application.Current.Windows.OfType<Window>().Contains(other),"Close button closes only its window");
            var tasks=new TasksWindow{ShowInTaskbar=false,Left=-20000,Top=-20000};tasks.Show();
            var reviews=new VsFluid.Core.ReviewSet();typeof(TasksWindow).GetField("reviews",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(tasks,reviews);typeof(TasksWindow).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(tasks,true);
            typeof(TasksWindow).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)!.Invoke(tasks,null);tasks.UpdateLayout();
            Click(Button(tasks,"Accept"));tasks.UpdateLayout();Click(Button(tasks,"Deny"));tasks.UpdateLayout();
            while(!reviews.Complete){Click(Button(tasks,"Accept"));tasks.UpdateLayout();}
            Check(reviews.Accepted("Rae")&&!reviews.Accepted("Ivo"),"Individual review preserves accepted and denied groups");Check(Button(tasks,"Save HTML…").IsEnabled,"Completed review enables export");VisualAudit.Capture(tasks,"task-complete");
            void Prompt(Window owner,Action open,string name)
            {
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(150)};timer.Tick+=(_,_)=>{var dialog=Application.Current.Windows.OfType<Window>().FirstOrDefault(w=>w.Owner==owner);if(dialog==null)return;timer.Stop();VisualAudit.Capture(dialog,name);dialog.Close();};timer.Start();open();timer.Stop();
            }
            Prompt(tasks,()=>Click(Button(tasks,"Clear")),"clear-review");Check(reviews.Complete,"Cancelling clear keeps review results");
            Prompt(tasks,()=>Click(Button(tasks,"Try the Studio demo  →")),"restart-review");Check(reviews.Accepted("Rae")&&!reviews.Accepted("Ivo"),"Cancelling restart keeps decisions");tasks.Close();
            var bar = (Border)typeof(MainWindow).GetProperty("Permissions", BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(window)!;
            var answers = new List<bool>();
            void Ask(BrowserTab tab, string kind = "Microphone")
            {
                bar.GetType().GetMethod("Ask", BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(bar,
                    new object[] { tab, "https://vsher.vainsoft.io/test?query=1", kind, new Action<bool>(answers.Add) });
                window.UpdateLayout();
            }
            var requesting = window.Selected!;
            var validTarget=typeof(BrowserTab).GetMethod("ValidPopoutTarget",BindingFlags.NonPublic|BindingFlags.Static)!;
            bool ValidTarget(string url)=>(bool)validTarget.Invoke(null,new object[]{url})!;
            Check(ValidTarget("") && ValidTarget("about:blank") && ValidTarget("https://example.org/desktop"),"Allow blank and web popout targets");
            Check(!ValidTarget("file:///test") && !ValidTarget("javascript:void(0)") && !ValidTarget("https://user@example.org/"),"Reject local, script and credential-bearing popout URLs");
            Ask(requesting,"Popups");
            Check(Children<TextBlock>(bar).Any(t=>t.Text=="Open a pop-up window?"),"Automatic popouts request site consent");
            Click(Button(window,"Block"));
            Ask(requesting,"Popups");
            Click(Button(window,"Allow once"));
            Check(answers.SequenceEqual(new[]{false,true}) && !bar.IsVisible,"Block or allow a single popout");
            answers.Clear();
            Ask(requesting);
            Check(bar.IsVisible && Children<TextBlock>(bar).Any(t=>t.Text=="https://vsher.vainsoft.io"), "Show only the requesting origin");
            Check(answers.Count==0 && Application.Current.Windows.Count==1,"Inline request opens no dialog");
            VisualAudit.Capture(window,"microphone-dark");
            Ui.Theme(false);
            window.Width=780;
            window.UpdateLayout();
            VisualAudit.Capture(window,"microphone-light");
            Check(Button(window,"Allow once").IsVisible && bar.ActualHeight < 120,"Minimum-width controls fit");
            Ui.Theme(true);
            window.Width=1180;
            Ask(requesting, "Camera");
            Click(Button(window,"Allow once"));
            Check(answers.SequenceEqual(new[]{true}) && bar.IsVisible,"Only the microphone request was allowed");
            Click(Button(window,"Block"));
            Check(answers.SequenceEqual(new[]{true,false}) && !bar.IsVisible,"Queued camera request blocked");
            Ask(requesting);
            Click(Button(window,"Dismiss permission request"));
            Check(answers.Count==3 && !answers.Last(),"Dismiss declines request");
            Ask(requesting);
            var plus=Button(window,"New tab (Ctrl+T)");
            plus.Focus();
            Click(plus);
            var nextTab=window.Selected!;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(Keyboard.FocusedElement is TextBox editor && System.Windows.Automation.AutomationProperties.GetName(editor)=="Website address or search","Plus button focuses the address bar");
            Check(!bar.IsVisible && answers.Count==4 && !answers.Last(),"Switching tabs declines request");
            Ask(requesting);
            Check(!bar.IsVisible && answers.Count==5 && !answers.Last(),"Background tab denied");
            Ask(nextTab);
            typeof(BrowserTab).GetProperty("Generation")!.SetValue(nextTab,nextTab.Generation+1);
            Click(Button(window,"Allow once"));
            Check(!bar.IsVisible && answers.Count==6 && !answers.Last(),"Stale document denied");
            Ask(nextTab);
            window.CloseTab(nextTab);
            Check(answers.Count==7 && !answers.Last() && !bar.IsVisible,"Closing requesting tab declines request");
            var privateTab=window.NewTab(new AgentSession());
            Ask(privateTab);
            Check(answers.Count==8 && !answers.Last() && !bar.IsVisible,"Agent denied without a prompt");
            window.CloseTab(privateTab);
            var source = window.Selected!;
            Ask(source, "Notifications");
            Check(Button(window, "Always allow").IsVisible, "Notifications explicitly request persistent access");
            VisualAudit.Capture(window,"site-notifications");
            Click(Button(window, "Block"));
            Check(!answers.Last() && !bar.IsVisible,"Block notification request");
            var deliver = typeof(MainWindow).Assembly.GetType("VsFluid.SiteNotifications")!.GetMethod("Deliver",BindingFlags.NonPublic|BindingFlags.Static)!;
            int shown=0, clicked=0, dismissed=0;
            Action? activate=null;
            Func<string,string,string,Action,Action,IDisposable> display=(host,title,body,open,dismiss) =>
            {
                Check(host=="example.org" && body=="Hello", "Windows alert receives origin and clean content");
                activate=open;
                return new MemoryStream();
            };
            Action Send(BrowserTab tab,string origin) => (Action)deliver.Invoke(null,new object[]{tab,origin,"test","Message","Hello\n",
                new Action(()=>shown++), new Action(()=>clicked++), new Action(()=>dismissed++),display})!;
            urlProperty.SetValue(source, "https://example.org/page");
            Send(source,"https://other.example.org");
            Check(shown==0 && dismissed==1,"Reject unrelated origin");
            var hiddenTab=window.NewTab(new AgentSession());
            urlProperty.SetValue(hiddenTab,"https://example.org/page");
            Send(hiddenTab,"https://example.org");
            Check(shown==0 && dismissed==2,"Agent cannot deliver Windows alerts");
            Send(source,"https://example.org");
            var oldClick=activate!;
            Send(source,"https://example.org");
            oldClick();
            Check(shown==2 && dismissed==3 && clicked==0,"Replacing tag invalidates old click");
            activate!();
            Check(window.Selected==source && clicked==1 && dismissed==4,"Click focuses source and closes once");
            var closeNotice=Send(source,"https://example.org");
            closeNotice();
            activate!();
            Check(clicked==1 && dismissed==5,"Dismissed alert cannot activate");
            const BindingFlags instance = BindingFlags.NonPublic | BindingFlags.Instance;
            var property = typeof(BrowserTab).GetProperty("Attention", instance)!;
            var activity = property.PropertyType;
            var bell = (Button)typeof(MainWindow).GetProperty("AttentionBell",instance)!.GetValue(window)!;
            void Signal(BrowserTab item,string method,params object[] values) =>
                activity.GetMethod(method,instance)!.Invoke(property.GetValue(item),values);
            int Count(BrowserTab item) => (int)activity.GetProperty("Count",instance)!.GetValue(property.GetValue(item))!;
            string Total() => Children<TextBlock>((StackPanel)bell.Content).Last().Text.Trim();
            Signal(hiddenTab,"Title","(4) Inbox");
            Signal(source,"Message","https://unrelated.example/","vsfluid:badge:8");
            Check(Count(hiddenTab)==0 && Count(source)==0,"Ignore agents and mismatched badge origins");
            Signal(source,"Title","(7) Updates");
            Check(Count(source)==7 && Total()=="7" && window.TaskbarItemInfo?.Overlay!=null,"Title count reaches bell and taskbar");
            var duplicate = window.NewTab();
            urlProperty.SetValue(duplicate,"https://example.org/inbox");
            Signal(duplicate,"Message",duplicate.Url,"vsfluid:badge:4");
            Check(Total()=="7","Duplicate origin counts only its highest badge");
            var second = new MainWindow{ShowInTaskbar=false,Left=-20000,Top=-20000};
            second.Show();
            var remote = second.Selected!;
            urlProperty.SetValue(remote,"https://second.example/");
            Signal(remote,"Message",remote.Url,"vsfluid:badge:-1");
            Check(Total()=="8" && Count(remote)==-1,"Dot adds one across windows");
            Signal(source,"Toggle");
            Check(Total()=="5","Muted tab drops out of global count");
            Signal(source,"Toggle");
            Signal(duplicate,"Message",duplicate.Url,"vsfluid:badge:100");
            Check(Total()=="99+","Large counts cap at 99+");
            window.Width=780;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            window.UpdateLayout();
            var selectedHeader = (FrameworkElement)strip.Children[window.Tabs.IndexOf(duplicate)];
            var badgeMark = Children<TextBlock>(selectedHeader).First(t => t.Text == "99+");
            var badgeLeft = badgeMark.TranslatePoint(new Point(0,0),scroll).X;
            Check(badgeMark.IsVisible && badgeLeft >= 0 && badgeLeft + badgeMark.ActualWidth <= scroll.ActualWidth, "Selected unread badge stays inside narrow strip");
            VisualAudit.Capture(window,"smart-badges");
            Signal(duplicate,"Message",duplicate.Url,"vsfluid:badge:0");
            Signal(duplicate,"Title","(12) Inbox");
            Check(Total()=="8","Explicit clear wins over title");
            second.Close();
            Check(Total()=="7","Closing window removes activity");
            Signal(source,"Reset");
            Check(!bell.IsVisible && window.TaskbarItemInfo?.Overlay==null,"Navigation reset clears badge and overlay");
            var gate=activity.GetMethod("CanAlert",BindingFlags.Static|BindingFlags.NonPublic)!;
            bool Allowed(string origin,long now)=>(bool)gate.Invoke(null,new object[]{origin,now})!;
            Check(Allowed("a",0) && !Allowed("a",29999) && Allowed("b",29999) && Allowed("a",30000),"Independent 30 second site cooldowns");
            if (Environment.GetCommandLineArgs().Contains("--silent-probe"))
            {
                App.Preferences.SmartAlerts=true;
                try
                {
                    urlProperty.SetValue(source,"https://vsfluid-test.invalid/");
                    Signal(source,"Title","(1) Local test");
                    var alerts=(System.Collections.ICollection)typeof(App).Assembly.GetType("VsFluid.SilentAlert")!
                        .GetField("active",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
                    Check(Count(source)==1 && window.Selected!=source,"Background test badge ready");
                    var inline = Children<Button>(window).FirstOrDefault(b=>b.ToolTip?.ToString()=="Open site activity");
                    Check(alerts.Count==1,inline==null ? "Windows accepted silent alert" : "In-browser fallback shown");
                    if (inline!=null)
                    {
                        Click(inline);
                        Check(window.Selected==source && alerts.Count==0,"Fallback focuses correct tab and dismisses");
                        window.Select(duplicate);
                        Signal(source,"Reset");
                        urlProperty.SetValue(source,"https://other-test.invalid/");
                        Signal(source,"Title","(2) Test");
                        Check(alerts.Count==1,"Second origin delivered");
                    }
                    Signal(source,"Reset");
                    Check(alerts.Count==0,"Navigation retracts silent alert");
                }
                finally { App.Preferences.SmartAlerts=false; }
            }
            window.CloseTab(duplicate);
            window.Width=1180;
            window.CloseTab(hiddenTab);
            urlProperty.SetValue(source, "");
            using var cancellation=new CancellationTokenSource();App.Server.SetEnabled(true);
            var session=new AgentSession{Name="Visual review client"};var consent=(Task<bool>)typeof(AgentServer).GetMethod("Consent",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(App.Server,new object[]{session,cancellation.Token})!;
            await Task.Delay(100);var prompt=Application.Current.Windows.OfType<Window>().First(w=>w.Title=="Allow agent workspace access?");VisualAudit.Capture(prompt,"consent");cancellation.Cancel();Check(!await consent,"Consent cancellation never grants access");App.Server.SetEnabled(false);
        }
        catch(Exception e){results.Add("FAIL "+e);Environment.ExitCode=1;}
        finally{File.WriteAllLines(Path.Combine(output,"interaction-checks.txt"),results);}
    }
}














