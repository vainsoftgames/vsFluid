using System.Net;
using System.IO.Pipes;
using System.Text.Json.Nodes;
using System.Net.Sockets;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VsFluid;

public static class DesktopChecks
{
    [STAThread]
    public static void Main(string[] args)
    {
        var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        var output = Environment.GetEnvironmentVariable("VSFLUID_CHECK_OUTPUT") ?? Path.Combine(Environment.CurrentDirectory, "artifacts", "desktop-checks");
        Directory.CreateDirectory(output);
        var log = new List<string>();
        void Pass(string name) { log.Add("PASS " + name); File.WriteAllLines(Path.Combine(output, "desktop-checks.txt"), log); }
        void Check(bool condition, string message) { if (!condition) throw new Exception(message); Pass(message); }
        App.Initialize();
        var window = new MainWindow { ShowInTaskbar = false, Left = -20000, Top = -20000 };
        window.Loaded += async (_, _) =>
        {
            try
            {
                Check(window.Tabs.Count == 1 && window.Selected!.Web is null, "Initial native Start Page has no WebView");
                var second = window.NewTab(); Check(window.Tabs.Count == 2 && second.Web is null, "Blank tabs allocate no browser engine"); window.CloseTab(second);
                Check(!App.Server.Enabled, "External access starts off");
                void Capture(string file)
                {
                    window.UpdateLayout();
                    var surface = (FrameworkElement)window.Content;
                    var bitmap = new RenderTargetBitmap((int)Math.Ceiling(surface.ActualWidth), (int)Math.Ceiling(surface.ActualHeight), 96, 96, PixelFormats.Pbgra32);
                    bitmap.Render(surface); var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
                    using var stream = File.Create(Path.Combine(output, file)); encoder.Save(stream);
                }
                Ui.Theme(false); await Task.Delay(100); Capture("windows-start-light.png");
                Ui.Theme(true); await Task.Delay(100); Capture("windows-start-dark.png"); Pass("Native Start Page rendered in both themes");
                var tasks = new TasksWindow { ShowInTaskbar = false, Left = -20000, Top = -20000 }; tasks.Show(); tasks.UpdateLayout(); tasks.Close(); Pass("Offline Agent Tasks window opens");
                App.Server.SetEnabled(true);
                using (var client = new NamedPipeClientStream(".", AgentServer.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly))
                {
                    using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(10));
                    await client.ConnectAsync(deadline.Token);
                    using var reader = new StreamReader(client, Encoding.UTF8, false, 4096, true);
                    using var writer = new StreamWriter(client, new UTF8Encoding(false), 4096, true) { AutoFlush = true };
                    async Task<JsonNode> Rpc(string line)
                    {
                        await writer.WriteLineAsync(line); return JsonNode.Parse((await reader.ReadLineAsync(deadline.Token))!)!;
                    }
                    var init = await Rpc("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\"initialize\",\"params\":{\"protocolVersion\":\"2025-11-25\",\"clientInfo\":{\"name\":\"Desktop check\"}}}");
                    Check(init["result"]?["protocolVersion"]?.ToString() == "2025-11-25", "Real named-pipe MCP initialize");
                    var list = await Rpc("{\"jsonrpc\":\"2.0\",\"id\":2,\"method\":\"tools/list\"}");
                    Check(list["result"]?["tools"]?.AsArray().Count == 10, "tools/list advertises exactly ten implemented tools");
                    var invalid = await Rpc("{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"browser_snapshot\",\"arguments\":{\"tab\":\"a\",\"offset\":-1}}}");
                    Check(invalid["result"]?["isError"]?.GetValue<bool>() == true, "Invalid arguments rejected before consent");
                    var unknown = await Rpc("{\"jsonrpc\":\"2.0\",\"id\":4,\"method\":\"tools/call\",\"params\":{\"name\":\"evaluate_javascript\",\"arguments\":{}}}");
                    Check(unknown["result"]?["isError"]?.GetValue<bool>() == true, "Unsupported script tool rejected");
                    await writer.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":5,\"method\":\"tools/call\",\"params\":{\"name\":\"browser_tabs\",\"arguments\":{}}}");
                    await Task.Delay(100);
                    Check(Application.Current.Windows.OfType<Window>().Any(w => w.Title == "Allow agent workspace access?"), "First tool request requires a native consent dialog");
                    await writer.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"method\":\"notifications/cancelled\",\"params\":{\"requestId\":5}}");
                    await Task.Delay(200);
                    Check(!Application.Current.Windows.OfType<Window>().Any(w => w.Title == "Allow agent workspace access?"), "Cancellation closes pending consent without a grant");
                    Check(window.Tabs.All(t => t.Agent is null), "Cancelled session creates no agent tabs");
                }
                App.Server.SetEnabled(false);
                if (args.Contains("--native-only")) return;
                var tab = window.Selected!;
                using var fixture = new TcpListener(IPAddress.Loopback, 0); fixture.Start();
                using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(55));
                var serving = Task.Run(async () =>
                {
                    while (!stop.IsCancellationRequested)
                    {
                        using var client = await fixture.AcceptTcpClientAsync(stop.Token);
                        var stream = client.GetStream(); var request = new byte[8192]; await stream.ReadAsync(request, stop.Token);
                        var body = Encoding.UTF8.GetBytes("<!doctype html><title>Fixture</title><h1>vsFluid fixture</h1><label>Mission<input id='mission'></label><button>Run</button>");
                        var headers = Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: " + body.Length + "\r\nConnection: close\r\n\r\n");
                        await stream.WriteAsync(headers, stop.Token); await stream.WriteAsync(body, stop.Token);
                    }
                });
                await tab.Navigate("http://127.0.0.1:" + ((IPEndPoint)fixture.LocalEndpoint).Port + "/").WaitAsync(TimeSpan.FromSeconds(20));
                while (tab.Loading) await Task.Delay(100, stop.Token);
                if (tab.Failed) throw new InvalidOperationException("WebView2 process failed in this environment; engine checks could not complete.");
                var snapshot = await tab.Snapshot(0, 0);
                Check(snapshot?["text"]?.ToString().Contains("vsFluid fixture") == true, "Real WebView2 navigates and isolated snapshot reads fixture");
                Check(snapshot?["controls"]?.AsArray().Count == 2, "Snapshot enumerates visible controls");
                var core = tab.Web!.CoreWebView2;
                await core.ExecuteScriptAsync("setTimeout(() => {window.desktop = window.open('about:blank', 'Desktop', 'popup,width=900,height=600');}, 100)");
                var bar = (System.Windows.Controls.Border)typeof(MainWindow).GetProperty("Permissions",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.GetValue(window)!;
                System.Windows.Controls.Button? FindAllow(DependencyObject node)
                {
                    if (node is System.Windows.Controls.Button b && b.Content?.ToString() == "Allow once") return b;
                    for(int i=0;i<VisualTreeHelper.GetChildrenCount(node);i++)
                        if(FindAllow(VisualTreeHelper.GetChild(node,i)) is { } button) return button;
                    return null;
                }
                while (!bar.IsVisible && !Application.Current.Windows.OfType<MainWindow>().Any(w=>w!=window && w.Opacity==1))
                    await Task.Delay(50,stop.Token);
                if(bar.IsVisible)
                {
                    bar.UpdateLayout();
                    FindAllow(bar)!.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                }
                MainWindow? popup;
                while ((popup=Application.Current.Windows.OfType<MainWindow>().FirstOrDefault(w=>w!=window && w.Opacity==1))==null)
                    await Task.Delay(50,stop.Token);
                var linked=await core.ExecuteScriptAsync("!!window.desktop && !desktop.closed && desktop.opener === window");
                Check(linked=="true","Popout retains opener and returns a live window");
                await core.ExecuteScriptAsync("desktop.close()");
                while(popup.IsVisible) await Task.Delay(50,stop.Token);
                Check(window.IsVisible,"Script closes only its popout");
                stop.Cancel(); fixture.Stop(); try { await serving; } catch (OperationCanceledException) { }
                window.CloseTab(tab); Pass("WebView closes and returns to native Start Page");
            }
            catch (Exception ex) { log.Add("FAIL " + ex); Environment.ExitCode = 1; }
            finally
            {
                File.WriteAllLines(Path.Combine(output, "desktop-checks.txt"), log); App.Server.Dispose(); window.Close(); app.Shutdown(Environment.ExitCode);
            }
        };
        app.Run(window);
    }
}



