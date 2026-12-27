using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using VsFluid;
public static class VisualAudit {
static string output=""; static List<string> log=new();
public static void Capture(Window window,string name) { window.UpdateLayout(); var content=(FrameworkElement)window.Content; var image=new RenderTargetBitmap((int)Math.Ceiling(content.ActualWidth+content.Margin.Left+content.Margin.Right),(int)Math.Ceiling(content.ActualHeight+content.Margin.Top+content.Margin.Bottom),96,96,PixelFormats.Pbgra32); var background=new DrawingVisual();using(var dc=background.RenderOpen()){dc.DrawRectangle(window.Background,null,new Rect(0,0,content.ActualWidth+content.Margin.Left+content.Margin.Right,content.ActualHeight+content.Margin.Top+content.Margin.Bottom));}image.Render(background);image.Render(content);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));using var stream=File.Create(Path.Combine(output,name+".png"));encoder.Save(stream);log.Add("Rendered "+name); }
static void Invoke(MainWindow window,string method)=>typeof(MainWindow).GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public)!.Invoke(window,null);
static void Modal(MainWindow owner,string method,string name) { var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(250)};timer.Tick+=(_,_)=>{var modal=Application.Current.Windows.OfType<Window>().FirstOrDefault(w=>w!=owner);if(modal==null)return;timer.Stop();Capture(modal,name);modal.Close();};timer.Start();Invoke(owner,method);timer.Stop(); }
[STAThread] public static void Main(string[] args){ output=args[0];Directory.CreateDirectory(output); if(args.Contains("--history"))HistoryChecks.Seed(output); var app=new App {ShutdownMode=ShutdownMode.OnExplicitShutdown};App.Initialize();Ui.Theme(true);var window=new MainWindow {Left=-20000,Top=-20000,ShowInTaskbar=false};window.Loaded+=async(_,_)=>{try {
await Task.Delay(200);if(args.Contains("--history")){await HistoryChecks.Run(window,output,log.Add);return;}if(args.Contains("--frame-only")) { await FrameChecks.Run(window,log.Add); return; } Capture(window,"start-dark");
for(int i=0;i<3;i++)window.NewTab();await Task.Delay(100);Capture(window,"tabs");
Modal(window,"Settings","settings");Modal(window,"AddBookmark","bookmark");Modal(window,"SearchTabs","tab-search");
Invoke(window,"ToggleAgents");await Task.Delay(100);Capture(window,"agents");Invoke(window,"ToggleAgents");
Invoke(window,"ShowFind");Capture(window,"find");
var tasks=new TasksWindow{Left=-20000,Top=-20000,ShowInTaskbar=false};tasks.Show();await Task.Delay(100);Capture(tasks,"tasks");
var auto=typeof(TasksWindow).GetField("auto",BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(tasks) as CheckBox;auto!.IsChecked=false;
var reviews=new VsFluid.Core.ReviewSet();typeof(TasksWindow).GetField("reviews",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(tasks,reviews);typeof(TasksWindow).GetField("started",BindingFlags.Instance|BindingFlags.NonPublic)!.SetValue(tasks,true);typeof(TasksWindow).GetMethod("Render",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)!.Invoke(tasks,null);Capture(tasks,"task-review");tasks.Width=805;tasks.Height=535;await Task.Delay(100);Capture(tasks,"task-review-small");tasks.Close();
window.Width=780;window.Height=510;for(int i=0;i<5;i++)window.NewTab();await Task.Delay(100);Capture(window,"small-overflow");
Ui.Theme(false);window.Width=1180;window.Height=780;await Task.Delay(100);Capture(window,"light");
if(args.Contains("--verify"))await PolishChecks.Run(window,output);
}catch(Exception e){log.Add("FAIL "+e);Environment.ExitCode=1;}finally{File.WriteAllLines(Path.Combine(output,"audit.txt"),log);App.Server.Dispose();window.Close();app.Shutdown();}};app.Run(window);}}





