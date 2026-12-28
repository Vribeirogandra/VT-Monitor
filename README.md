# VT Monitor

**Autor:** Victor Hugo Ribeiro Gandra

## Licença

O VT Monitor é software livre, distribuído sob a GNU General Public License, exclusivamente na versão 3 (`GPL-3.0-only`), sem garantia, nos termos do arquivo [LICENSE](LICENSE). O pacote ZIP contém o código-fonte correspondente em `src/`.

Monitor de disponibilidade para Windows, em C# e WPF. Na primeira execução há apenas um monitor: **Google**. Não são importadas contas, sites ou configurações de outras instalações. Se remover o Google, ele não será recriado ao reiniciar.

## Compilar e executar

No Windows 11 x64 com .NET Framework 4.8 e o compilador `csc.exe` do Framework64, abra o terminal na pasta do projeto:

```powershell
.\build.cmd
.\VTMonitor.exe
```

Cadastre um endereço HTTP/HTTPS, host para ping ou serviço TCP com porta. Use apenas destinos autorizados. Para continuar verificando em segundo plano, escolha **Enviar à bandeja**. Fechar a janela encerra o monitoramento.

O painel mostra a proporção de testes bem-sucedidos em 24 horas e as últimas 60 medições. Os resumos diários ficam disponíveis por até 90 dias. O relatório mensal em HTML respeita o filtro de cliente. Períodos sem medições não entram no cálculo.

## Privacidade e alertas

Os dados ficam em `%LOCALAPPDATA%\VTMonitor`. A lista de monitores e os históricos são arquivos locais; não inclua credenciais nas URLs. As configurações de canais usam DPAPI do usuário Windows. Não publique esses arquivos nem relatórios gerados.

Envios externos começam desativados. Em **Alertas**, defina as regras e configure apenas os canais desejados. A queda é confirmada após três falhas consecutivas por padrão. A recuperação e o aviso de expiração TLS podem ser notificados. Os destinatários são comuns a todos os monitores; use contatos internos autorizados.

- **SMTP**: servidor com STARTTLS, porta, conta, senha e destinatários. Verificar TLS não autentica. Testar envio envia uma mensagem real após confirmação.
- **Microsoft 365**: alternativa ao SMTP. Requer aplicativo público autorizado, permissões delegadas de leitura do próprio perfil e envio de e-mail, e login com a conta remetente.
- **WhatsApp Business**: requer configuração da Meta, token e modelo aprovado com cliente, monitor, situação e horário, nessa ordem.
- **Webhooks**: opcionais e independentes. Não duplique os envios do mesmo evento.

## Testes

Após compilar, execute `python test.py` com Python 3 no Windows. A suíte utiliza uma pasta temporária, serviços de teste em loopback, HTTPS do Google e verificação STARTTLS do servidor SMTP do Microsoft 365 sem login. As mensagens de teste ficam em receptores locais ou arquivos temporários. O ZIP gerado localmente não faz parte do repositório.
