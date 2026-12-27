using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VsFluid;

static class HistoryChecks
{
    [DllImport("winsqlite3")] static extern int sqlite3_open16([MarshalAs(UnmanagedType.LPWStr)] string file, out IntPtr db);
    [DllImport("winsqlite3")] static extern int sqlite3_exec(IntPtr db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, IntPtr callback, IntPtr state, IntPtr error);
    [DllImport("winsqlite3")] static extern int sqlite3_close(IntPtr db);

    public static void Seed(string output)
    {
        var root = Path.GetFullPath(Path.Combine(output,"fixture-"+Guid.NewGuid().ToString("N")));
        Environment.SetEnvironmentVariable("VSFLUID_DATA_DIR",root);
        var profile=Directory.CreateDirectory(Path.Combine(root,"Personal","EBWebView","WV2Profile_personal"));
        if(sqlite3_open16(Path.Combine(profile.FullName,"History"),out var db)!=0) throw new Exception("fixture open");
        try
        {
            var now=DateTime.UtcNow.AddHours(-1).ToFileTimeUtc()/10;
            var privateVisit = new UriBuilder("https://private.example/") { UserName = "fixture", Password = Guid.NewGuid().ToString("N") };
            var sql=$"""
                CREATE TABLE urls(url TEXT,title TEXT,visit_count INTEGER,last_visit_time INTEGER,hidden INTEGER);
                INSERT INTO urls VALUES
                  ('https://www.vainsoft.example/docs','Product documentation',20,{now},0),
                  ('https://vault.example/','Vault',1,{now},0),
                  ('https://vault.example/older','Old page',1,{now-864000000000},0),
                  ('https://search.example/private?q=secret','secret',2,{now},0),
                  ('https://other.example/private#secret','secret',2,{now},0),
                  ('{privateVisit.Uri.AbsoluteUri}','secret',2,{now},0),
                  ('https://hidden.example/','secret',2,{now},1);
                """;
            if(sqlite3_exec(db,sql,IntPtr.Zero,IntPtr.Zero,IntPtr.Zero)!=0) throw new Exception("fixture seed");
        }
        finally { sqlite3_close(db); }
    }

    public static async Task Run(MainWindow window,string output,Action<string> log)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
        var history=typeof(App).GetProperty("History",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
        object? Call(object instance,string name,params object[] args)=>instance.GetType().GetMethod(name,flags)!.Invoke(instance,args);
        Array Find(string q)=>(Array)Call(history,"Find",q)!;
        void Check(bool ok,string name){ if(!ok)throw new Exception(name); log("PASS "+name); }
        for(int i=0;i<100 && Find("va").Length==0;i++)await Task.Delay(20);
        Check(Find("va").Length==3,"Import personal WebView2 SQLite history");
        Check(Find("documentation").Length==1,"Search by title");
        Check(Find("secret").Length==0 && Find("hidden").Length==0 && Find("private").Length==0,"Filter sensitive input and hidden URLs");
        Check(Find("vault").GetValue(0)!.ToString()!.Contains("Title = Vault"),"More recent visit wins ties");
        var address=(TextBox)typeof(MainWindow).GetField("address",flags)!.GetValue(window)!;
        var completion=typeof(MainWindow).GetProperty("Completion",flags)!.GetValue(window)!;
        var popup=(Popup)completion.GetType().GetField("popup",flags)!.GetValue(completion)!;
        Check(address.IsKeyboardFocused,"Window opens with address bar focused");
        void Keypress(Key key) => address.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,PresentationSource.FromVisual(address),0,key){RoutedEvent=Keyboard.PreviewKeyDownEvent});
        async Task Type(TextBox input,string value)
        {
            input.Focus();
            input.Text=value;
            input.CaretIndex=value.Length;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        }
        await Type(address,"va");
        Check(popup.IsOpen && address.Text=="vainsoft.example/docs" && address.SelectionStart==2 && address.SelectedText=="insoft.example/docs","Rank visits and select only the suffix");
        var card=(FrameworkElement)popup.Child;
        card.UpdateLayout();
        var bitmap=new RenderTargetBitmap((int)Math.Ceiling(card.ActualWidth),(int)Math.Ceiling(card.ActualHeight),96,96,PixelFormats.Pbgra32);
        bitmap.Render(card);
        var png=new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bitmap));
        using(var f=File.Create(Path.Combine(output,"suggestions.png"))) png.Save(f);
        Keypress(Key.Down);
        Check(address.Text=="va" && popup.IsOpen,"Arrow preserves typed prefix");
        Keypress(Key.Escape);
        Check(!popup.IsOpen && address.Text=="va","Escape dismisses suggestions");
        await Type(address,"vau");
        address.SelectedText="";
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(address.Text=="vau" && address.SelectionLength==0,"Delete does not refill a suffix");
        await Type(address,"va");
        address.SelectedText="u";
        address.CaretIndex=3;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(address.Text=="vault.example/" && address.SelectionStart==3,"Typing replaces the highlighted suffix");
        Keypress(Key.Escape);
        Check(address.Text=="vau","Escape restores the typed prefix");
        var first=window.Selected!;
        var second=window.NewTab();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(address.IsKeyboardFocused && address.Text=="" && !popup.IsOpen,"New tab clears old input and focuses address bar");
        var strip=(StackPanel)typeof(MainWindow).GetField("strip",flags)!.GetValue(window)!;
        var url=typeof(BrowserTab).GetProperty(nameof(BrowserTab.Url))!;
        url.SetValue(first,"https://first.example/");
        url.SetValue(second,"https://second.example/");
        void PressHeader(int index)
        {
            var shell=(Border)strip.Children[index];
            var choose=(Button)((DockPanel)shell.Child).Children.OfType<Button>().Last();
            var label=(TextBlock)((StackPanel)choose.Content).Children[1];
            label.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
                { RoutedEvent=Mouse.PreviewMouseDownEvent });
        }
        await Type(address,"va");
        Check(address.IsKeyboardFocusWithin && popup.IsOpen,"Address editor active with popup");
        PressHeader(0);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(window.Selected==first && !popup.IsOpen && address.Text==first.Url && !address.IsKeyboardFocusWithin,"Tab press switches immediately and replaces the address");
        await Type(address,"unmatched text");
        PressHeader(1);
        Check(window.Selected==second && address.Text==second.Url && !popup.IsOpen,"Tab press without suggestions");
        await Type(address,"va");
        Keypress(Key.Down);
        window.Select(first);
        Check(!popup.IsOpen && address.Text==first.Url && window.IsKeyboardFocusWithin,"Selection retains keyboard routing after autocomplete");
        address.Focus();
        address.Text="vau";
        window.Select(second);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Check(!popup.IsOpen && address.Text==second.Url,"Queued autocomplete cannot reopen after switching");
        void Shortcut(Key key, ModifierKeys modifiers = ModifierKeys.Control)
        {
            if (!(bool)Call(window,"SwitchTab",key,modifiers)!) throw new Exception("Shortcut ignored");
        }
        await Type(address,"vai");
        Shortcut(Key.Tab);
        Check(window.Selected==first && address.Text==first.Url && !popup.IsOpen,"Ctrl+Tab wraps away from an active suggestion");
        Shortcut(Key.Tab,ModifierKeys.Control|ModifierKeys.Shift);
        Check(window.Selected==second && address.Text==second.Url,"Ctrl+Shift+Tab wraps back");
        await Type(address,"unsent");
        Shortcut(Key.D1);
        Check(window.Selected==first && address.Text==first.Url,"Ctrl+1 selects the first tab while editing");
        Shortcut(Key.D9);
        Check(window.Selected==second,"Ctrl+9 selects the last tab");
        await Type(address,"va");
        var close=((DockPanel)((Border)strip.Children[0]).Child).Children.OfType<Button>().First();
        var press=new MouseButtonEventArgs(Mouse.PrimaryDevice,Environment.TickCount,MouseButton.Left)
            { RoutedEvent=Mouse.PreviewMouseDownEvent };
        close.RaiseEvent(press);
        Check(!press.Handled && window.Selected==second,"Close button press stays independent of tab selection");
        Shortcut(Key.PageUp);
        Check(window.Selected==first && !popup.IsOpen,"Ctrl+PageUp dismisses autocomplete");
        Shortcut(Key.PageDown);
        Check(window.Selected==second,"Ctrl+PageDown switches forward");
        url.SetValue(first,"");
        url.SetValue(second,"");
        var inactive = (Border)strip.Children[1];
        inactive.RaiseEvent(new MouseEventArgs(Mouse.PrimaryDevice,Environment.TickCount){RoutedEvent=Mouse.MouseEnterEvent});
        var inactiveClose = ((DockPanel)inactive.Child).Children.OfType<Button>().First();
        Check(inactiveClose.IsVisible,"Hover reveals inactive tab close button");
        inactiveClose.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(second.Disposed && window.Selected==first,"Close hovered inactive tab without switching");
        await Type(window.Selected!.Start!.Search,"vault");
        Check(popup.IsOpen,"Start Page suggestions");
        var agent=window.NewTab(new AgentSession());
        Check(!address.IsKeyboardFocused,"Agent tabs do not request address focus");
        await Type(address,"vain");
        Check(!popup.IsOpen,"No personal suggestions in agent tabs");
        window.CloseTab(agent);
        Call(history,"Record","https://local.example/visited","New visit");
        Call(history,"Record","https://long.example/"+new string('a',513),"Sensitive title");
        Call(history,"Flush");
        var text=File.ReadAllText(Path.Combine(App.DataPath,"autocomplete.json"));
        Check(text.Contains("local.example") && !text.Contains("secret") && !text.Contains("Sensitive title"),"Persist sanitized visits");
        App.Preferences.AddressHistory=false;
        Check(Find("va").Length==0,"Pause hides all suggestions");
        App.Preferences.AddressHistory=true;
        for(int i=0;i<510;i++) Call(history,"Add",$"https://fixture{i}.example/","Fixture",1,DateTimeOffset.UtcNow.AddSeconds(i));
        Check(Find("fixture").Length==5 && Find("fixture0.example").Length==0 && Find("fixture10.example").Length==1,"Evict oldest at 500 and return only five matches");
        static (string Url,string? Completion) SuggestionFields(object item)
        {
            object visit=item.GetType().GetProperty("Visit")!.GetValue(item)!;
            return ((string)visit.GetType().GetProperty("Url")!.GetValue(visit)!,
                (string?)item.GetType().GetProperty("Completion")!.GetValue(item));
        }
        Check(Find("fi").Cast<object>().Select(SuggestionFields).Select(m=>m.Url).SequenceEqual(
            Enumerable.Range(505,5).Reverse().Select(i=>$"https://fixture{i}.example/")),"Newest five tied matches in order");
        for(int i=0;i<30;i++)Find("fi");
        var allocated=GC.GetAllocatedBytesForCurrentThread();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        for(int i=0;i<500;i++)Find("fi");
        timer.Stop();
        log($"Allocated bytes per lookup {(GC.GetAllocatedBytesForCurrentThread()-allocated)/500}");
        log($"Mean lookup for 500 entries {timer.Elapsed.TotalMilliseconds/500:F3} ms");
        // Compare bounded ranking with a full stable sort over a mixed data set.
        var sample=Activator.CreateInstance(history.GetType(),flags,null,new object[]{App.DataPath},null)!;
        var time=DateTimeOffset.UtcNow.AddDays(1);
        var random=new Random(72);
        var entries=Enumerable.Range(0,500).Select(i=>new {
            Host=(i%3==0?"www.":"")+$"code{i}.example/path",
            Title=i%7==0?"News":"Test",Hits=random.Next(1,15),Last=time.AddSeconds(i%8)
        }).ToArray();
        foreach(var e in entries) Call(sample,"Add","https://"+e.Host,e.Title,e.Hits,e.Last);
        foreach(var q in new[]{"co","CODE2","www.","https://c","news","path","example","absent","code431"})
        {
            var expected=entries.Select(e=>{
                var url="https://"+e.Host;
                var shortHost=e.Host.StartsWith("www.")?e.Host[4..]:e.Host;
                var completion=new[]{url,e.Host,shortHost}.FirstOrDefault(x=>x.StartsWith(q,StringComparison.OrdinalIgnoreCase));
                return new {url,completion,e.Host,e.Title,e.Hits,e.Last};
            }).Where(x=>x.completion!=null || x.Host.Contains(q,StringComparison.OrdinalIgnoreCase) || x.Title.Contains(q,StringComparison.OrdinalIgnoreCase))
              .OrderByDescending(x=>x.completion!=null).ThenByDescending(x=>x.Hits).ThenByDescending(x=>x.Last)
              .Take(5).Select(x=>(x.url,x.completion));
            var actual=((Array)Call(sample,"Find",q)!).Cast<object>().Select(SuggestionFields);
            Check(actual.SequenceEqual(expected),"Bounded ranking matches full sort for "+q);
        }
        await (Task)Call(history,"Clear")!;
        var fresh=Activator.CreateInstance(history.GetType(),flags,null,new object[]{App.DataPath},null)!;
        await (Task)Call(fresh,"Load")!;
        Check(((Array)Call(fresh,"Find","va")!).Length==0,"Clear survives restart without reimport");
    }
}



