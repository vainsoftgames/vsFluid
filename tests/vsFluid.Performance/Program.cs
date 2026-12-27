using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using System.Text;
using System.Text.Json;
using System.IO.Pipes;
using System.Windows;
using System.Windows.Threading;
using VsFluid;
using VsFluid.Core;
public static class PerformanceAudit
{
 static List<object> data=new();static string output="";
 static void Save()=>File.WriteAllText(output,JsonSerializer.Serialize(data,new JsonSerializerOptions{WriteIndented=true}));
 static void Record(object item){data.Add(item);}
 static object Memory(string stage){using var p=Process.GetCurrentProcess();p.Refresh();return new{kind="memory",stage,workingSet=p.WorkingSet64,privateBytes=p.PrivateMemorySize64,managedLive=GC.GetTotalMemory(false),gen0=GC.CollectionCount(0),gen1=GC.CollectionCount(1),gen2=GC.CollectionCount(2)};}
 static void Measure(string name,int count,Action action){action();for(int i=0;i<count;i++){long allocated=GC.GetAllocatedBytesForCurrentThread();var timer=Stopwatch.StartNew();action();timer.Stop();Record(new{kind="timing",name,iteration=i,ms=timer.Elapsed.TotalMilliseconds,allocated=GC.GetAllocatedBytesForCurrentThread()-allocated});}Save();}
 [STAThread] public static void Main(string[] args){output=Path.GetFullPath(args[0]);var mode=args.Length>1?args[1]:"ui";var app=new App{ShutdownMode=ShutdownMode.OnExplicitShutdown};App.Initialize();Ui.Theme(true);var window=new MainWindow{Left=-20000,Top=-20000,ShowInTaskbar=false};window.Loaded+=async(_,_)=>{try{
 Record(new{kind="environment",runtime=Environment.Version.ToString(),os=Environment.OSVersion.ToString(),logicalProcessors=Environment.ProcessorCount,tier=System.Windows.Media.RenderCapability.Tier>>16,mode});await Task.Delay(5000);
 if (mode == "tabs")
 {
     for (int batch=0;batch<4;batch++)
     {
         Measure("tab-cycle", 15, () => {
             var tab=window.NewTab();
             window.UpdateLayout();
             window.CloseTab(tab);
             window.UpdateLayout();
         });
         await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
     }
     return;
 }
 if (mode == "churn")
 {
     var closed = new List<WeakReference>();
     void Cycle()
     {
         var tab = window.NewTab();
         window.UpdateLayout();
         closed.Add(new WeakReference(tab));
         window.CloseTab(tab);
         window.UpdateLayout();
     }
     for (int batch=0;batch<5;batch++)
     {
         for(int i=0;i<20;i++) Cycle();
         await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
         GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
         Record(Memory("batch-"+(batch+1)));
         Record(new {kind="churn", opened=closed.Count, retained=closed.Count(x=>x.IsAlive), remaining=window.Tabs.Count});
     }
     return;
 }
 if (mode == "workloads")
 {
     Measure("icon-decode", 20, () => App.WindowIcon());
     Measure("catalog-construction", 20, () => new AgentServer().Dispose());
     foreach (int count in new[] { 1, 30 })
     {
         while (window.Tabs.Count < count) window.NewTab();
         window.UpdateLayout();
         await Task.Delay(300);
         Measure($"shortcut-refresh-{count}", 12, () =>
         {
             window.RefreshTheme();
             window.UpdateLayout();
         });
         Measure($"bookmark-ui-{count}", 12, () =>
         {
             window.RefreshTheme();
             window.UpdateChrome();
             window.UpdateLayout();
         });
     }
     var session = new AgentSession();
     while (window.Tabs.Count > 1) window.CloseTab(window.Tabs.Last());
     void Batch(int size)
     {
         var added = Enumerable.Range(0, size).Select(_ => window.NewTab(session)).ToArray();
         foreach (var tab in added) window.CloseTab(tab);
         window.UpdateLayout();
     }
     foreach (int count in new[] { 10, 30 })
         Measure($"agent-create-close-{count}", 10, () => Batch(count));
     var payload = new byte[1024 * 1024];
     new Random(42).NextBytes(payload);
     using var image = new MemoryStream();
     image.Write(payload);
     void Encode(byte[] bytes)
     {
         var response = Protocol.Success(System.Text.Json.Nodes.JsonValue.Create(1),
             new System.Text.Json.Nodes.JsonObject { ["data"] = Convert.ToBase64String(bytes, 0, payload.Length) });
         GC.KeepAlive(response.ToJsonString());
     }
     Measure("image-json-copy", 15, () => Encode(image.ToArray()));
     Measure("image-json-buffer", 15, () => Encode(image.GetBuffer()));
     var slice = image.GetBuffer().AsMemory(0, payload.Length);
     Measure("screenshot-string", 30, () => {
         var result = new System.Text.Json.Nodes.JsonObject { ["content"] = new System.Text.Json.Nodes.JsonArray(
             new System.Text.Json.Nodes.JsonObject { ["type"]="image", ["mimeType"]="image/png", ["data"]=Convert.ToBase64String(slice.Span) }) };
         GC.KeepAlive(Protocol.Success(System.Text.Json.Nodes.JsonValue.Create(1),result).ToJsonString());
     });
     Measure("screenshot-direct", 30, () => {
         GC.KeepAlive(Protocol.Success(System.Text.Json.Nodes.JsonValue.Create(1),Protocol.ImageResult(slice)).ToJsonString());
     });
     return;
 }
 if (mode=="engine")
 {
     var timer=Stopwatch.StartNew();
     var stage="initialize and request navigation";
     try
     {
         var tab=window.Selected!;
         await tab.Navigate("vsfluid://playground").WaitAsync(TimeSpan.FromSeconds(15));
         stage="finish navigation";
         while(tab.Loading && timer.Elapsed < TimeSpan.FromSeconds(25)) await Task.Delay(100);
         if(tab.Failed) throw new InvalidOperationException("WebView2 process failed");
         if(tab.Loading) throw new TimeoutException("Navigation did not finish.");
         stage="snapshot";
         var snap=await tab.Snapshot(0,0).WaitAsync(TimeSpan.FromSeconds(10));
         if(snap==null) throw new InvalidDataException("Empty snapshot");
         Record(new{kind="engine",success=true,ms=timer.Elapsed.TotalMilliseconds});
     }
     catch(Exception ex)
     {
         Environment.ExitCode=1;
         Record(new{kind="engine",success=false,stage,ms=timer.Elapsed.TotalMilliseconds,error=ex.ToString()});
     }
     return;
 }
 Record(Memory("one-tab"));using(var p=Process.GetCurrentProcess()){var cpu=p.TotalProcessorTime;var elapsed=Stopwatch.StartNew();await Task.Delay(3000);p.Refresh();Record(new{kind="idle",wallMs=elapsed.Elapsed.TotalMilliseconds,cpuMs=(p.TotalProcessorTime-cpu).TotalMilliseconds,workingSet=p.WorkingSet64,privateBytes=p.PrivateMemorySize64});}
 foreach(int size in new[]{1,10,30}){
 while(window.Tabs.Count<size)window.NewTab();window.UpdateLayout();await Task.Delay(200);Record(Memory("tabs-"+size));Record(new{kind="views",tabs=size,webviews=window.Tabs.Count(t=>t.Web!=null)});
 int index=0;Measure("switch-"+size,30,()=>{window.Select(window.Tabs[(index++)%size]);window.UpdateLayout();});Measure("chrome-refresh-"+size,30,()=>{window.UpdateChrome();window.UpdateLayout();});
 if(size==1||size==30){bool alternate=false;Measure("resize-"+size,20,()=>{alternate=!alternate;window.Width=alternate?1000:1180;window.UpdateLayout();});}
 }
 while(window.Tabs.Count>1)window.CloseTab(window.Tabs.Last());window.UpdateLayout();await Task.Delay(200);Record(Memory("closed-to-one-before-gc"));GC.Collect();GC.WaitForPendingFinalizers();GC.Collect();Record(Memory("closed-to-one-after-gc"));
 Measure("new-close-tab",20,()=>{var tab=window.NewTab();window.UpdateLayout();window.CloseTab(tab);window.UpdateLayout();});
 bool dark=true;Measure("theme-toggle",10,()=>{Ui.Theme(dark=!dark);window.UpdateLayout();});
 Measure("task-window-open-close",10,()=>{var tasks=new TasksWindow{Left=-20000,Top=-20000,ShowInTaskbar=false};tasks.Show();tasks.UpdateLayout();tasks.Close();});
 foreach(var bytes in new[]{1024,65536,1048576}){string text=new string('a',bytes)+"\n";Measure("frame-read-"+bytes,10,()=>{using var reader=new StreamReader(new MemoryStream(Encoding.UTF8.GetBytes(text)));Protocol.ReadLineAsync(reader,default).GetAwaiter().GetResult();});}
 using(var check=new NamedPipeClientStream(".",AgentServer.PipeName,PipeDirection.InOut,PipeOptions.Asynchronous)){try{await check.ConnectAsync(100);Record(new{kind="mcp",skipped="Existing listener detected"});return;}catch(TimeoutException){}}
 App.Server.SetEnabled(true);using(var client=new NamedPipeClientStream(".",AgentServer.PipeName,PipeDirection.InOut,PipeOptions.Asynchronous|PipeOptions.CurrentUserOnly)){
 using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(15));await client.ConnectAsync(timeout.Token);using var reader=new StreamReader(client,Encoding.UTF8,false,4096,true);using var writer=new StreamWriter(client,new UTF8Encoding(false),4096,true){AutoFlush=true};
 await writer.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":0,\"method\":\"initialize\",\"params\":{\"clientInfo\":{\"name\":\"Performance audit\"}}}");await reader.ReadLineAsync(timeout.Token);
 foreach(string method in new[]{"ping","tools/list"})for(int i=0;i<31;i++){var timer=Stopwatch.StartNew();await writer.WriteLineAsync("{\"jsonrpc\":\"2.0\",\"id\":1,\"method\":\""+method+"\"}");var response=await reader.ReadLineAsync(timeout.Token);timer.Stop();if(i>0)Record(new{kind="timing",name="mcp-"+method,iteration=i-1,ms=timer.Elapsed.TotalMilliseconds,responseBytes=response?.Length});}}
 }catch(Exception ex){Environment.ExitCode=1;Record(new{kind="error",error=ex.ToString()});}finally{Save();App.Server.Dispose();window.Close();app.Shutdown(Environment.ExitCode);}};app.Run(window);}
}



