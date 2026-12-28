using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using System.Text;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using Microsoft.Win32;
using System.Web.Script.Serialization;
partial class MonitorApp {
 static JavaScriptSerializer json=new JavaScriptSerializer();
 static void Seed(string path){if(!File.Exists(path))File.WriteAllLines(path,new[]{"1","https://www.google.com/"});}
 static void Store(string path,string value){File.WriteAllText(path+".new",value);if(File.Exists(path))File.Replace(path+".new",path,null);else File.Move(path+".new",path);}
 static string Clean(string name){name=(name??"").Trim().Replace('\t',' ').Replace('\r',' ').Replace('\n',' ');return name==""||name=="Todos"?"Sem cliente":name.Substring(0,Math.Min(60,name.Length));}
 static void Groups(string chosen){var names=rows.Select(i=>i.Group).Concat(new[]{"Sem cliente"}).Distinct().OrderBy(i=>i).ToList();var g=Get<ComboBox>("Group");string prev=g.Text;g.ItemsSource=names;g.Text=Clean(prev);var list=Get<ComboBox>("Filter");list.ItemsSource=new[]{"Todos"}.Concat(names);list.SelectedItem=names.Contains(chosen)?chosen:"Todos";}
 static bool dark;
 static void Theme(bool mode){dark=mode;string[] colors=dark?new[]{"#0D1829","#182B42","#EDF6FF","#B6C9DF","#203750"}:new[]{"#F1F5FA","#FFFFFF","#152947","#50637C","#F5F8FD"};int i=0;foreach(string key in new[]{"Base","Card","Ink","Muted","Panel"})w.Resources[key]=new SolidColorBrush((Color)ColorConverter.ConvertFromString(colors[i++]));TextButton("Theme",dark?"Tema claro":"Tema escuro");}
 static void TextButton(string key,string val){Get<Button>(key).Content=val;}
 static void Setup(){Theme(File.Exists(file+".dark"));LoadChannels();ReadDirect();Get<Button>("Theme").Click+=(o,e)=>{Theme(!dark);try{if(dark)Store(file+".dark","1");else File.Delete(file+".dark");}catch{diskError="Tema não salvo";}};
 Get<ComboBox>("Filter").SelectionChanged+=(o,e)=>{var name=Get<ComboBox>("Filter").SelectedItem as string;grid.Items.Filter=z=>name==null||name=="Todos"||((Site)z).Group==name;if(grid.Items.Count>0)grid.SelectedIndex=0;Update();Draw();};
 Get<ComboBox>("Kind").SelectionChanged+=(o,e)=>Text("Hint",new[]{"https://www.google.com/","IP ou nome do servidor","Servidor e porta, por exemplo: servidor:443"}[Get<ComboBox>("Kind").SelectedIndex]);
 Get<ComboBox>("Range").SelectionChanged+=(o,e)=>Draw();Get<Button>("Alerts").Click+=(o,e)=>Settings();Get<Button>("Report").Click+=(o,e)=>Export();
 Get<Button>("Assign").Click+=(o,e)=>{var s=grid.SelectedItem as Site;if(s==null){Text("Message","Selecione um monitor.");return;}var target=Clean(Get<ComboBox>("Group").Text);if(!testing&&MessageBox.Show(w,"Associar "+s.Url+" a "+target+"?","Cliente",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;var old=s.Group;s.Group=target;if(!Save()){s.Group=old;return;}Groups(target);grid.SelectedItem=s;grid.Items.Refresh();};}
 static string Endpoint(string value){Uri u;if(!Uri.TryCreate(value,UriKind.Absolute,out u)||u.Host==""||u.UserInfo!=""||u.Query!=""||u.Fragment!=""||u.AbsolutePath!="/"||u.HostNameType==UriHostNameType.Basic)return null;if(u.Scheme=="tcp"?u.Port<1:u.Port!=-1)return null;return u.Scheme+"://"+u.Authority;}
 static async Task NetworkProbe(Site s){var uri=new Uri(s.Url);bool tcp=uri.Scheme=="tcp";var ping=Task.Run(()=>PingHost(uri.DnsSafeHost));var sw=Stopwatch.StartNew();bool ok=false;string web="—";
 if(tcp)using(var conn=new TcpClient(uri.HostNameType==UriHostNameType.IPv6?AddressFamily.InterNetworkV6:AddressFamily.InterNetwork)){try{var job=conn.ConnectAsync(uri.DnsSafeHost,uri.Port);if(await Task.WhenAny(job,Task.Delay(4500))==job){await job;ok=true;web=sw.ElapsedMilliseconds+" ms";}}catch{}}
 string ms=await Task.WhenAny(ping,Task.Delay(3500))==ping?await ping:"Sem retorno";if(closing||!rows.Contains(s))return;if(!tcp)ok=Ms(ms)>=0;s.PingTime=ms;s.Web=web;s.State=ok?"Online":"Offline";s.Code=tcp?(ok?"TCP aberto":"Falha TCP"):(ok?"ICMP OK":"Sem ICMP");s.Time=DateTime.Now.ToString("HH:mm:ss");s.Ink=ok?"#006849":"#AA2638";s.Tint=ok?"#DCF7EB":"#FFE3E8";Record(s);grid.Items.Refresh();Draw();Update();}
 public class Day {public int total,up;public long latency;public int measured;public void Add(Sample a){total++;if(a.ok)up++;int ms=a.http>=0?a.http:a.ping;if(ms>=0){latency+=ms;measured++;}}public string Rate(){return total==0?"—":((double)up/total).ToString("P2");}}
 static Dictionary<Site,SortedDictionary<string,Day>> daily=new Dictionary<Site,SortedDictionary<string,Day>>();
 static string DateKey(DateTime dt){return dt.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);}
 static void Tally(Site s,Sample a){var d=daily[s];string k=DateKey(a.when.ToLocalTime());if(!d.ContainsKey(k))d[k]=new Day();d[k].Add(a);}
 static void TrimDays(Site s){var data=daily[s];string first=DateKey(DateTime.Today.AddDays(-89));foreach(var k in data.Keys.Where(k=>String.CompareOrdinal(k,first)<0).ToArray())data.Remove(k);}
 static void LoadDays(Site s,List<Sample> samples){string path=History(s)+".days";daily[s]=new SortedDictionary<string,Day>();try{if(File.Exists(path))daily[s]=json.Deserialize<SortedDictionary<string,Day>>(File.ReadAllText(path))??new SortedDictionary<string,Day>();else foreach(var i in samples)Tally(s,i);TrimDays(s);}catch{diskError="Histórico diário indisponível";}}
 static void DayRecord(Site s,Sample a){Tally(s,a);TrimDays(s);try{Store(History(s)+".days",json.Serialize(daily[s]));}catch{diskError="Erro ao gravar histórico diário";}}
 static bool LongView(Site s){int n=Get<ComboBox>("Range").SelectedIndex*30;if(n<=0)return false;var box=Get<ListBox>("Events");Text("Heading","Uptime diário • "+n+" dias");foreach(var p in daily[s].Reverse().Where(k=>String.CompareOrdinal(k.Key,DateKey(DateTime.Today.AddDays(1-n)))>=0))box.Items.Add(p.Key+"    "+p.Value.Rate()+"    "+p.Value.total+" testes • "+(p.Value.total-p.Value.up)+" falhas");if(box.Items.Count==0)box.Items.Add("Sem medições");return true;}
 static string Html(string name){return WebUtility.HtmlEncode(name);}
 static string Monthly(string month){var sb=new StringBuilder("<!doctype html><meta charset=utf-8><title>VT Monitor</title><style>body{font:15px Segoe UI,sans-serif;color:#133456;margin:5%}h1{background:#102749;color:white;padding:24px}table{width:100%;border-collapse:collapse}td,th{padding:10px;border-bottom:1px solid #d6e1ed;text-align:left;overflow-wrap:anywhere}th{background:#edf4fb}h2{color:#066e70}</style><h1>VT Monitor · "+Html(month)+"</h1><p>Disponibilidade por verificações realizadas. Períodos sem medições não entram no cálculo. Últimos 90 dias de calendário, incluindo hoje. Agrupamento atual.</p>");
 foreach(var group in grid.Items.Cast<Site>().GroupBy(z=>z.Group)){sb.Append("<h2>"+Html(group.Key)+"</h2><table><tr><th>Monitor</th><th>Dias medidos</th><th>Testes</th><th>Falhas</th><th>Uptime</th><th>Média (ms)</th></tr>");foreach(var s in group){var days=daily[s].Where(p=>p.Key.StartsWith(month+"-")).Select(p=>p.Value).ToList();int n=days.Sum(d=>d.total),up=days.Sum(d=>d.up),m=days.Sum(d=>d.measured);sb.Append("<tr><td>"+Html(s.Url.Split('?')[0])+"</td><td>"+days.Count+"</td><td>"+n+"</td><td>"+(n-up)+"</td><td>"+new Day{total=n,up=up}.Rate()+"</td><td>"+(m==0?"—":(days.Sum(d=>d.latency)/(double)m).ToString("N1"))+"</td></tr>");}sb.Append("</table>");}return sb.ToString()+"<p>Tempo médio de resposta HTTP/TCP ou ping quando não há tempo de resposta. Gerado em "+DateTime.Now+".</p>";}
 static void Export(){var list=new ComboBox{ItemsSource=Enumerable.Range(0,4).Select(i=>DateKey(DateTime.Today.AddMonths(-i)).Substring(0,7)).Where(k=>String.CompareOrdinal(k,DateKey(DateTime.Today.AddDays(-89)).Substring(0,7))>=0),SelectedIndex=0,Margin=new Thickness(0,10,0,10)};var win=Dialog("Relatório mensal",380);var panel=(StackPanel)win.Content;panel.Children.Add(new TextBlock{Text="Mês do relatório • filtro de cliente atual"});panel.Children.Add(list);var btn=new Button{Content="Salvar relatório HTML",Padding=new Thickness(10)};panel.Children.Add(btn);btn.Click+=(o,e)=>{string month=(string)list.SelectedItem;var dlg=new SaveFileDialog{Filter="HTML|*.html",FileName="VT-"+month+".html"};if(dlg.ShowDialog(win)==true)try{File.WriteAllText(dlg.FileName,Monthly(month),Encoding.UTF8);win.Close();}catch(Exception ex){MessageBox.Show(ex.Message);}};win.ShowDialog();}
}
