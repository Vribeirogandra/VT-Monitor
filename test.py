from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
import os,subprocess,threading,tempfile,zipfile,socket
from pathlib import Path
import json
received=[]
class Handler(BaseHTTPRequestHandler):
 def do_POST(self):
  assert self.path in ['/hook','/mail','/wa'];received.append(json.loads(self.rfile.read(int(self.headers['Content-Length']))));self.send_response(204);self.end_headers()
 def do_GET(self):
  global count
  n=int(self.path[1:]);count+=int(n==200)
  self.send_response(503 if n==200 and count==2 else n);self.end_headers()
count=0
server=ThreadingHTTPServer(('127.0.0.1',0),Handler)
threading.Thread(target=server.serve_forever,daemon=True).start()
s=socket.socket();s.bind(('127.0.0.1',0))
urls=['http://127.0.0.1:%d/%d'%(server.server_port,n) for n in (200,403,503)]+['http://127.0.0.1:%d/'%s.getsockname()[1],'https://www.google.com']
with zipfile.ZipFile('VTMonitor-3.2.zip','w',compression=zipfile.ZIP_DEFLATED) as z:
 for name in ['VTMonitor.exe','README.md','LICENSE']:
  z.write(name)
 for name in ['Channels.cs','Direct.cs','Features.cs','Monitor.cs','Settings.cs','Smtp.cs','V3.cs','View.xaml','build.cmd','test.py','README.md','LICENSE']:
  z.write(name,'src/'+name)
with tempfile.TemporaryDirectory(dir=os.environ.get('TMPDIR')) as d:
 with zipfile.ZipFile('VTMonitor-3.2.zip') as z:assert not z.testzip();z.extractall(d)
 report=Path(d)/'test.txt'
 p=subprocess.run([str(Path(d)/'VTMonitor.exe'),'--self-test',str(report),*urls],timeout=85)
 text=report.read_text(encoding='utf-8-sig');print(text);p.check_returncode()
 if 'Online | 200' not in text.splitlines()[-1]:print(Path(str(report)+'.cfg.log').read_text(encoding='utf8')[-1700:]);raise RuntimeError('HTTPS')
 for line,status in zip(text.splitlines(),['Online | 200','Restrito | 403','Erro HTTP | 503','Offline']):assert status in line and line.endswith(' ms'),line
 assert [i['channel'] for i in received[:2]]==['WhatsApp','E-mail'];print('Webhooks locais, TLS, TCP, ping, grupos, relatórios e períodos OK');print('cycles',count);assert count==3
 assert len(received)==4 and received[2]['message']['toRecipients'][0]['emailAddress']['address']=='qa@example.invalid' and received[3]['template']['components'][0]['parameters'][2]['text']=='Normalizado'
 print('Microsoft Graph and WhatsApp template payloads received on loopback')
 import email,email.policy
 messages=list(Path(d).glob('pickup/*.eml'));assert len(messages)==1
 msg=email.message_from_bytes(messages[0].read_bytes(),policy=email.policy.default);assert str(msg['From'])=='sender@example.invalid' and str(msg['To'])=='qa@example.invalid' and 'Normalização' in msg.get_content()
 print('SMTP local MIME validated;',Path(str(report)+'.cfg.tls').read_text())
 print('ZIP, WPF, HTTP, ICMP, persistence, validation, removal, timer OK')
