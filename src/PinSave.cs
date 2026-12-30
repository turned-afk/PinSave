using System;
using System.IO;
using System.Drawing;
using System.Net;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;

partial class PinSave : Form {
 TextBox input=new TextBox(), folder=new TextBox();
 Label status=new Label(); Button save;
 static bool Media(Uri u){return Regex.IsMatch(u.Host,@"^(i|v\d*)\.pinimg\.com$");}
 static HttpWebResponse Open(ref Uri u){
  for(int n=0;n<8;n++){
   if(u.Scheme!="https" || !u.IsDefaultPort || (!Media(u)&& !Regex.IsMatch(u.Host,@"^(pin\.it|([a-z0-9-]+\.)*pinterest\.(com|ru|de|fr|it|es|ca|jp|co\.uk|com\.au|ch|at|pt|cl|se|nz|com\.mx))$")))throw new Exception("Вставьте HTTPS-ссылку Pinterest, pin.it или pinimg.com.");
   var q=(HttpWebRequest)WebRequest.Create(u);
   q.AllowAutoRedirect=false; q.AutomaticDecompression=DecompressionMethods.GZip|DecompressionMethods.Deflate;
   q.UserAgent="Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";
   q.Timeout=20000; q.ReadWriteTimeout=30000;
   HttpWebResponse r;
   try{r=(HttpWebResponse)q.GetResponse();}catch(WebException e){if(e.Response!=null)e.Response.Close();throw;}
   if(r.StatusCode==HttpStatusCode.OK)return r;
   using(r){if(r.Headers["Location"]==null)throw new Exception("Сервер не вернул файл.");u=new Uri(u,r.Headers["Location"]);}
  }
  throw new Exception("Слишком много перенаправлений.");
 }
 static string PinData(string html,string id){
  string key="\""+id+"\":{";
  int start=html.IndexOf(key,StringComparison.Ordinal);
  if(start<0)return html;
  int depth=0;bool quoted=false;
  for(int i=start+key.Length-1;i<html.Length;i++){
   char c=html[i];
   if(quoted && c=='\\'){i++;continue;}
   if(c=='"')quoted=!quoted;
   if(quoted)continue;
   if(c=='{')depth++;
   if(c=='}'&&--depth==0)return html.Substring(start,i-start+1);
  }
  return "";
 }
 static string Format(byte[] b){
  string s=System.Text.Encoding.ASCII.GetString(b);
  if(s.StartsWith("GIF8"))return ".gif";
  if(b[0]==255&&b[1]==216&&b[2]==255)return ".jpg";
  if(b[0]==137&&s.Substring(1,3)=="PNG")return ".png";
  if(s.Substring(8,4)=="WEBP")return ".webp";
  if(s.Substring(4,4)=="ftyp")return s.Substring(8,4).StartsWith("avi")?".avif":".mp4";
  return "";
 }
 public static string Download(string link,string dir,int mode){
  Uri u=new Uri(link);
  string img=null,html="";
  if(!Media(u)){
   using(var response=Open(ref u)){
    if(!Media(u)){
     if(!Regex.IsMatch(u.AbsolutePath,@"/pin/(?:[^/]*--)?\d+"))throw new Exception("Откройте отдельный публичный пин и скопируйте его ссылку.");
     using(var reader=new StreamReader(response.GetResponseStream()))html=reader.ReadToEnd().Replace(@"\/","/").Replace(@"\u002F","/");
     foreach(Match m in Regex.Matches(html,@"<meta\b[^>]*>",RegexOptions.IgnoreCase)){
      if(!Regex.IsMatch(m.Value,@"['""]og:image['""]"))continue;
      img=Regex.Match(m.Value,@"content=['""]([^'""]+)").Groups[1].Value;break;
     }
    }
   }
  }
  var list=new List<string>();
  if(Media(u)){if(u.Host.StartsWith("v"))list.Add(u.AbsoluteUri);else img=u.AbsoluteUri;}
  if(mode==0||mode==3){
   string data=PinData(html,Regex.Match(u.AbsolutePath,@"(\d+)/?$").Groups[1].Value);
   var videos=Regex.Matches(data,@"https://v\d*\.pinimg\.com/[^""'\s<>?]+?\.mp4(?:\?[^""'\s<>]*)?").Cast<Match>().Select(m=>m.Value).Distinct().ToList();
   if(videos.Count>0 && (data.Length<html.Length || videos.Select(v=>Path.GetFileName(new Uri(v).AbsolutePath)).Distinct().Count()==1)){
    var id=Path.GetFileNameWithoutExtension(new Uri(videos[0]).AbsolutePath);
    list.AddRange(videos.Where(v=>v.Contains("/"+id+".mp4")).OrderByDescending(v=>{int k;int.TryParse(Regex.Match(v,@"/(\d+)p/").Groups[1].Value,out k);return k;}));
   }
  }
  if(mode!=3&&!String.IsNullOrEmpty(img)){
   string orig=Regex.Replace(img,@"^https://i\.pinimg\.com/[^/]+/","https://i.pinimg.com/originals/");
   string stem=Regex.Replace(orig,@"\.\w+(\?.*)?$","");
   if(mode==2)list.Add(stem+".gif");
   list.Add(orig);
   if(mode!=2){list.Add(stem+".png");list.Add(stem+".jpg");list.Add(stem+".gif");}
   list.Add(WebUtility.HtmlDecode(img));
  }
  Directory.CreateDirectory(dir);
  string error="";
  foreach(string url in list.Distinct()){
   Uri file;
   if(!Uri.TryCreate(url,UriKind.Absolute,out file)||!Media(file))continue;
   string tmp=Path.Combine(dir,Guid.NewGuid()+".part");
   try{
    string ext;
    using(var r=Open(ref file))
    using(var stream=r.GetResponseStream())
    using(var output=File.Create(tmp)){
     var b=new BinaryReader(stream).ReadBytes(12);
     if(b.Length<12)continue;
     ext=Format(b);
     if(ext==""||(mode==2&&ext!=".gif")||(mode==3&&ext!=".mp4")||(mode==1&&ext==".mp4"))continue;
     output.Write(b,0,12);stream.CopyTo(output);
     if(r.ContentLength>=0&&output.Length!=r.ContentLength)continue;
    }
    string name="Pin_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+ext;
    File.Move(tmp,Path.Combine(dir,name));
    return (file.AbsolutePath.StartsWith("/originals/")?"Версия originals":ext==".mp4"?"Видео MP4":"Доступная копия, оригинал не подтверждён")+"  •  "+name;
   }catch(WebException e){error=e.Message;}
   finally{if(File.Exists(tmp))File.Delete(tmp);}
  }
  throw new Exception("Файл выбранного типа недоступен. Проверьте ссылку и доступ к пину. "+error);
 }
 [STAThread] static void Main(){
  ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
  Application.EnableVisualStyles();Application.Run(new PinSave());
 }
}


