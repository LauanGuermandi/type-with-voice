# Voice Typing MVP Tasks

## Execution Protocol (MANDATORY -- do not skip)

Implement these tasks with the `tlc-spec-driven` skill: **activate it by name and follow its Execute flow and Critical Rules.** Do not search for skill files by filesystem path. The skill is the source of truth for the full flow (per-task cycle, sub-agent delegation, the walk, check_proofs, the Verifier and the screens sub-agent).

**If the skill cannot be activated, STOP and tell the user - do not proceed without it.**

---

**Design**: `.specs/features/voice-typing-mvp/design.md`
**Status**: In Progress
**Approved**: 2026-12-24 - user: "aprovado, continue. no fim qual vai ser o tamanho total do app?"
**Build**: `test ! -f TypeWithVoice.slnx || dotnet build TypeWithVoice.slnx -warnaserror`; `test ! -f TypeWithVoice.slnx || dotnet format TypeWithVoice.slnx --verify-no-changes`
**Run unit**: `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-not-trait Category=Models`
**Run models**: `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-trait Category=Models`

O projeto ainda não existe. Por isso, o Build passa vazio até T1 criar a solução.

---

## Test Coverage Matrix

> Generated from spec - confirm before Execute. Guidelines found: none - strong defaults applied.

| Code Layer | Required Test Type | Coverage Expectation | Location Pattern | Run Command |
| ---------- | ------------------ | -------------------- | ---------------- | ----------- |
| Regras do Core | unit | Todos os ramos; 1:1 com os critérios | `tests/TypeWithVoice.Tests/**/*.cs` | `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-not-trait Category=Models` |
| Motores e Windows | integration | Caminho principal e falhas, com modelos e janelas reais | `tests/TypeWithVoice.Tests/**/*.cs`, `Category=Models` | `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-trait Category=Models` |
| Telas WPF | unit | Cada estado e controle | `tests/TypeWithVoice.Tests/Views/**/*.cs` | `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-not-trait Category=Models` |
| Scripts de treino | unit | Regras de dados e verificações de ambiente | `tests/TypeWithVoice.Tests/Tools/**/*.cs` | `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-not-trait Category=Models` |
| Estrutura do projeto | none | - (build gate only) | - | build gate only |

O nome de cada teste começa pelo ID do requisito, como `DICT-01 starts recording`.

## Gate Check Commands

> Confirmados em um protótipo com xUnit v3 no .NET 10, exceto os filtros por `Category`, conferidos em T1.

| Gate Level | When to Use | Command |
| ---------- | ----------- | ------- |
| Quick | Tarefas só com testes unitários | `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-not-trait Category=Models` |
| Full | Tarefas com motores, Windows ou treino | Quick e `DOTNET_CLI_UI_LANGUAGE=en dotnet test --solution TypeWithVoice.slnx --output Detailed --filter-trait Category=Models` |
| Build | T1 e fim de cada fase | Os dois comandos de Build e Full |

---

## Execution Plan

### Phase 1: Base

```
T1 → T2 → T3 → T4
```

### Phase 2: Voz

```
T4 → T5 → T6 → T7
```

### Phase 3: Texto

```
T7 → T8 → T9 → T10 → T11
```

### Phase 4: Ditado

```
T11 → T12 → T13 → T14 → T15 → T16 → T17
```

### Phase 5: Interface

```
T17 → T18 → T19 → T20 → T21 → T22 → T23
```

### Phase 6: Modelo

```
T23 → T24 → T25 → T26 → T27 → T28 → T29 → T30
```

### Phase 7: Nuvem e divulgação

```
T30 → T31 → T32 → T33 → T34 → T35 → T36 → T37
```

---

## Task Breakdown

### T1: Criar a solução e o executor de testes

**What**: Solução com Core, App e Tests, analisadores ligados e um teste de fumaça
**Where**: `TypeWithVoice.slnx`
**Depends on**: None
**Reuses**: None
**Requirement**: suporte às demais

**Done when**:

- [x] `dotnet build` termina sem avisos
- [x] `dotnet test` mostra uma linha `passed` por teste
- [x] Gate build passa, sem reduzir o total de testes

**Tests**: none
**Gate**: build

---

### T2: Criar ModelInstaller

**What**: Baixar, retomar e conferir por SHA-256 o pacote de um idioma
**Where**: `src/TypeWithVoice.Core/Models/ModelInstaller.cs`
**Depends on**: T1
**Reuses**: Contratos do Core já criados
**Requirement**: SETUP-02, SETUP-04, SETUP-05, EDGE-01

**Done when**:

- [x] Servidor HTTP local prova a retomada por bytes
- [x] 4 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T3: Criar SettingsStore

**What**: Ler e salvar as configurações, com OpenRouter desligado por padrão
**Where**: `src/TypeWithVoice.Core/Settings/SettingsStore.cs`
**Depends on**: T2
**Reuses**: Contratos do Core já criados
**Requirement**: CLOUD-01

**Done when**:

- [x] Arquivo ausente ou corrompido volta aos valores padrão
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T4: Criar LanguageSwitcher

**What**: Trocar de idioma e carregar somente os arquivos dele
**Where**: `src/TypeWithVoice.Core/Models/LanguageSwitcher.cs`
**Depends on**: T3
**Reuses**: Contratos do Core já criados
**Requirement**: SETUP-06

**Done when**:

- [x] O idioma anterior continua ativo se o download falhar
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T5: Criar AudioRecorder

**What**: Gravar do microfone em memória, com limite de 10 minutos
**Where**: `src/TypeWithVoice.Core/Audio/AudioRecorder.cs`
**Depends on**: T4
**Reuses**: Contratos do Core já criados
**Requirement**: DICT-06, DICT-08, EDGE-02, PRIV-03

**Done when**:

- [x] Fonte de áudio falsa prova limite e desconexão
- [x] 4 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T6: Criar ParakeetTranscriber

**What**: Transcrever trechos cortados nas pausas, só com CPU
**Where**: `src/TypeWithVoice.Core/Speech/ParakeetTranscriber.cs`
**Depends on**: T5
**Reuses**: Contratos do Core já criados
**Requirement**: DICT-07, DICT-12

**Done when**:

- [x] Áudio sintético em pt-BR e inglês é transcrito
- [x] 2 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: integration
**Gate**: full

---

### T7: Criar TermDictionary

**What**: Validar, salvar e aplicar termos e variantes
**Where**: `src/TypeWithVoice.Core/Terms/TermDictionary.cs`
**Depends on**: T6
**Reuses**: Contratos do Core já criados
**Requirement**: TERM-01, TERM-02, TERM-03, TERM-04, TERM-05

**Done when**:

- [x] Limites de 1, 60 e 61 caracteres têm teste
- [x] 5 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T8: Criar PromptBuilder

**What**: Montar a instrução de limpeza para cada tom, com a fala delimitada
**Where**: `src/TypeWithVoice.Core/Cleaning/PromptBuilder.cs`
**Depends on**: T7
**Reuses**: Contratos do Core já criados
**Requirement**: TONE-01, TEXT-06

**Done when**:

- [x] Limite entre 60 e 61 palavras tem teste
- [x] 2 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T9: Criar LocalCleaner

**What**: Limpar o texto com o modelo GGUF local
**Where**: `src/TypeWithVoice.Core/Cleaning/LocalCleaner.cs`
**Depends on**: T8
**Reuses**: Contratos do Core já criados
**Requirement**: TEXT-03, TEXT-08, TEXT-12

**Done when**:

- [x] A fala que antes gerou código agora é apenas reescrita
- [x] 3 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: integration
**Gate**: full

---

### T10: Criar LongSpeechCleaner

**What**: Limpar blocos em ordem e montar um único Markdown
**Where**: `src/TypeWithVoice.Core/Cleaning/LongSpeechCleaner.cs`
**Depends on**: T9
**Reuses**: Contratos do Core já criados
**Requirement**: TEXT-07

**Done when**:

- [x] Correção na divisa entre blocos tem teste
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T11: Criar FidelityChecker

**What**: Apontar números, links e termos que sumiram
**Where**: `src/TypeWithVoice.Core/Cleaning/FidelityChecker.cs`
**Depends on**: T10
**Reuses**: Contratos do Core já criados
**Requirement**: TEXT-09

**Done when**:

- [x] Número por extenso e em algarismo contam como iguais
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T12: Criar ToneResolver

**What**: Escolher o tom pelo app em uso
**Where**: `src/TypeWithVoice.Core/Tones/ToneResolver.cs`
**Depends on**: T11
**Reuses**: Contratos do Core já criados
**Requirement**: TONE-02, TONE-03, TONE-04, TONE-05, TONE-06

**Done when**:

- [x] Apps nativos e abas do navegador têm teste
- [x] 5 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T13: Criar TextInserter

**What**: Inserir o texto e restaurar a área de transferência
**Where**: `src/TypeWithVoice.Core/Windows/TextInserter.cs`
**Depends on**: T12
**Reuses**: Contratos do Core já criados
**Requirement**: DICT-03, DICT-04, DICT-09

**Done when**:

- [x] Uma janela de teste recebe o texto real
- [x] 3 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: integration
**Gate**: full

---

### T14: Criar GlobalHotkey

**What**: Registrar e trocar o atalho global
**Where**: `src/TypeWithVoice.Core/Windows/GlobalHotkey.cs`
**Depends on**: T13
**Reuses**: Contratos do Core já criados
**Requirement**: DICT-11, EDGE-03

**Done when**:

- [x] O atalho antigo deixa de responder
- [x] 2 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: integration
**Gate**: full

---

### T15: Criar DictationSession

**What**: Controlar os estados do ditado, falhas e texto original
**Where**: `src/TypeWithVoice.Core/Dictation/DictationSession.cs`
**Depends on**: T14
**Reuses**: Contratos do Core já criados
**Requirement**: DICT-01, DICT-02, DICT-05, DICT-10, PRIV-01, PRIV-02, PRIV-09, TEXT-10, TEXT-11

**Done when**:

- [x] Toda transição de estado tem teste
- [x] 9 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T16: Criar PrivacyLog

**What**: Registrar eventos sem conteúdo do cliente
**Where**: `src/TypeWithVoice.Core/Diagnostics/PrivacyLog.cs`
**Depends on**: T15
**Reuses**: Contratos do Core já criados
**Requirement**: PRIV-05

**Done when**:

- [x] Texto-isca e chave-isca não aparecem no log
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T17: Criar DictationFactory

**What**: Ligar os motores reais em um ditado completo local
**Where**: `src/TypeWithVoice.Core/Dictation/DictationFactory.cs`
**Depends on**: T16
**Reuses**: Contratos do Core já criados
**Requirement**: PRIV-04, PRIV-06, PRIV-07, PRIV-08

**Done when**:

- [x] Ditado completo roda sem conexão aberta pelo processo
- [x] 4 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: integration
**Gate**: full

---

### T18: Criar a marca

**What**: Definir logo, cores e fontes em um único arquivo
**Where**: `src/TypeWithVoice.App/Brand/Brand.xaml`
**Depends on**: T17
**Reuses**: Contratos do Core já criados
**Requirement**: BRAND-03

**Done when**:

- [x] Nenhuma outra tela define cor ou fonte própria
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T19: Criar os textos em dois idiomas

**What**: Reunir todos os textos da interface em português e inglês
**Where**: `src/TypeWithVoice.App/Localization/Strings.cs`
**Depends on**: T18
**Reuses**: Contratos do Core já criados
**Requirement**: SETUP-03

**Done when**:

- [x] Toda chave existe nos dois idiomas
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T20: Criar StatusOverlay

**What**: Mostrar etapas, avisos e botões de copiar
**Where**: `src/TypeWithVoice.App/Views/StatusOverlay.xaml`
**Depends on**: T19
**Reuses**: Contratos do Core já criados
**Requirement**: suporte às demais

**Done when**:

- [x] Cada estado da sessão tem teste de tela
- [x] A janela não rouba o foco do app em uso
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T21: Criar SetupWindow

**What**: Escolher o idioma e acompanhar o download
**Where**: `src/TypeWithVoice.App/Views/SetupWindow.xaml`
**Depends on**: T20
**Reuses**: Contratos do Core já criados
**Requirement**: SETUP-01, BRAND-02

**Done when**:

- [x] Erro, progresso e espaço insuficiente têm teste
- [x] 2 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T22: Criar SettingsWindow

**What**: Editar atalho, microfone, tons, idioma e dicionário
**Where**: `src/TypeWithVoice.App/Views/SettingsWindow.xaml`
**Depends on**: T21
**Reuses**: Contratos do Core já criados
**Requirement**: TERM-06, EDGE-04

**Done when**:

- [x] Todos os controles são alcançáveis em 800 x 600
- [x] 2 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T23: Criar o ícone da bandeja

**What**: Iniciar o app e abrir as telas pela bandeja
**Where**: `src/TypeWithVoice.App/TrayIcon.cs`
**Depends on**: T22
**Reuses**: Contratos do Core já criados
**Requirement**: suporte às demais

**Done when**:

- [x] App ditando de ponta a ponta com o modelo pronto
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T24: Criar o comando de avaliação

**What**: Rodar 100 casos por idioma e medir fatos, ordem e acréscimos
**Where**: `tools/Evaluate/Program.cs`
**Depends on**: T23
**Reuses**: Contratos do Core já criados
**Requirement**: MODEL-01, MODEL-02

**Done when**:

- [x] Casos com erros plantados são reprovados
- [x] 2 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T25: Criar o teste de velocidade

**What**: Medir voz e texto no computador onde roda
**Where**: `tools/Benchmark/Program.cs`
**Depends on**: T24
**Reuses**: Contratos do Core já criados
**Requirement**: suporte às demais

**Done when**:

- [x] Gera uma pasta que roda no notebook sem instalar nada
- [ ] Resultado do notebook registrado antes de T28
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T26: Criar o gerador de dados

**What**: Criar pares de fala bagunçada e texto correto, sem repetir a avaliação
**Where**: `tools/training/generate.py`
**Depends on**: T25
**Reuses**: Contratos do Core já criados
**Requirement**: MODEL-04

**Done when**:

- [x] Verificação automática contra os casos da avaliação
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: full

---

### T27: Criar a verificação do ambiente de treino

**What**: Conferir GPU e 15 GB livres antes de baixar qualquer coisa
**Where**: `tools/training/preflight.py`
**Depends on**: T26
**Reuses**: Contratos do Core já criados
**Requirement**: suporte às demais

**Done when**:

- [x] Sem espaço, para com mensagem e não baixa nada
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: full

---

### T28: Criar o script de treino

**What**: Ajustar o Qwen3.5 0.8B com LoRA na RTX 3050
**Where**: `tools/training/train.py`
**Depends on**: T27
**Reuses**: Contratos do Core já criados
**Requirement**: suporte às demais

**Done when**:

- [x] Um treino de 10 passos termina na placa de 8 GB
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: full

---

### T29: Criar a conversão para GGUF

**What**: Juntar o ajuste ao modelo e quantizar em Q4
**Where**: `tools/training/export.py`
**Depends on**: T28
**Reuses**: Contratos do Core já criados
**Requirement**: suporte às demais

**Done when**:

- [x] O modelo de 10 passos abre no LocalCleaner
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: full

---

### T37: Aplicar o visual premium

**What**: Grafite e champanhe nos temas claro e escuro, e cartão em formato de ingresso só com a parte de cima
**Where**: `src/TypeWithVoice.App/Brand/`
**Depends on**: T36
**Reuses**: Telas e estilos de T18 a T35
**Requirement**: BRAND-01, BRAND-03, BRAND-04, CARD-01, CARD-05

**Done when**:

- [x] Cada tela fotografada e olhada nos dois temas
- [x] Texto de cada seção legível sobre o fundo real, nos dois temas
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: full

---

### T30: Escolher o modelo padrão

**What**: Treinar por completo e adotar o ajustado somente se vencer
**Where**: `src/TypeWithVoice.Core/Models/default-model.json`
**Depends on**: T29
**Reuses**: Contratos do Core já criados
**Requirement**: MODEL-03, TEXT-01, TEXT-02, TEXT-04, TEXT-05

**Done when**:

- [x] Relatórios dos dois modelos guardados em `tools/Evaluate/reports/`
- [x] 10 ditados de aceite passam por inteiro
- [x] 5 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: integration
**Gate**: full

---

### T31: Criar ApiKeyStore

**What**: Guardar a chave cifrada para o usuário do Windows
**Where**: `src/TypeWithVoice.Core/Cloud/ApiKeyStore.cs`
**Depends on**: T30
**Reuses**: Contratos do Core já criados
**Requirement**: CLOUD-03

**Done when**:

- [x] A chave não aparece legível no arquivo
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T32: Criar OpenRouterCleaner

**What**: Limpar pelo OpenRouter e voltar ao modelo local em falhas
**Where**: `src/TypeWithVoice.Core/Cloud/OpenRouterCleaner.cs`
**Depends on**: T31
**Reuses**: Contratos do Core já criados
**Requirement**: CLOUD-04, CLOUD-05, CLOUD-06, CLOUD-07

**Done when**:

- [x] Servidor falso prova erro, demora e retenção zero
- [x] 4 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T33: Criar o painel do OpenRouter

**What**: Ligar com confirmação e escolher chave e modelo
**Where**: `src/TypeWithVoice.App/Views/OpenRouterPanel.xaml`
**Depends on**: T32
**Reuses**: Contratos do Core já criados
**Requirement**: CLOUD-02

**Done when**:

- [x] Cancelar a confirmação mantém desligado
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T34: Criar UsageStats

**What**: Somar palavras e tempo de gravação
**Where**: `src/TypeWithVoice.Core/Stats/UsageStats.cs`
**Depends on**: T33
**Reuses**: Contratos do Core já criados
**Requirement**: CARD-04

**Done when**:

- [x] O tempo economizado nunca é negativo
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T35: Criar o cartão de conquistas

**What**: Mostrar, salvar e copiar o cartão
**Where**: `src/TypeWithVoice.App/Views/AchievementsView.xaml`
**Depends on**: T34
**Reuses**: Contratos do Core já criados
**Requirement**: CARD-01, CARD-02, CARD-03, CARD-05, CARD-06

**Done when**:

- [x] O PNG tem 1080 x 1080
- [x] 5 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate quick passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: quick

---

### T36: Criar o instalador

**What**: Gerar o instalador com nome e logo
**Where**: `installer/TypeWithVoice.iss`
**Depends on**: T35
**Reuses**: Contratos do Core já criados
**Requirement**: BRAND-01

**Done when**:

- [x] Instala, abre a escolha de idioma e desinstala neste PC
- [x] 1 requisito(s) com teste próprio, de sucesso e de falha quando houver
- [x] Gate full passa, sem reduzir o total de testes

**Tests**: unit
**Gate**: full

---

## Checks

**C1** - WHEN the user reaches the language step of the installation THEN the system SHALL offer "Português (Brasil)" and "English". (SETUP-01, AC 1)
Proof: run unit | passed SETUP-01

**C2** - WHEN the user confirms a language THEN the system SHALL download only the model files listed for that language. (SETUP-02, AC 2)
Proof: run unit | passed SETUP-02

**C3** - WHEN the installation finishes THEN the system SHALL show its interface in the chosen language. (SETUP-03, AC 3)
Proof: run unit | passed SETUP-03

**C4** - IF the model download is interrupted THEN the system SHALL show "Tentar de novo" ("Try again" in English) and resume from the bytes already saved. (SETUP-04, AC 4)
Proof: run unit | passed SETUP-04

**C5** - IF a downloaded model file does not match its published SHA-256 THEN the system SHALL delete that file and show the retry button. (SETUP-05, AC 5)
Proof: run unit | passed SETUP-05

**C6** - WHEN the user changes the language in the settings THEN the system SHALL download the new language's files and load only those files. (SETUP-06, AC 6)
Proof: run unit | passed SETUP-06

**C7** - WHEN the user presses the shortcut while the system is idle THEN the system SHALL start recording from the selected microphone. (DICT-01, AC 1)
Proof: run unit | passed DICT-01

**C8** - WHEN the user presses the shortcut while recording THEN the system SHALL stop recording and write what was not written yet. (DICT-02, AC 2)
Proof: run unit | passed DICT-02

**C9** - WHEN the final text is ready THEN the system SHALL insert it at the cursor of the window that is in focus at that moment. (DICT-03, AC 3)
Proof: run models | passed DICT-03

**C10** - WHEN the text has been inserted THEN the system SHALL restore the clipboard content that existed before the insertion. (DICT-04, AC 4)
Proof: run models | passed DICT-04

**C11** - WHEN the user presses Esc while recording THEN the system SHALL stop recording and discard the audio not transcribed yet without inserting it. (DICT-05, AC 5)
Proof: run unit | passed DICT-05

**C12** - WHEN the audio waiting for transcription reaches 10 minutes THEN the system SHALL stop recording and transcribe it. (DICT-06, AC 6)
Proof: run unit | passed DICT-06

**C13** - IF the recording contains no speech THEN the system SHALL show "Nenhuma fala detectada" ("No speech detected" in English) without inserting text. (DICT-07, AC 7)
Proof: run models | passed DICT-07

**C14** - IF no microphone is available THEN the system SHALL show "Microfone não encontrado" ("Microphone not found" in English) without starting a recording. (DICT-08, AC 8)
Proof: run unit | passed DICT-08

**C15** - IF the window in focus refuses the insertion THEN the system SHALL show the final text with a "Copiar" ("Copy" in English) button. (DICT-09, AC 9)
Proof: run models | passed DICT-09

**C16** - WHILE a dictation is being processed, WHEN the user presses the shortcut the system SHALL keep the current dictation running without starting another recording. (DICT-10, AC 10)
Proof: run unit | passed DICT-10

**C17** - WHEN the user saves a new shortcut in the settings THEN the system SHALL respond only to the new shortcut. (DICT-11, AC 11)
Proof: run models | passed DICT-11

**C18** - WHERE no compatible GPU is present the system SHALL transcribe and clean the text on the CPU. (DICT-12, AC 12)
Proof: run models | passed DICT-12

**C19** - The system SHALL keep the statements of the final text in the order in which they were spoken. (TEXT-01, AC 1)
Proof: run models | passed TEXT-01

**C20** - The system SHALL keep every distinct fact, request and constraint of the speech in the final text. (TEXT-02, AC 2)
Proof: run models | passed TEXT-02

**C21** - The system SHALL remove filler words and repeated words from the final text. (TEXT-03, AC 3)
Proof: run models | passed TEXT-03

**C22** - WHEN the speaker corrects a statement THEN the system SHALL keep only the corrected version. (TEXT-04, AC 4)
Proof: run models | passed TEXT-04

**C23** - The system SHALL add no fact, request or constraint that was not spoken. (TEXT-05, AC 5)
Proof: run models | passed TEXT-05

**C24** - WHEN a Prompting transcript has up to 60 words THEN the system SHALL return one paragraph without Markdown. (TEXT-06, AC 6)
Proof: run unit | passed TEXT-06

**C25** - WHEN a Prompting transcript has more than 60 words THEN the system SHALL return Markdown with at least one heading and one list, in spoken order. (TEXT-07, AC 7)
Proof: run unit | passed TEXT-07

**C26** - WHILE the Prompting tone is active the system SHALL write each spoken request as a direct instruction in its own sentence or list item. (TEXT-08, AC 8)
Proof: run models | passed TEXT-08

**C27** - IF a number, link or dictionary term of the transcript is missing from the final text THEN the system SHALL show a warning that names the missing item. (TEXT-09, AC 9)
Proof: run unit | passed TEXT-09

**C28** - WHEN the user uses "Copiar original" ("Copy original" in English) on the last dictation THEN the system SHALL copy the raw transcript to the clipboard. (TEXT-10, AC 10)
Proof: run unit | passed TEXT-10

**C29** - IF the cleanup model fails or exceeds 60 seconds THEN the system SHALL insert the raw transcript and show "Texto sem revisão" ("Unrevised text" in English). (TEXT-11, AC 11)
Proof: run unit | passed TEXT-11

**C30** - WHEN the dictated speech contains a question or an order THEN the system SHALL rewrite it as text without answering or executing it. (TEXT-12, AC 12)
Proof: run models | passed TEXT-12

**C31** - WHEN a dictation enters a stage THEN the system SHALL show that stage's message: "Ouvindo", "Transcrevendo no seu PC", "Gerando prompt" or "Gerando texto", and "Excluindo áudio" ("Listening", "Transcribing on your PC", "Generating prompt" or "Generating text", and "Deleting audio" in English). (PRIV-01, AC 1)
Proof: run unit | passed PRIV-01

**C32** - WHEN transcription succeeds THEN the system SHALL release the audio from memory before showing "Áudio excluído" ("Audio deleted" in English). (PRIV-02, AC 2)
Proof: run unit | passed PRIV-02

**C33** - The system SHALL never write recorded audio to disk. (PRIV-03, AC 3)
Proof: run unit | passed PRIV-03

**C34** - WHEN the application closes THEN the system SHALL retain no transcript or final text on disk. (PRIV-04, AC 4)
Proof: run models | passed PRIV-04

**C35** - The system SHALL write no audio, transcript, final text or API key to its log files. (PRIV-05, AC 5)
Proof: run unit | passed PRIV-05

**C36** - WHILE OpenRouter is off the system SHALL open no network connection during a dictation. (PRIV-06, AC 6)
Proof: run models | passed PRIV-06

**C37** - WHILE the computer has no network, WHEN the user dictates in local mode the system SHALL insert the final text. (PRIV-07, AC 7)
Proof: run models | passed PRIV-07

**C38** - The system SHALL never send audio over the network. (PRIV-08, AC 8)
Proof: run models | passed PRIV-08

**C39** - IF transcription fails THEN the system SHALL offer to retry with the audio still in memory or to discard it. (PRIV-09, AC 9)
Proof: run unit | passed PRIV-09

**C40** - The system SHALL offer the tones Prompting, Formal, Informal and Neutro ("Neutral" in English). (TONE-01, AC 1)
Proof: run unit | passed TONE-01

**C41** - WHEN a dictation starts in ChatGPT, Claude, Cursor, VS Code or a terminal THEN the system SHALL apply the Prompting tone. (TONE-02, AC 2)
Proof: run unit | passed TONE-02

**C42** - WHEN a dictation starts in Outlook or Gmail THEN the system SHALL apply the Formal tone. (TONE-03, AC 3)
Proof: run unit | passed TONE-03

**C43** - WHEN a dictation starts in WhatsApp THEN the system SHALL apply the Informal tone. (TONE-04, AC 4)
Proof: run unit | passed TONE-04

**C44** - WHEN a dictation starts in an app without a rule THEN the system SHALL apply the default tone, which is initially Neutro. (TONE-05, AC 5)
Proof: run unit | passed TONE-05

**C45** - WHEN the user saves a tone for an app THEN the system SHALL apply that tone to later dictations in that app. (TONE-06, AC 6)
Proof: run unit | passed TONE-06

**C46** - WHEN the user adds a term of 1 to 60 characters THEN the system SHALL show it in the dictionary list. (TERM-01, AC 1)
Proof: run unit | passed TERM-01

**C47** - IF the user adds an empty, longer than 60 characters or already listed term THEN the system SHALL reject it with a message stating the reason. (TERM-02, AC 2)
Proof: run unit | passed TERM-02

**C48** - WHEN the user adds spoken variants to a term THEN the system SHALL write the registered term wherever a variant is transcribed. (TERM-03, AC 3)
Proof: run unit | passed TERM-03

**C49** - WHEN the user removes a term THEN the system SHALL stop applying it from the next dictation. (TERM-04, AC 4)
Proof: run unit | passed TERM-04

**C50** - The system SHALL store the dictionary only on the user's computer. (TERM-05, AC 5)
Proof: run unit | passed TERM-05

**C51** - WHILE the dictionary is empty the system SHALL show an invitation to add the first term. (TERM-06, AC 6)
Proof: run unit | passed TERM-06

**C52** - The system SHALL keep OpenRouter off until the user turns it on. (CLOUD-01, AC 1)
Proof: run unit | passed CLOUD-01

**C53** - WHEN the user turns OpenRouter on THEN the system SHALL ask for confirmation that the text, but not the audio, will leave the PC. (CLOUD-02, AC 2)
Proof: run unit | passed CLOUD-02

**C54** - WHEN the user saves an API key THEN the system SHALL store it encrypted for the current Windows user. (CLOUD-03, AC 3)
Proof: run unit | passed CLOUD-03

**C55** - WHILE OpenRouter is on the system SHALL show "Enviando texto ao OpenRouter" ("Sending text to OpenRouter" in English) during each request. (CLOUD-04, AC 4)
Proof: run unit | passed CLOUD-04

**C56** - IF OpenRouter returns an error or does not answer within 30 seconds THEN the system SHALL clean the text with the local model. (CLOUD-05, AC 5)
Proof: run unit | passed CLOUD-05

**C57** - WHEN the system sends text to OpenRouter THEN the system SHALL request only providers with zero data retention. (CLOUD-06, AC 6)
Proof: run unit | passed CLOUD-06

**C58** - WHEN the user chooses a model in the settings THEN the system SHALL use that model in later requests. (CLOUD-07, AC 7)
Proof: run unit | passed CLOUD-07

**C59** - The system SHALL provide an evaluation command with 100 fixed cases per language, none of them present in the training data. (MODEL-01, AC 1)
Proof: run unit | passed MODEL-01

**C60** - WHEN the evaluation runs THEN the system SHALL report per model the percentage of cases with all facts kept, order kept and nothing added. (MODEL-02, AC 2)
Proof: run unit | passed MODEL-02

**C61** - IF the tuned model does not beat the base model in the percentage of fully correct cases THEN the system SHALL keep the base model as the default. (MODEL-03, AC 3)
Proof: run models | passed MODEL-03

**C62** - The system SHALL use no customer dictation as training data. (MODEL-04, AC 4)
Proof: run unit | passed MODEL-04

**C63** - WHEN the user opens the achievements screen THEN the system SHALL show a card with the total dictated words, the time saved, "0 áudios enviados" ("0 audio files sent" in English) and the Type With Voice brand. (CARD-01, AC 1)
Proof: run unit | passed CARD-01

**C64** - WHEN the user uses "Salvar imagem" ("Save image" in English) THEN the system SHALL save the card as a 1080 x 1080 PNG in the chosen folder. (CARD-02, AC 2)
Proof: run unit | passed CARD-02

**C65** - WHEN the user uses "Copiar imagem" ("Copy image" in English) THEN the system SHALL copy the card to the clipboard. (CARD-03, AC 3)
Proof: run models | passed CARD-03

**C66** - The system SHALL compute time saved as dictated words divided by 45 per minute minus recording time, with a minimum of zero. (CARD-04, AC 4)
Proof: run unit | passed CARD-04

**C67** - The system SHALL include no dictated text, app name or dictionary term in the card. (CARD-05, AC 5)
Proof: run unit | passed CARD-05

**C68** - WHILE no dictation has been completed the system SHALL show an invitation to dictate instead of the card. (CARD-06, AC 6)
Proof: run unit | passed CARD-06

**C69** - The system SHALL use the name "Type With Voice" and the same logo in the installer, window, tray icon and achievements card. (BRAND-01, AC 1)
Proof: run unit | passed BRAND-01

**C70** - The system SHALL show on the first screen "Fale à vontade. Sua voz não sai do seu PC." ("Speak freely. Your voice never leaves your PC." in English). (BRAND-02, AC 2)
Proof: run unit | passed BRAND-02

**C71** - The system SHALL take its colors and fonts from one shared set of brand values. (BRAND-03, AC 3)
Proof: run unit | passed BRAND-03

**C72** - IF free disk space is smaller than the language package THEN the system SHALL show the required space before downloading. (EDGE-01, AC 1)
Proof: run unit | passed EDGE-01

**C73** - IF the microphone is disconnected during a recording THEN the system SHALL transcribe the audio captured until that moment. (EDGE-02, AC 2)
Proof: run unit | passed EDGE-02

**C74** - IF another program already uses the chosen shortcut THEN the system SHALL ask the user to choose another one. (EDGE-03, AC 3)
Proof: run models | passed EDGE-03

**C75** - WHEN the settings window is resized to 800 x 600 THEN the system SHALL keep every control reachable. (EDGE-04, AC 4)
Proof: run unit | passed EDGE-04

**C76** - WHILE the app is open the system SHALL use the light or dark colors chosen in Windows, including after that choice changes, with a contrast of at least 4.5:1 for text. (BRAND-04, AC 4)
Proof: run unit | passed BRAND-04

**C77** - WHERE a term is also an everyday word, IF that word is transcribed with capitals different from the term and is not one of its variants THEN the system SHALL keep the word as transcribed. (TERM-07, AC 7)
Proof: run unit | passed TERM-07

**C78** - WHEN the speaker is silent for 3 seconds while recording THEN the system SHALL insert the text of the whole speech, delete its audio and keep recording until the shortcut or Esc. (DICT-13, AC 13)
Proof: run unit | passed DICT-13

**C79** - WHEN the speaker pauses for less than 3 seconds THEN the system SHALL rewrite what was said before and after the pause as one speech. (DICT-14, AC 14)
Proof: run unit | passed DICT-14

**C80** - WHERE the microphone is quiet the system SHALL transcribe at least 75% of the spoken words of the fixed test. (DICT-15, AC 15)
Proof: run models | passed DICT-15

**C81** - WHILE no API key is saved in the app the system SHALL use the key in the Windows variable OPENROUTER_API_KEY, when there is one. (CLOUD-08, AC 8)
Proof: run unit | passed CLOUD-08

**C82** - WHEN the speaker pauses for less than 3 seconds inside a sentence THEN the system SHALL transcribe the sentence of the fixed test without a stop at the pause. (DICT-16, AC 16)
Proof: run models | passed DICT-16

**C82** - WHEN the system sends text to OpenRouter THEN the system SHALL ask for a rewriting with the same meaning and with the facts in the order in which they were said. (CLOUD-09, AC 9)
Proof: run unit | passed CLOUD-09

---

## Handoff

**Settled mid-build:** user: "existem modelo menores que façam isso?" - a avaliação de T24 também mede um modelo de limpeza de 350M. O usuário não escolheu subagentes: a execução é feita na conversa principal.
**Order:** T28 foi feita antes do resultado do notebook, que depende do usuário. T31 a T36 foram feitas antes de T30, porque não usam o modelo escolhido e o treino ocupava a placa de vídeo.
**Added after approval:** T37 e BRAND-04, com o visual aprovado pelo usuário - user: "deixe so a parte de cima do cartão. faça". TERM-07 e C77, do achado F-TERM - user: "pode mudar o dicionário, continue".
**Dispatched:** Verifier, uma vez, após check_proofs.py. Sem capturas, sem subagente de telas.
**Walked:** app instalado por `TypeWithVoice-Setup.exe` (573 MB; 731 MB em disco), tema escuro, arquivos de voz pt-BR já presentes. Primeira abertura: escolha de idioma, "Baixar e continuar", "Tudo pronto para ditar". "Começar a usar": o atalho padrão já era de outro programa e as configurações pediram outro (EDGE-03). As seis seções abriram com o visual novo; Conquistas mostrou o convite (CARD-06). Com Ctrl + Alt + Shift + F9 o app pediu o microfone; o antivírus deste PC segurou o acesso até o usuário decidir, então o ditado com voz real não foi percorrido - os testes Models o cobrem com voz gravada. Segunda abertura mostrou a mesma instância. Desinstalado sem sobras na pasta do app. O passeio achou a seção invisível para leitores de tela, corrigida em 17f14cb.

---

## Phase Execution Map

```
Phase 1 → Phase 2 → Phase 3 → Phase 4 → Phase 5 → Phase 6 → Phase 7
```
