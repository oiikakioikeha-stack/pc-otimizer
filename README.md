# Ultimate PC Optimizer AI

Aplicativo para Windows (x64) em C# / .NET com WinUI 3 que analisa o computador, mostra o uso de CPU e RAM em tempo real, gerencia a inicialização do Windows, mantém um histórico de alterações e oferece um assistente de IA.

> **Status: MVP em desenvolvimento e ainda não compilado.** O código foi escrito em um ambiente Linux sem o SDK do .NET, então nenhuma linha foi compilada ou executada localmente. O primeiro build real acontece no GitHub Actions (runner Windows). Espere erros de compilação na primeira execução do workflow e corrija-os antes de confiar no app.

## O que está implementado (MVP)

- **Painel:** uso de CPU e RAM atualizado em tempo real (APIs `GetSystemTimes` e `GlobalMemoryStatusEx`).
- **Análise do hardware:** processador, núcleos/threads, GPU(s) e fabricante, RAM (capacidade, velocidade, módulos), placa-mãe, BIOS, discos físicos (SSD/HDD), volumes, versão do Windows. Tudo lido via WMI; o que não puder ser lido aparece como "não disponível".
- **Recomendações:** regras determinísticas sobre os dados coletados (RAM insuficiente, XMP/EXPO desativado, muitos itens de inicialização, pouco espaço em disco, apenas gráficos integrados etc.). São apenas informativas.
- **Inicialização:** lista os itens de `Run` (HKCU e HKLM) e permite ativar/desativar usando o mesmo mecanismo do Gerenciador de Tarefas (`StartupApproved`). Desativar não apaga a entrada, e ativar remove a substituição, o que é reversível.
- **Ponto de restauração:** criação manual antes de alterações (requer administrador e Proteção do Sistema ativa).
- **Histórico de alterações:** toda alteração é registrada em `%LOCALAPPDATA%\PcOptimizer\journal.jsonl` e aparece em Configurações.
- **Assistente IA:** conversa com um modelo rodando localmente via Ollama (sem chave) ou com qualquer API compatível com OpenAI (exige chave). O assistente recebe os dados coletados do computador como contexto.

## O que ainda NÃO está implementado

Para não criar expectativas falsas, estes itens do escopo original ficaram de fora do MVP:

- Game Optimizer (detecção de jogos Steam/Epic/Xbox/Riot/Battle.net, perfis por jogo, prioridades de processo durante jogo).
- Otimização de rede para jogos (latência, perda de pacotes, DNS, adaptador).
- Monitoramento durante jogos (FPS, frametime, temperaturas, VRAM por processo).
- Sistema de comparação antes/depois com medições.
- Ajustes de GPU e de plano de energia (hoje só leitura).
- Limpeza de arquivos temporários, tarefas agendadas, serviços não essenciais.
- ULTIMATE OPTIMIZATION (fluxo automático com seleção de ações).
- Testes automatizados.

## Limitações conhecidas

- **VRAM:** `Win32_VideoController.AdapterRAM` é de 32 bits e pode mostrar no máximo 4 GB. O app exibe esse valor com essa observação.
- **Temperaturas:** não lidas nesta versão.
- **IA local:** modelos open source que rodam em PCs comuns são bem menores que modelos de nuvem. Para programação, `qwen2.5-coder` é uma boa escolha local, mas não substitui um modelo de ponta em raciocínio geral.
- **Ponto de restauração:** o Windows limita a frequência de criação; a falha é reportada, não ignorada.
- **Windows 10/11:** a compatibilidade ainda precisa ser verificada no primeiro build e em testes reais.

## Como obter o .exe

1. Faça push para `main` (ou `master`), ou execute o workflow manualmente em **Actions → Build Windows app → Run workflow**.
2. Ao terminar, baixe o artefato `PcOptimizer-win-x64` (um `.zip`).
3. Extraia a pasta inteira e execute `PcOptimizer.exe`. O app é *self-contained*: não precisa instalar o .NET, mas a pasta precisa ficar junta.

Para compilar localmente em um PC Windows com o Visual Studio 2022 (17.12 ou mais recente, com a carga de trabalho de desenvolvimento para desktop .NET e WinUI) ou com o .NET SDK:

```powershell
dotnet publish src/PcOptimizer/PcOptimizer.csproj -c Release -r win-x64 --self-contained true -p:Platform=x64 -o publish
```

## Como configurar a IA

### Opção 1: local, sem chave (padrão)

1. Instale o Ollama em [ollama.com](https://ollama.com).
2. Escolha o modelo conforme a RAM:
   - até 8 GB: `qwen2.5-coder:1.5b`
   - de 8 a 16 GB: `qwen2.5-coder:3b`
   - acima de 16 GB: `qwen2.5-coder:7b`
3. Baixe o modelo: `ollama pull qwen2.5-coder:7b`
4. Abra o app, vá em **Configurações** e confirme o nome do modelo.

O Ollama precisa estar em execução em `http://localhost:11434`, que é o endereço padrão.

### Opção 2: API compatível com OpenAI (exige chave)

1. Em **Configurações**, escolha "API compatível com OpenAI".
2. Informe a URL base, o modelo e a API key, e clique em **Salvar**.
3. A chave é guardada criptografada com DPAPI, vinculada ao seu usuário do Windows. Ela não fica em texto puro e não é enviada a ninguém além do endereço configurado.

## Segurança e reversão

- Nenhuma otimização é aplicada automaticamente. Recomendações são apenas informativas.
- O app não desativa Windows Defender, firewall, Windows Update, serviços essenciais, drivers nem recursos de acessibilidade.
- Alterações de inicialização são reversíveis e registradas no histórico.
- Alterações em HKLM e criação de ponto de restauração exigem executar como administrador.

## Estrutura do código

```
src/PcOptimizer/
  Core/Hardware     leitura de hardware (WMI) e modelo de dados
  Core/Monitoring   CPU e RAM em tempo real (APIs do Windows)
  Core/Diagnostics  regras de recomendação sobre os dados coletados
  Core/Startup      itens de inicialização (Registro, StartupApproved)
  Core/Safety       journal de alterações, ponto de restauração, checagem de admin
  Core/Settings     configurações e armazenamento criptografado da API key
  Core/Ai           provedores de IA (Ollama, OpenAI-compatível) e prompt do sistema
  Views/            páginas da interface (Painel, Inicialização, Assistente, Configurações)
```

## Próximos passos sugeridos

1. Fazer o primeiro build no Actions e corrigir erros de compilação.
2. Testar em Windows 10 e Windows 11, em conta padrão e como administrador.
3. Adicionar testes unitários para as regras de `Diagnostician` e para `StartupManager`.
4. Implementar Game Optimizer e monitoramento durante jogos, começando pela detecção da Steam e de pastas manuais.
