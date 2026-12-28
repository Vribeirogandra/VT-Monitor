using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Diagnostics;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Threading;
public class Site {
 public string Group{get;set;} public string Uptime{get;set;} public string TLS{get;set;} public string Url{get;set;} public string State{get;set;} public string Code{get;set;} public string Web{get;set;} public string Time{get;set;} public string PingTime{get;set;} public string Ink{get;set;} public string Tint{get;set;}
 public Site(string url){Url=url;Uptime=TLS="—";State="Aguardando";Ink="#425981";Tint="#EDF3FF";Code=Web=Time=PingTime="—";}
}
partial class MonitorApp {
 static Window w; static TextBox input; static DataGrid grid; static ComboBox period;
 static ObservableCollection<Site> rows=new ObservableCollection<Site>();
 static string file; static bool loading=true,closing=false; static int running;
 static DispatcherTimer timer=new DispatcherTimer(); static SemaphoreSlim slots=new SemaphoreSlim(8);
 static HttpClient client=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=true,MaxAutomaticRedirections=8}){Timeout=TimeSpan.FromSeconds(10)};
 static T Get<T>(string n){return (T)w.FindName(n);}
 static void Text(string name,string value){Get<TextBlock>(name).Text=value;}
 static void Update(){
 Text("Total",grid.Items.Count.ToString());Text("Good",grid.Items.Cast<Site>().Count(x=>x.State=="Online").ToString());Text("Bad",grid.Items.Cast<Site>().Count(x=>x.Time!="—" && x.State!="Online").ToString());
 Get<StackPanel>("Empty").Visibility=rows.Count==0?Visibility.Visible:Visibility.Collapsed;
 Get<Button>("Check").IsEnabled=running==0 && rows.Count>0;
 Get<Button>("Remove").IsEnabled=grid.SelectedItem!=null;
 Text("Message",diskError!=""?diskError:running>0?"Verificando sites…":rows.Count==0?"Aguardando um endereço":"Ativo  •  Selecione um site para ver o histórico");
 }
 static string Normalize(string s){s=s.Trim();if(s.Length==0 || s.Any(char.IsWhiteSpace) || s.Contains("\\"))return null;if(s.StartsWith("tcp://")||s.StartsWith("ping://"))return Endpoint(s);if(!s.Contains("://"))s="https://"+s;
 Uri u;if(!Uri.TryCreate(s,UriKind.Absolute,out u)|| (u.Scheme!="https" && u.Scheme!="http") || u.UserInfo!="" || u.Host=="" || u.Port==0)return null;return u.AbsoluteUri.Split('#')[0];}
 static bool Save(){try{Directory.CreateDirectory(Path.GetDirectoryName(file));File.WriteAllLines(file+".new",new[]{period.SelectedIndex.ToString()}.Concat(rows.Select(x=>x.Url+"\t"+x.Group)));if(File.Exists(file))File.Replace(file+".new",file,null);else File.Move(file+".new",file);return true;}catch(Exception e){Text("Message","Não foi possível salvar: "+e.Message);return false;}}
 static void Load(){if(File.Exists(file)){var lines=File.ReadAllLines(file);int idx;if(lines.Length>0 && int.TryParse(lines[0],out idx)&&idx>=0&&idx<4)period.SelectedIndex=idx;foreach(var line in lines.Skip(1)){var fields=line.Split('\t');var url=Normalize(fields[0]);if(url!=null&&!rows.Any(x=>x.Url==url)){var record=Restore(url);record.Group=Clean(fields.Length>1?fields[1]:null);rows.Add(record);}}}}
 static void Add(){var k=Get<ComboBox>("Kind").SelectedIndex;string url=Normalize((k==1?"ping://":k==2?"tcp://":"")+input.Text.Trim());if(url==null){Text("Message","Endereço inválido. Confira o tipo e, para TCP, informe host:porta.");return;}if(rows.Any(x=>x.Url==url)){Text("Message","Este endereço já está cadastrado.");return;}
 var s=Restore(url);s.Group=Clean(Get<ComboBox>("Group").Text);rows.Add(s);if(!Save()){rows.Remove(s);return;}Groups(null);grid.SelectedItem=s;input.Clear();grid.ScrollIntoView(s);Start(new[]{s});}
 static void Remove(bool ask){var s=grid.SelectedItem as Site;if(s==null)return;if(ask && MessageBox.Show(w,"Remover do monitoramento?\n"+s.Url,"VT Monitor",MessageBoxButton.YesNo,MessageBoxImage.Question)!=MessageBoxResult.Yes)return;int index=rows.IndexOf(s);rows.Remove(s);if(!Save()){rows.Insert(index,s);return;}logs.Remove(s);daily.Remove(s);Groups(null);Draw();Update();}
 static async Task<string> PingHost(string host){try{using(var p=new Ping()){var r=await p.SendPingAsync(host,2500).ConfigureAwait(false);if(r.Status==IPStatus.Success)return r.RoundtripTime+" ms";}}catch(Exception){}return "Sem retorno";}
 static async Task Probe(Site s){await slots.WaitAsync();try{if(closing||!rows.Contains(s))return;
 if(s.Url.StartsWith("tcp:")||s.Url.StartsWith("ping:")){await NetworkProbe(s);return;}var cert=Certificate(s);var ping=Task.Run(()=>PingHost(new Uri(s.Url).DnsSafeHost));var clock=Stopwatch.StartNew();string code="Sem conexão",state="Offline",web="—";
 try{using(var r=await client.GetAsync(s.Url,HttpCompletionOption.ResponseHeadersRead)){int c=(int)r.StatusCode;code=c.ToString();state=c<400?"Online":c==401||c==403?"Restrito":"Erro HTTP";web=clock.ElapsedMilliseconds+" ms";}}
 catch(TaskCanceledException){code="Tempo limite";}catch(Exception e){if(file.EndsWith(".cfg"))System.IO.File.AppendAllText(file+".log",e.ToString());var err=e.GetBaseException();if(err is System.Net.Sockets.SocketException && ((System.Net.Sockets.SocketException)err).SocketErrorCode==System.Net.Sockets.SocketError.HostNotFound)code="Erro DNS";else if(err is System.Security.Authentication.AuthenticationException)code="Erro TLS";}
 string ms=await Task.WhenAny(ping,Task.Delay(3500))==ping?await ping:"Sem retorno";
 s.TLS=await cert;if(closing || !rows.Contains(s))return;s.Web=web;s.Code=code;s.State=state;s.PingTime=ms;s.Time=DateTime.Now.ToString("HH:mm:ss");s.Ink=state=="Online"?"#006849":state=="Offline"?"#AA2638":"#924D0A";s.Tint=state=="Online"?"#DCF7EB":state=="Offline"?"#FFE3E8":"#FFF0D3";
 Record(s);grid.Items.Refresh();Draw();Update();}finally{slots.Release();}}
 static void Schedule(){timer.Stop();if(!closing&&running==0) {timer.Interval=TimeSpan.FromSeconds(new[]{15,30,60,300}[period.SelectedIndex]);timer.Start();}}
 static async void Start(Site[] sites){timer.Stop();running++;Update();try{await Task.WhenAll(sites.Select(Probe));}finally{running--;if(!closing){Update();Schedule();}}}
 static void Verify(){if(running==0)Start(rows.ToArray());}
 static async Task Wait(){for(int i=0;i<400 && running>0;i++)await Task.Delay(50);if(running!=0)throw new Exception("Timeout");}
 static async void Test(string[] a){try{
 Seed(file);Load();if(rows.Count!=1||rows[0].Url!="https://www.google.com/"||settings.sender!=""||settings.smtpUser!=""||settings.smtpPassword!=""||settings.refresh!=""||settings.token!=""||settings.mail||settings.wa||settings.smtp||hooks.Any(h=>h!=""))throw new Exception("First run defaults");
 rows.Clear();Save();Seed(file);Load();if(rows.Count!=0)throw new Exception("Removed Google restored");
 if(new System.Windows.Interop.WindowInteropHelper(w).Handle==IntPtr.Zero)throw new Exception("HWND");
 foreach(string url in a.Skip(2)){input.Text=url;Get<Button>("Add").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));}await Wait();if(rows.Count!=a.Length-2)throw new Exception("Add");input.Text=a[2];Add();input.Text="ftp://example.org";Add();if(rows.Count!=a.Length-2)throw new Exception("Validation");
 period.SelectedIndex=0;rows.Clear();Load();if(rows.Count!=a.Length-2||period.SelectedIndex!=0)throw new Exception("Persistence");Verify();await Wait();string before=rows[0].Time;await Task.Delay(16000);await Wait();if(rows[0].Time==before)throw new Exception("Automatic refresh failed");CheckFeatures();await VerifyV3();await VerifyDirect();await VerifySmtp();var report=rows.Select(x=>x.Url+" | "+x.State+" | "+x.Code+" | "+x.Web+" | "+x.PingTime).ToArray();grid.SelectedIndex=0;Remove(false);if(rows.Count!=a.Length-3||File.ReadAllLines(file).Length!=rows.Count+1||!timer.IsEnabled)throw new Exception("Remove or timer");File.WriteAllLines(a[1],report);w.Close();if(timer.IsEnabled)Environment.ExitCode=2;
 }catch(Exception e){File.WriteAllText(a[1],e.ToString());Environment.ExitCode=1;w.Close();}}
 [STAThread] static int Main(string[] args){bool test=args.Length>=3 && args[0]=="--self-test";using(var mutex=new Mutex(false,"Local\\VTMonitor_"+(test?Guid.NewGuid().ToString():Environment.UserName))){try{if(!mutex.WaitOne(0)){MessageBox.Show("O VT Monitor já está aberto.");return 0;}}catch(AbandonedMutexException){}
 try{file=test?args[1]+".cfg":Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"VTMonitor","sites.txt");ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;client.DefaultRequestHeaders.UserAgent.ParseAdd("VTMonitor/3.2");
 var app=new Application();using(var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream("Main.xaml"))w=(Window)XamlReader.Load(stream);
 input=Get<TextBox>("Input");grid=Get<DataGrid>("Sites");period=Get<ComboBox>("Period");grid.ItemsSource=rows;Init(test);Setup();Load();Groups(null);loading=false;
 input.TextChanged+=(o,e)=>Get<TextBlock>("Hint").Visibility=input.Text.Length==0?Visibility.Visible:Visibility.Hidden;input.KeyDown+=(o,e)=>{if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;Add();}};
 Get<Button>("Add").Click+=(o,e)=>Add();Get<Button>("Check").Click+=(o,e)=>Verify();Get<Button>("Remove").Click+=(o,e)=>Remove(true);grid.SelectionChanged+=(o,e)=>{Get<Button>("Remove").IsEnabled=grid.SelectedItem!=null;Draw();};
 period.SelectionChanged+=(o,e)=>{if(!loading){Schedule();Save();}};timer.Tick+=(o,e)=>Verify();w.Closed+=(o,e)=>{closing=true;timer.Stop();client.Dispose();tray.Dispose();};bool started=false;w.Loaded+=(o,e)=>{if(started)return;started=true;input.Focus();if(rows.Count>0)grid.SelectedIndex=0;Draw();if(!test && args.Contains("--tray"))Hide();Update();if(test)Test(args);else Verify();};app.Run(w);return Environment.ExitCode;
 }catch(Exception e){if(test)File.WriteAllText(args[1],e.ToString());else MessageBox.Show(e.Message,"VT Monitor");return 1;}}}
}
