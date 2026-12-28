using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Net.Sockets;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;
using Forms=System.Windows.Forms;
using Shape=System.Windows.Shapes;
partial class MonitorApp {
 public class Sample {public DateTime when; public string state,code;public int http,ping;public bool ok{get{return state=="Online";}}}
 static Dictionary<Site,List<Sample>> logs=new Dictionary<Site,List<Sample>>();
 static Dictionary<string,Tuple<DateTime,string>> certs=new Dictionary<string,Tuple<DateTime,string>>();
 static Forms.NotifyIcon tray;static bool testing;static int alerts;static string diskError="";
 const string run=@"Software\Microsoft\Windows\CurrentVersion\Run";
 static void Hide(){w.Hide();tray.Visible=true;}
 static void Show(){w.Show();w.WindowState=WindowState.Normal;w.Activate();}
 static void Init(bool test){testing=test;Directory.CreateDirectory(Path.GetDirectoryName(file));
 if(!test)Seed(file);
 tray=new Forms.NotifyIcon{Text="VT Monitor 3.2",Icon=System.Drawing.SystemIcons.Application,Visible=true};var menu=new Forms.ContextMenuStrip();menu.Items.Add("Abrir painel",null,(o,e)=>Show());menu.Items.Add("Verificar agora",null,(o,e)=>Verify());menu.Items.Add("Sobre o VT Monitor",null,(o,e)=>MessageBox.Show("VT Monitor 3.2\nAutor: Victor Hugo Ribeiro Gandra\nLicença: GNU GPL v3.0 (GPL-3.0-only)","Sobre o VT Monitor",MessageBoxButton.OK,MessageBoxImage.Information));menu.Items.Add("Sair",null,(o,e)=>w.Close());tray.ContextMenuStrip=menu;tray.DoubleClick+=(o,e)=>Show();
 Get<Button>("HideApp").Click+=(o,e)=>Hide();Get<Canvas>("Plot").SizeChanged+=(o,e)=>Draw();
 var sound=Get<CheckBox>("Sound");sound.IsChecked=File.Exists(file+".sound");sound.Click+=(o,e)=>{try{if(sound.IsChecked==true)File.WriteAllText(file+".sound","1");else File.Delete(file+".sound");}catch(Exception ex){sound.IsChecked=File.Exists(file+".sound");MessageBox.Show(ex.Message);}};
 var boot=Get<CheckBox>("Boot");string command="\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\" --tray";
 try{if(!test)using(var key=Registry.CurrentUser.OpenSubKey(run)){boot.IsChecked=key!=null&&command.Equals(key.GetValue("VTMonitor"));}}catch{boot.IsEnabled=false;}
 boot.Click+=(o,e)=>{if(test)return;try{using(var key=Registry.CurrentUser.CreateSubKey(run)){if(boot.IsChecked==true)key.SetValue("VTMonitor",command);else key.DeleteValue("VTMonitor",false);if(command.Equals(key.GetValue("VTMonitor"))!=(boot.IsChecked==true))throw new IOException("Não foi possível confirmar a mudança.");}}catch(Exception ex){boot.IsChecked=!boot.IsChecked;MessageBox.Show(ex.Message);}};
 }
 static async Task<string> Inspect(Uri uri){using(var socket=new TcpClient()){try{var connect=socket.ConnectAsync(uri.DnsSafeHost,uri.Port);if(await Task.WhenAny(connect,Task.Delay(4000))!=connect)return "Sem dados";await connect;using(var ssl=new SslStream(socket.GetStream(),false)){var auth=ssl.AuthenticateAsClientAsync(uri.DnsSafeHost,null,System.Security.Authentication.SslProtocols.Tls12,true);if(await Task.WhenAny(auth,Task.Delay(5000))!=auth)return "Sem dados";await auth;using(var cert=new X509Certificate2(ssl.RemoteCertificate)){return Math.Floor((cert.NotAfter.ToUniversalTime()-DateTime.UtcNow).TotalDays)+" dias";}}}catch{return "Sem dados";}}}
 static async Task<string> Certificate(Site s){var uri=new Uri(s.Url);if(uri.Scheme!="https")return "—";Tuple<DateTime,string> hit;if(certs.TryGetValue(uri.Authority,out hit)&&hit.Item1>DateTime.UtcNow)return hit.Item2;string value=await Task.Run(()=>Inspect(uri));certs[uri.Authority]=Tuple.Create(DateTime.UtcNow.AddMinutes(value=="Sem dados"?5:60),value);return value;}
 static string History(Site s){using(var hash=System.Security.Cryptography.SHA256.Create()){return Path.Combine(Path.GetDirectoryName(file),BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(s.Url))).Replace("-","")+".log");}}
 static Site Restore(string url){var s=new Site(url);var list=logs[s]=new List<Sample>();try{var path=History(s);if(File.Exists(path))foreach(var line in File.ReadLines(path)){var f=line.Split('|');long tick;int h,p;if(f.Length!=5||!long.TryParse(f[0],out tick)||tick<DateTime.UtcNow.AddDays(-1).Ticks||tick>DateTime.UtcNow.Ticks||!int.TryParse(f[3],out h)||!int.TryParse(f[4],out p))continue;list.Add(new Sample{when=new DateTime(tick,DateTimeKind.Utc),state=f[1],code=f[2],http=h,ping=p});}}catch{diskError="Falha ao ler histórico";}LoadDays(s,list);Rate(s,list);return s;}
 static void Rate(Site s,List<Sample> list){s.Uptime=list.Count==0?"—":((double)list.Count(i=>i.ok)/list.Count).ToString("P2");}
 static int Ms(string t){int n;return int.TryParse(t.Split(' ')[0],out n)?n:-1;}
 static void Record(Site s){var list=logs[s];var now=DateTime.UtcNow;list.RemoveAll(i=>i.when<now.AddDays(-1));var item=new Sample{when=now,state=s.State,code=s.Code,http=Ms(s.Web),ping=Ms(s.PingTime)};list.Add(item);Rate(s,list);DayRecord(s,item);Warn(s);
 string eventText=Transition(s,item);if(eventText!=null){alerts++;Notify(s,eventText);Dispatch(s,eventText,item.ok?1:0);if(!testing){tray.ShowBalloonTip(6000,item.ok?"Monitor normalizado":"Falha detectada",new Uri(s.Url).Authority+" • "+s.State+" • "+s.Code,item.ok?Forms.ToolTipIcon.Info:Forms.ToolTipIcon.Warning);if(Get<CheckBox>("Sound").IsChecked==true&&!item.ok)System.Media.SystemSounds.Exclamation.Play();}}
 try{var path=History(s);string line=now.Ticks+"|"+item.state+"|"+item.code+"|"+item.http+"|"+item.ping+Environment.NewLine;File.AppendAllText(path,line);if(new FileInfo(path).Length>524288){File.WriteAllLines(path+".tmp",list.Select(i=>i.when.Ticks+"|"+i.state+"|"+i.code+"|"+i.http+"|"+i.ping));File.Replace(path+".tmp",path,null);}}catch{diskError="Falha ao salvar histórico";}}
 static void Draw(){var c=Get<Canvas>("Plot");c.Children.Clear();var events=Get<ListBox>("Events");events.Items.Clear();Text("Heading","Ocorrências • 24 h");var s=grid.SelectedItem as Site;Text("Detail",s==null?"Selecione um monitor":s.Url);Text("Stats","Uptime = percentual de verificações online nas últimas 24 horas");if(s==null||!logs.ContainsKey(s))return;bool extended=LongView(s);var data=logs[s];if(data.Count==0)return;
 if(!extended){var notes=new List<string>();bool down=false;foreach(var i in data){if(i.ok==down){notes.Add(i.when.ToLocalTime().ToString("dd/MM HH:mm:ss")+"    "+(i.ok?"Normalizado":i.state+" • "+i.code));down=!i.ok;}}
 foreach(var note in notes.AsEnumerable().Reverse().Take(100))events.Items.Add(note);if(notes.Count==0)events.Items.Add("Nenhuma falha registrada");}
 var samples=data.Skip(Math.Max(0,data.Count-60)).ToArray();int max=Math.Max(1,samples.Max(i=>Math.Max(i.http,i.ping)));Text("Stats",data.Count+" verificações (24h)  •  "+data.Count(i=>!i.ok)+" falhas  •  escala: 0 a "+max+" ms  •  TLS: "+s.TLS);
 double width=Math.Max(1,c.ActualWidth-12);for(int k=0;k<samples.Length;k++){var i=samples[k];double x=6+k*width/Math.Max(1,samples.Length-1);if(!i.ok)c.Children.Add(new Shape.Line{X1=x,X2=x,Y1=0,Y2=66,Stroke=Brushes.IndianRed,StrokeThickness=3,Opacity=.6});
 for(int j=0;j<2;j++){int n=j==0?i.http:i.ping;if(n<0)continue;double y=60-54.0*n/max;Brush color=j==0?Brushes.RoyalBlue:Brushes.Teal;if(k>0){int p=j==0?samples[k-1].http:samples[k-1].ping;if(p>=0)c.Children.Add(new Shape.Line{X1=x-width/(samples.Length-1),X2=x,Y1=60-54.0*p/max,Y2=y,Stroke=color,StrokeThickness=2});}var dot=new Shape.Ellipse{Width=6,Height=6,Fill=color,ToolTip=i.when.ToLocalTime().ToString("HH:mm:ss")+(j==0?" • HTTP ":" • Ping ")+n+" ms"};Canvas.SetLeft(dot,x-3);Canvas.SetTop(dot,y-3);c.Children.Add(dot);}}}
 static void CheckFeatures(){grid.SelectedIndex=0;Draw();var s=rows[0];if(logs[s].Count!=3||logs[s][1].ok||!logs[s][2].ok||Get<ListBox>("Events").Items.Count!=2||Get<Canvas>("Plot").Children.Count<6||alerts!=0||!rows.Last().TLS.EndsWith(" dias")||diskError!="")throw new Exception("History/alerts/TLS: "+logs[s].Count+" "+alerts+" "+rows.Last().TLS+diskError);Hide();if(w.IsVisible||!tray.Visible)throw new Exception("Tray");Show();if(!w.IsVisible)throw new Exception("Restore");}
}
