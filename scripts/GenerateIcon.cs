using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
public static class IconBuilder {
[STAThread] public static void Main(string[] args) {
int[] sizes={16,24,32,48,64,128,256}; var images=new byte[sizes.Length][];
for(int j=0;j<sizes.Length;j++) { int size=sizes[j];var visual=new DrawingVisual(); using(var dc=visual.RenderOpen()) {
dc.PushTransform(new ScaleTransform(size/100.0,size/100.0));
string[] paths={"M 3 51 C 21 9 58 -6 89 22 C 51 12 43 74 3 51 Z","M 1 58 C 47 78 54 0 99 38 C 64 25 48 107 1 58 Z","M 13 78 C 57 94 62 35 98 45 C 90 86 45 111 13 78 Z"};
string[] first={"#06B5F7","#1665F3","#343BE1"},last={"#23E0C4","#10C5EF","#098EFF"};
for(int i=0;i<3;i++){ var brush=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(first[i]),(Color)ColorConverter.ConvertFromString(last[i]),new Point(32,80),new Point(67,14)){MappingMode=BrushMappingMode.Absolute}; dc.DrawGeometry(brush,null,Geometry.Parse(paths[i])); } dc.Pop(); }
var bitmap=new RenderTargetBitmap(size,size,96,96,PixelFormats.Pbgra32);bitmap.Render(visual); var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bitmap));using(var memory=new MemoryStream()){png.Save(memory);images[j]=memory.ToArray();}}
using(var writer=new BinaryWriter(File.Create(args[0]))) { writer.Write((ushort)0);writer.Write((ushort)1);writer.Write((ushort)sizes.Length);int offset=6+16*sizes.Length;for(int i=0;i<sizes.Length;i++){writer.Write((byte)(sizes[i]==256?0:sizes[i]));writer.Write((byte)(sizes[i]==256?0:sizes[i]));writer.Write((byte)0);writer.Write((byte)0);writer.Write((ushort)1);writer.Write((ushort)32);writer.Write(images[i].Length);writer.Write(offset);offset+=images[i].Length;}foreach(var image in images)writer.Write(image);}
}}
