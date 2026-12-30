using System;
using System.IO;
using System.Drawing;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

using System.Drawing.Drawing2D;

partial class PinSave {
 [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);

 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);
  if(SystemInformation.HighContrast)return;
  int enabled=1, caption=ColorTranslator.ToWin32(bg), text=ColorTranslator.ToWin32(Color.White);
  // Older Windows 10 builds use attribute 19 for immersive dark mode.
  if(DwmSetWindowAttribute(Handle,20,ref enabled,4)<0)
   DwmSetWindowAttribute(Handle,19,ref enabled,4);
  // Windows 11 supports explicit caption and text colors.
  DwmSetWindowAttribute(Handle,35,ref caption,4);
  DwmSetWindowAttribute(Handle,36,ref text,4);
 }
 static Color Hex(string s){return ColorTranslator.FromHtml("#"+s);}
 static Color bg=Hex("13151E"), panel=Hex("212431"), accent=Hex("FF657D"), muted=Hex("B2B7CB");
 static string config=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"PinSave","folder.txt");
 int kind;
 Button[] options=new Button[4];
 static GraphicsPath Round(int w,int h,int d){
  var p=new GraphicsPath();
  p.AddArc(0,0,d,d,180,90);p.AddArc(w-d,0,d,d,270,90);
  p.AddArc(w-d,h-d,d,d,0,90);p.AddArc(0,h-d,d,d,90,90);p.CloseFigure();return p;
 }
 static Font Face(float size,bool bold=false){return new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
 void Add(Control c,int x,int y,int w,int h,int radius=0){
  c.SetBounds(x,y,w,h);if(radius>0)using(var path=Round(w,h,radius*2))c.Region=new Region(path);Controls.Add(c);
 }
 void Caption(string text,int y){Add(new Label{Text=text,Font=Face(15,true)},32,y,510,24);}
 Button ActionButton(string text,int x,int y,int w,int h){
  var b=new Button{Text=text,FlatStyle=FlatStyle.Flat,BackColor=panel,ForeColor=Color.White,Font=Face(15,true),Cursor=Cursors.Hand};
  b.FlatAppearance.BorderSize=0;Add(b,x,y,w,h,11);return b;
 }
 void Field(TextBox box,int y){
  var frame=new Panel{BackColor=panel};Add(frame,32,y,402,46,11);
  box.BorderStyle=BorderStyle.None;box.BackColor=panel;box.ForeColor=Color.White;
  box.SetBounds(14,12,374,24);frame.Controls.Add(box);
 }
 void SelectMode(int index){
  kind=index;
  for(int i=0;i<4;i++){
   options[i].BackColor=i==kind?Hex("492938"):panel;
   options[i].ForeColor=i==kind?Hex("FF92A5"):muted;
  }
 }
 void Remember(){
  try{
   string path=folder.Text.Trim();
   if(!Directory.Exists(path))return;
   Directory.CreateDirectory(Path.GetDirectoryName(config));
   File.WriteAllText(config,Path.GetFullPath(path));
  }catch(Exception){status.Text="Не удалось запомнить папку в профиле Windows.";}
 }
 PinSave(){
  Text="PinSave"; Font=Face(15); BackColor=bg;ForeColor=Color.White;
  Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  ClientSize=new Size(592,504); FormBorderStyle=FormBorderStyle.FixedSingle;
  MaximizeBox=false;StartPosition=FormStartPosition.CenterScreen;
  Add(new PictureBox{Image=new Bitmap(typeof(PinSave).Assembly.GetManifestResourceStream("logo.png")),SizeMode=PictureBoxSizeMode.Zoom},32,26,54,54);
  Add(new Label{Text="PinSave",Font=Face(28,true)},98,20,280,39);
  Add(new Label{Text="Загрузка медиа из Pinterest",ForeColor=muted},100,58,420,24);
  Caption("Ссылка на пин",107); Field(input,135);
  ActionButton("Вставить",444,135,116,46).Click+=delegate{input.Text=Clipboard.GetText().Trim();};
  Caption("Формат",203);
  string[] names={"Авто","Картинка","GIF","Видео MP4"};
  for(int i=0;i<4;i++){int index=i;options[i]=ActionButton(names[i],32+i*134,231,126,42);options[i].Click+=delegate{SelectMode(index);};}
  SelectMode(0);
  Caption("Сохранить в",295);Field(folder,323);
  folder.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),"PinSave");
  try{if(File.Exists(config))folder.Text=File.ReadAllText(config);}catch(IOException){}
  ActionButton("Выбрать",444,323,116,46).Click+=delegate{
   using(var f=new FolderBrowserDialog{SelectedPath=folder.Text})
    if(f.ShowDialog()==DialogResult.OK){folder.Text=f.SelectedPath;Remember();}
  };
  FormClosing+=delegate{Remember();};
  save=ActionButton("↓   Скачать",32,393,528,52);save.BackColor=accent;save.ForeColor=bg;save.Font=Face(18,true);
  Add(status,28,452,536,47);status.ForeColor=muted;status.Font=Face(14);status.TextAlign=ContentAlignment.TopCenter;
  status.Text="Файл сохранится без перекодирования.";
  AcceptButton=save;
  save.Click+=async delegate{
   string url=input.Text.Trim(), dir=folder.Text.Trim();int selected=kind;
   if(url==""){status.Text="Вставьте ссылку на пин.";input.Focus();return;}
   save.Enabled=false;save.Text="Загрузка…";status.Text="Проверяю доступные версии…";
   try{status.Text=await Task.Run(()=>Download(url,dir,selected));Remember();}
   catch(Exception e){status.Text=e.Message;}
   finally{save.Enabled=true;save.Text="↓   Скачать";}
  };
 }
}

