# Voice Typing MVP Design

**Spec**: `.specs/features/voice-typing-mvp/spec.md`
**Status**: Approved

---

## Research: medições de 2026-12-24

Hardware alvo: notebook com i5 de 12ª geração, 16 GB de RAM e vídeo integrado.

Condições: i5-13400, só CPU, 6 threads presas a 2 núcleos P e 4 E para imitar um i5 móvel. Uma única amostra de voz sintética em pt-BR, com cerca de 37 s. O modelo de texto recebeu o roteiro original, não a transcrição. Os números são estimativas e ainda precisam ser confirmados no notebook, com voz real.

| Etapa | Modelo | Download | Tempo | Resultado |
| ----- | ------ | -------- | ----- | --------- |
| Voz | Whisper large-v3-turbo q5 | 574 MB | 37,5 a 39,4 s | Lento demais |
| Voz | Whisper small q5 | 190 MB | 8,7 a 8,8 s | Bom; errou "TypeScript" e "Vitest" |
| Voz | Parakeet TDT 0.6B v3 int8 | 672 MB | 3,1 a 6,2 s | Bom; errou "TypeScript" e "Vitest" |
| Texto | Qwen3.5 0.8B Q4, sem ajuste | 533 MB | 4,0 s | Manteve 8 em vez da correção para 12; pôs o erro no campo de senha |
| Texto | Qwen3.5 2B Q4, sem ajuste | 1.281 MB | 8,3 s | Omitiu TypeScript |

- Sem delimitar a fala e sem exemplo no prompt, o 2B programou a tela em vez de reescrever o pedido. Isso viola TEXT-12.
- Com delimitação e um exemplo, os dois reescreveram. Nenhum cumpriu TEXT-02 e TEXT-04 na mesma amostra.
- Whisper.net 1.9.6 e LLamaSharp 1.1.2 rodaram no mesmo processo. sherpa-onnx 2.0.4 e LLamaSharp 1.1.2 também.
- O pico de memória foi de 3,0 GB com Parakeet e os dois modelos de texto carregados em sequência.

## Implicações

- Parakeet é o candidato para a voz.
- Transcrever trechos durante a fala tira a maior parte da espera depois do atalho final.
- O fine-tuning do 0.8B é a aposta para juntar velocidade e fidelidade. O resultado ainda não está provado.
- Variantes no dicionário corrigem termos como "tipo script" e "vitas" antes da limpeza.

---

## Architecture Overview

`Core` guarda todas as regras e não conhece a interface. `App` mostra o estado e repassa ações. As regras rodam em `Core`, onde os testes alcançam.

```mermaid
flowchart LR
    H[Atalho global] --> S[DictationSession]
    S --> R[AudioRecorder: só memória]
    R --> A[Transcriber: Parakeet, por trechos]
    A --> D[TermDictionary]
    D --> L[LongSpeechCleaner: blocos em ordem]
    L --> C{OpenRouter ligado?}
    C -->|não| Q[LocalCleaner: Qwen 0.8B]
    C -->|sim, só texto| O[OpenRouterCleaner]
    O -->|erro ou 30 s| Q
    Q --> F[FidelityChecker]
    O --> F
    F --> I[TextInserter]
    S --> V[StatusOverlay]
```

**Fala longa:** a voz é transcrita em trechos cortados nas pausas, ainda durante a gravação. Depois de 60 palavras, blocos com frases completas já são limpos. A última frase fica retida, porque pode ser corrigida pela próxima. A ordem dos blocos é a ordem da fala.

## Code Reuse Analysis

Projeto novo: não há código a reutilizar. O protótipo de medição é descartável e não entra no projeto.

| System | Integration Method |
| ------ | ------------------ |
| Parakeet | `org.k2fsa.sherpa.onnx` 2.0.4: v3 int8 em português, v2 int8 (só inglês) em inglês |
| Detecção de fala | Silero VAD, pelo mesmo pacote |
| Qwen3.5 0.8B ajustado, dentro do instalador | `LLamaSharp` 1.1.2 com `LLamaSharp.Backend.Cpu` |
| Microfone | `NAudio` 3.4.0 |
| Windows | `RegisterHotKey`, `SendInput`, área de transferência e DPAPI |
| OpenRouter | HTTPS com `provider.zdr = true`; o formato exato será conferido na referência atual da API |

## Components

| Component | Location | Purpose |
| --------- | -------- | ------- |
| ModelInstaller | `src/TypeWithVoice.Core/Models/` | Baixar, retomar e conferir os arquivos de voz de um idioma |
| AudioRecorder | `src/TypeWithVoice.Core/Audio/` | Gravar em memória, até 10 minutos |
| ParakeetTranscriber | `src/TypeWithVoice.Core/Speech/` | Transformar áudio em texto por trechos |
| TermDictionary | `src/TypeWithVoice.Core/Terms/` | Validar termos e aplicar variantes |
| PromptBuilder, LocalCleaner, LongSpeechCleaner, FidelityChecker | `src/TypeWithVoice.Core/Cleaning/` | Limpar o texto e detectar perdas |
| ToneResolver | `src/TypeWithVoice.Core/Tones/` | Escolher o tom pelo processo e título da janela |
| DictationSession | `src/TypeWithVoice.Core/Dictation/` | Controlar os estados do ditado |
| TextInserter, GlobalHotkey | `src/TypeWithVoice.Core/Windows/` | Falar com o Windows |
| OpenRouterCleaner, ApiKeyStore | `src/TypeWithVoice.Core/Cloud/` | Limpeza opcional na nuvem |
| UsageStats | `src/TypeWithVoice.Core/Stats/` | Guardar somente contagens |
| Janelas, marca e textos | `src/TypeWithVoice.App/` | Interface em WPF |
| Avaliação e treino | `tools/` | Medir e ajustar o modelo |

**Contrato da limpeza:** `ITextCleaner.CleanAsync(string transcript, Tone tone, CancellationToken ct): Task<string>`, comum ao local e ao OpenRouter.

## Data Models

| File in `%LOCALAPPDATA%/TypeWithVoice` | Content |
| -------------------------------------- | ------- |
| `settings.json` | Idioma, atalho, microfone, tons por app, OpenRouter ligado ou não e modelo |
| `terms.json` | Termos e variantes |
| `stats.json` | Total de palavras e segundos gravados |
| `key.bin` | Chave do OpenRouter cifrada com DPAPI |
| `models/<idioma>/` | Modelos do idioma escolhido |

Nenhum arquivo guarda áudio, transcrição ou texto final.

## Error Handling Strategy

| Error Scenario | Handling | User Impact |
| -------------- | -------- | ----------- |
| Download cai ou arquivo corrompido | Retoma por bytes ou apaga o arquivo inválido | "Tentar de novo" |
| Janela mudou ou recusou o texto | Não cola em outro lugar | Texto com botão "Copiar" |
| Limpeza falha ou passa de 60 s após o fim da gravação | Usa a transcrição | "Texto sem revisão" |
| OpenRouter falha ou passa de 30 s | Usa o modelo local | Ditado continua |
| Transcrição falha | Mantém o áudio na memória | Tentar de novo ou descartar |

## Risks & Concerns

| Concern | Location | Impact | Mitigation |
| ------- | -------- | ------ | ---------- |
| Modelo pequeno perde ou troca informação | LocalCleaner | Prompt errado | Fine-tuning, FidelityChecker e "Copiar original" |
| O FidelityChecker não detecta toda perda de sentido | FidelityChecker | Perda sem aviso | A avaliação cobre fatos, ordem e acréscimos |
| Meta de 5 s não confirmada no notebook | DictationSession | Espera maior | T25 entrega um teste de velocidade para rodar nele, antes do treino |
| C: tem cerca de 20 GB livres | `tools/training` | Treino falha sem espaço | O script exige 15 GB livres e guarda só o último ponto de treino |
| Qwen3.5 é multimodal e recente | T29 e T30 | Conversão para GGUF pode falhar | T29 converte um modelo de 10 passos antes do treino completo |
| Área de transferência é compartilhada | TextInserter | Ditado no histórico do Windows | Marca o conteúdo para ficar fora do histórico |
| Apps abertos como administrador recusam a colagem | TextInserter | Texto não entra | Mostra o texto com "Copiar" |

## Tech Decisions

| Decision | Choice | Rationale |
| -------- | ------ | --------- |
| Modelo de voz | Parakeet int8 | 3,1 a 6,2 s, contra 8,7 s do Whisper small |
| Escolha de idioma | Primeira tela aberta pelo instalador | Download com retomada e regra testável no `Core` |
| Dados de treino | Partir do texto limpo correto e gerar a fala bagunçada por regras, com variação de um modelo Qwen de licença Apache 2.0 | A resposta certa é conhecida e nenhum dado de cliente entra |
| Testes | xUnit v3 com Microsoft.Testing.Platform; nome começa pelo ID do requisito | Cada requisito aponta para uma linha da saída |
| Instalador | Inno Setup 6 | Instalador simples com nome, logo e abertura ao final |
