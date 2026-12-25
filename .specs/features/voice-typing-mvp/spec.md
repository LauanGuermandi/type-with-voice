# Type With Voice MVP Specification

**Approved**: 2026-12-24 - user: "atalho é customizavel, aprovado"

## Problem Statement

Quem usa IA e escreve o dia todo pensa mais rápido do que digita, mas a fala crua vira um texto confuso. Os apps que limpam a fala, como o Typeless, processam a voz na nuvem. O Type With Voice transforma uma fala longa em um bom prompt ou texto, sem perder informação e sem que o áudio saia do PC.

## Goals

- [ ] Ditar em qualquer app do Windows e receber o texto pronto no campo em uso.
- [ ] Manter 100% dos números, links e termos do dicionário nos casos do teste fixo, na ordem falada.
- [ ] Completar um ditado com o Wi-Fi desligado, no modo local.

## Out of Scope

| Feature | Reason |
| ------- | ------ |
| Licença, pagamento, conta e limite de uso | user: "faça algo funcional, sem licença, full access. decidimos depois que funcionar" |
| macOS, Linux, iOS e Android | A primeira versão é para Windows |
| Editar texto selecionado por voz | Oferecido e não escolhido |
| Histórico de ditados | Oferecido e não escolhido |
| Painel de rede, modo cofre e código aberto | Oferecidos e não escolhidos |
| Landing page e kit de lançamento | Oferecidos e não escolhidos |
| Tradução | O texto sai no idioma falado |
| Fine-tuning do modelo de voz | O ajuste cobre só a limpeza do texto |
| Atualização automática | Criaria conexões fora do ditado; fica para depois |

---

## Assumptions & Open Questions

| Assumption / decision | Chosen default | Rationale | Confirmed? |
| --------------------- | -------------- | --------- | ---------- |
| Plataforma | Windows 11, 64 bits | É onde dá para testar; dito ao usuário sem objeção | y |
| Atalho | Ctrl+Alt+Espaço inicia e encerra; o cliente pode personalizar (DICT-11) | Falas longas cansam quem precisa segurar a tecla | y |
| Duração máxima | 10 minutos por ditado | Limita memória e tempo de processamento | y |
| Limite entre fala curta e longa | 60 palavras transcritas | Dá um valor testável à opção "Adapta ao tamanho" | y |
| Tons | Prompting, Formal, Informal e Neutro | Cobre IA, e-mail, mensagens e o resto | y |
| ASD-STE100 | Só princípios de escrita clara, junto com engenharia de prompt | O padrão é para inglês e tem dicionário próprio; o usuário pediu "o que fizer mais sentido" | y |
| OpenRouter | Desligado de início; chave do cliente; recebe só texto | Mantém verdadeira a promessa sobre o áudio | y |
| Áudio | Fica só na memória e nunca vira arquivo | Protege mais do que criar e apagar um arquivo | y |
| Aviso de informação perdida | Pode aparecer sem necessidade quando a pessoa corrige um número | Um aviso a mais custa menos que uma perda silenciosa | y |
| Tempo economizado | Palavras ÷ 45 por minuto, menos o tempo de gravação | 45 palavras por minuto é a referência de digitação do site do Typeless | y |
| Typeless | Referência de produto, sem copiar visual ou marca | Dito ao usuário sem objeção | y |

**Open questions:** none - all resolved or logged above.

**Dimensions sweep:** entrada e limites em DICT-06 e DICT-07; falhas em DICT-08, DICT-09 e SETUP-04; repetição em SETUP-04; dependência externa em CLOUD-05; concorrência em DICT-10; ciclo de vida dos dados em PRIV-02 e PRIV-04; transições de estado em PRIV-01. Autenticação e limite de requisições: N/A porque não há conta nem servidor próprio. Observabilidade: PRIV-05 limita o log local.

---

## User Stories

### P1: Instalar em um idioma ⭐ MVP

**User Story**: Como cliente, quero escolher português ou inglês na instalação para baixar só o que vou usar.

**Why P1**: Sem os modelos, nada funciona offline.

**Acceptance Criteria**:

1. SETUP-01: WHEN the user reaches the language step of the installation THEN the system SHALL offer "Português (Brasil)" and "English".
2. SETUP-02: WHEN the user confirms a language THEN the system SHALL download only the model files listed for that language.
3. SETUP-03: WHEN the installation finishes THEN the system SHALL show its interface in the chosen language.
4. SETUP-04: IF the model download is interrupted THEN the system SHALL show "Tentar de novo" ("Try again" in English) and resume from the bytes already saved.
5. SETUP-05: IF a downloaded model file does not match its published SHA-256 THEN the system SHALL delete that file and show the retry button.
6. SETUP-06: WHEN the user changes the language in the settings THEN the system SHALL download the new language's files and load only those files.

**Independent Test**: Instalar em português e conferir que nenhum arquivo do pacote inglês existe no disco.

---

### P1: Ditar em qualquer app ⭐ MVP

**User Story**: Como cliente, quero apertar um atalho, falar e receber o texto no campo em uso.

**Why P1**: É a função central.

**Acceptance Criteria**:

1. DICT-01: WHEN the user presses the shortcut while the system is idle THEN the system SHALL start recording from the selected microphone.
2. DICT-02: WHEN the user presses the shortcut while recording THEN the system SHALL stop recording and write what was not written yet.
3. DICT-03: WHEN the final text is ready THEN the system SHALL insert it at the cursor of the window that is in focus at that moment.
4. DICT-04: WHEN the text has been inserted THEN the system SHALL restore the clipboard content that existed before the insertion.
5. DICT-05: WHEN the user presses Esc while recording THEN the system SHALL stop recording and discard the audio not transcribed yet without inserting it.
6. DICT-06: WHEN the audio waiting for transcription reaches 10 minutes THEN the system SHALL stop recording and transcribe it.
7. DICT-07: IF the recording contains no speech THEN the system SHALL show "Nenhuma fala detectada" ("No speech detected" in English) without inserting text.
8. DICT-08: IF no microphone is available THEN the system SHALL show "Microfone não encontrado" ("Microphone not found" in English) without starting a recording.
9. DICT-09: IF the window in focus refuses the insertion THEN the system SHALL show the final text with a "Copiar" ("Copy" in English) button.
10. DICT-10: WHILE a dictation is being processed, WHEN the user presses the shortcut the system SHALL keep the current dictation running without starting another recording.
11. DICT-11: WHEN the user saves a new shortcut in the settings THEN the system SHALL respond only to the new shortcut.
12. DICT-12: WHERE no compatible GPU is present the system SHALL transcribe and clean the text on the CPU.
13. DICT-13: WHEN the speaker is silent for 3 seconds while recording THEN the system SHALL insert the text of the whole speech, delete its audio and keep recording until the shortcut or Esc.
14. DICT-14: WHEN the speaker pauses for less than 3 seconds THEN the system SHALL rewrite what was said before and after the pause as one speech.
15. DICT-15: WHERE the microphone is quiet the system SHALL transcribe at least 75% of the spoken words of the fixed test.
16. DICT-16: WHEN the speaker pauses for less than 3 seconds inside a sentence THEN the system SHALL transcribe the sentence of the fixed test without a stop at the pause.

**Independent Test**: Ditar no Bloco de Notas, no navegador e no VS Code.

---

### P1: Transformar a fala em um bom texto ⭐ MVP

**User Story**: Como cliente, quero falar muito e de forma solta e receber um texto bom, com todas as informações na mesma ordem.

**Why P1**: É o que separa o app de uma transcrição comum.

**Acceptance Criteria**:

1. TEXT-01: The system SHALL keep the statements of the final text in the order in which they were spoken.
2. TEXT-02: The system SHALL keep every distinct fact, request and constraint of the speech in the final text.
3. TEXT-03: The system SHALL remove filler words and repeated words from the final text.
4. TEXT-04: WHEN the speaker corrects a statement THEN the system SHALL keep only the corrected version.
5. TEXT-05: The system SHALL add no fact, request or constraint that was not spoken.
6. TEXT-06: WHEN a Prompting transcript has up to 60 words THEN the system SHALL return one paragraph without Markdown.
7. TEXT-07: WHEN a Prompting transcript has more than 60 words THEN the system SHALL return Markdown with at least one heading and one list, in spoken order.
8. TEXT-08: WHILE the Prompting tone is active the system SHALL write each spoken request as a direct instruction in its own sentence or list item.
9. TEXT-09: IF a number, link or dictionary term of the transcript is missing from the final text THEN the system SHALL show a warning that names the missing item.
10. TEXT-10: WHEN the user uses "Copiar original" ("Copy original" in English) on the last dictation THEN the system SHALL copy the raw transcript to the clipboard.
11. TEXT-11: IF the cleanup model fails or exceeds 60 seconds THEN the system SHALL insert the raw transcript and show "Texto sem revisão" ("Unrevised text" in English).
12. TEXT-12: WHEN the dictated speech contains a question or an order THEN the system SHALL rewrite it as text without answering or executing it.

**Independent Test**: Ditar um pedido de 3 minutos com 10 fatos e conferir os 10, na mesma ordem.

---

### P1: Ver o que acontece com a voz ⭐ MVP

**User Story**: Como cliente, quero ver cada etapa e poder conferir que o áudio não sai do meu PC.

**Why P1**: É o diferencial do produto.

**Acceptance Criteria**:

1. PRIV-01: WHEN a dictation enters a stage THEN the system SHALL show that stage's message: "Ouvindo", "Transcrevendo no seu PC", "Gerando prompt" or "Gerando texto", and "Excluindo áudio" ("Listening", "Transcribing on your PC", "Generating prompt" or "Generating text", and "Deleting audio" in English).
2. PRIV-02: WHEN transcription succeeds THEN the system SHALL release the audio from memory before showing "Áudio excluído" ("Audio deleted" in English).
3. PRIV-03: The system SHALL never write recorded audio to disk.
4. PRIV-04: WHEN the application closes THEN the system SHALL retain no transcript or final text on disk.
5. PRIV-05: The system SHALL write no audio, transcript, final text or API key to its log files.
6. PRIV-06: WHILE OpenRouter is off the system SHALL open no network connection during a dictation.
7. PRIV-07: WHILE the computer has no network, WHEN the user dictates in local mode the system SHALL insert the final text.
8. PRIV-08: The system SHALL never send audio over the network.
9. PRIV-09: IF transcription fails THEN the system SHALL offer to retry with the audio still in memory or to discard it.

**Independent Test**: Desligar o Wi-Fi, ditar e receber o texto.

---

### P1: Adaptar o tom ao aplicativo ⭐ MVP

**User Story**: Como cliente, quero um prompt no ChatGPT e uma mensagem informal no WhatsApp sem trocar nada à mão.

**Why P1**: Foi escolhido para a primeira versão, junto com o tom Prompting.

**Acceptance Criteria**:

1. TONE-01: The system SHALL offer the tones Prompting, Formal, Informal and Neutro ("Neutral" in English).
2. TONE-02: WHEN a dictation starts in ChatGPT, Claude, Cursor, VS Code or a terminal THEN the system SHALL apply the Prompting tone.
3. TONE-03: WHEN a dictation starts in Outlook or Gmail THEN the system SHALL apply the Formal tone.
4. TONE-04: WHEN a dictation starts in WhatsApp THEN the system SHALL apply the Informal tone.
5. TONE-05: WHEN a dictation starts in an app without a rule THEN the system SHALL apply the default tone, which is initially Neutro.
6. TONE-06: WHEN the user saves a tone for an app THEN the system SHALL apply that tone to later dictations in that app.

**Independent Test**: Ditar a mesma frase no WhatsApp e no Claude e comparar.

---

### P1: Ensinar nomes e termos ⭐ MVP

**User Story**: Como cliente, quero cadastrar nomes e termos para que saiam escritos corretamente.

**Why P1**: Foi escolhido para a primeira versão, e termos errados estragam um prompt.

**Acceptance Criteria**:

1. TERM-01: WHEN the user adds a term of 1 to 60 characters THEN the system SHALL show it in the dictionary list.
2. TERM-02: IF the user adds an empty, longer than 60 characters or already listed term THEN the system SHALL reject it with a message stating the reason.
3. TERM-03: WHEN the user adds spoken variants to a term THEN the system SHALL write the registered term wherever a variant is transcribed.
4. TERM-04: WHEN the user removes a term THEN the system SHALL stop applying it from the next dictation.
5. TERM-05: The system SHALL store the dictionary only on the user's computer.
6. TERM-06: WHILE the dictionary is empty the system SHALL show an invitation to add the first term.
7. TERM-07: WHERE a term is also an everyday word, IF that word is transcribed with capitals different from the term and is not one of its variants THEN the system SHALL keep the word as transcribed.

**Independent Test**: Cadastrar "Kubernetes" com a variante "cubernétis" e ditar uma frase com o termo.

---

### P2: Usar o OpenRouter

**User Story**: Como cliente com PC mais fraco, quero usar um modelo do OpenRouter para melhorar o texto.

**Why P2**: O modo local já entrega o produto completo.

**Acceptance Criteria**:

1. CLOUD-01: The system SHALL keep OpenRouter off until the user turns it on.
2. CLOUD-02: WHEN the user turns OpenRouter on THEN the system SHALL ask for confirmation that the text, but not the audio, will leave the PC.
3. CLOUD-03: WHEN the user saves an API key THEN the system SHALL store it encrypted for the current Windows user.
4. CLOUD-04: WHILE OpenRouter is on the system SHALL show "Enviando texto ao OpenRouter" ("Sending text to OpenRouter" in English) during each request.
5. CLOUD-05: IF OpenRouter returns an error or does not answer within 30 seconds THEN the system SHALL clean the text with the local model.
6. CLOUD-06: WHEN the system sends text to OpenRouter THEN the system SHALL request only providers with zero data retention.
7. CLOUD-07: WHEN the user chooses a model in the settings THEN the system SHALL use that model in later requests.
8. CLOUD-08: WHILE no API key is saved in the app the system SHALL use the key in the Windows variable OPENROUTER_API_KEY, when there is one.
9. CLOUD-09: WHEN the system sends text to OpenRouter THEN the system SHALL ask for a rewriting with the same meaning and with the facts in the order in which they were said.

**Independent Test**: Ditar com uma chave válida e repetir com uma inválida, que deve cair no modelo local.

---

### P1: Ajustar o modelo local de limpeza

**User Story**: Como dono do produto, quero um modelo pequeno ajustado para esta tarefa, com prova de que ele é melhor que o original.

**Why P1**: Nas medições, nenhum modelo pronto manteve todas as informações. O usuário escolheu "Sim, vira P1". O ajuste vem depois que o app já dita com o modelo pronto.

**Acceptance Criteria**:

1. MODEL-01: The system SHALL provide an evaluation command with 100 fixed cases per language, none of them present in the training data.
2. MODEL-02: WHEN the evaluation runs THEN the system SHALL report per model the percentage of cases with all facts kept, order kept and nothing added.
3. MODEL-03: IF the tuned model does not beat the base model in the percentage of fully correct cases THEN the system SHALL keep the base model as the default.
4. MODEL-04: The system SHALL use no customer dictation as training data.

**Independent Test**: Rodar a avaliação nos dois modelos e comparar os relatórios.

---

### P2: Compartilhar o cartão de conquistas

**User Story**: Como cliente, quero um cartão bonito com meus números para postar.

**Why P2**: Divulga o produto, mas depende de o ditado já funcionar.

**Acceptance Criteria**:

1. CARD-01: WHEN the user opens the achievements screen THEN the system SHALL show a card with the total dictated words, the time saved, "0 áudios enviados" ("0 audio files sent" in English) and the Type With Voice brand.
2. CARD-02: WHEN the user uses "Salvar imagem" ("Save image" in English) THEN the system SHALL save the card as a 1080 x 1080 PNG in the chosen folder.
3. CARD-03: WHEN the user uses "Copiar imagem" ("Copy image" in English) THEN the system SHALL copy the card to the clipboard.
4. CARD-04: The system SHALL compute time saved as dictated words divided by 45 per minute minus recording time, with a minimum of zero.
5. CARD-05: The system SHALL include no dictated text, app name or dictionary term in the card.
6. CARD-06: WHILE no dictation has been completed the system SHALL show an invitation to dictate instead of the card.

**Independent Test**: Fazer dois ditados e conferir os números na imagem salva.

---

### P2: Reconhecer a marca

**User Story**: Como cliente, quero uma identidade única e uma promessa clara no app.

**Why P2**: Nome e marca foram pedidos, mas não bloqueiam o ditado.

**Acceptance Criteria**:

1. BRAND-01: The system SHALL use the name "Type With Voice" and the same logo in the installer, window, tray icon and achievements card.
2. BRAND-02: The system SHALL show on the first screen "Fale à vontade. Sua voz não sai do seu PC." ("Speak freely. Your voice never leaves your PC." in English).
3. BRAND-03: The system SHALL take its colors and fonts from one shared set of brand values.
4. BRAND-04: WHILE the app is open the system SHALL use the light or dark colors chosen in Windows, including after that choice changes, with a contrast of at least 4.5:1 for text.

**Independent Test**: Abrir cada superfície e conferir nome, logo e cores.

---

## Edge Cases

- EDGE-01: IF free disk space is smaller than the language package THEN the system SHALL show the required space before downloading.
- EDGE-02: IF the microphone is disconnected during a recording THEN the system SHALL transcribe the audio captured until that moment.
- EDGE-03: IF another program already uses the chosen shortcut THEN the system SHALL ask the user to choose another one.
- EDGE-04: WHEN the settings window is resized to 800 x 600 THEN the system SHALL keep every control reachable.

---

## Requirement Traceability

| Requirement ID | Story | Phase | Status |
| -------------- | ----- | ----- | ------ |
| SETUP-01 | P1: Instalar em um idioma | Design | Implementing |
| SETUP-02 | P1: Instalar em um idioma | Design | Implementing |
| SETUP-03 | P1: Instalar em um idioma | Design | Implementing |
| SETUP-04 | P1: Instalar em um idioma | Design | Implementing |
| SETUP-05 | P1: Instalar em um idioma | Design | Implementing |
| SETUP-06 | P1: Instalar em um idioma | Design | Implementing |
| DICT-01 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-02 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-03 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-04 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-05 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-06 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-07 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-08 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-09 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-10 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-11 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-12 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-13 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-14 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-15 | P1: Ditar em qualquer app | Design | Implementing |
| DICT-16 | P1: Ditar em qualquer app | Design | Implementing |
| TEXT-01 | P1: Transformar a fala | Design | Implementing |
| TEXT-02 | P1: Transformar a fala | Design | Implementing |
| TEXT-03 | P1: Transformar a fala | Design | Implementing |
| TEXT-04 | P1: Transformar a fala | Design | Implementing |
| TEXT-05 | P1: Transformar a fala | Design | Implementing |
| TEXT-06 | P1: Transformar a fala | Design | Implementing |
| TEXT-07 | P1: Transformar a fala | Design | Implementing |
| TEXT-08 | P1: Transformar a fala | Design | Implementing |
| TEXT-09 | P1: Transformar a fala | Design | Implementing |
| TEXT-10 | P1: Transformar a fala | Design | Implementing |
| TEXT-11 | P1: Transformar a fala | Design | Implementing |
| TEXT-12 | P1: Transformar a fala | Design | Implementing |
| PRIV-01 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-02 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-03 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-04 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-05 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-06 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-07 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-08 | P1: Ver o que acontece com a voz | Design | Implementing |
| PRIV-09 | P1: Ver o que acontece com a voz | Design | Implementing |
| TONE-01 | P1: Adaptar o tom | Design | Implementing |
| TONE-02 | P1: Adaptar o tom | Design | Implementing |
| TONE-03 | P1: Adaptar o tom | Design | Implementing |
| TONE-04 | P1: Adaptar o tom | Design | Implementing |
| TONE-05 | P1: Adaptar o tom | Design | Implementing |
| TONE-06 | P1: Adaptar o tom | Design | Implementing |
| TERM-01 | P1: Ensinar termos | Design | Implementing |
| TERM-02 | P1: Ensinar termos | Design | Implementing |
| TERM-03 | P1: Ensinar termos | Design | Implementing |
| TERM-04 | P1: Ensinar termos | Design | Implementing |
| TERM-05 | P1: Ensinar termos | Design | Implementing |
| TERM-06 | P1: Ensinar termos | Design | Implementing |
| TERM-07 | P1: Ensinar termos | - | Implementing |
| CLOUD-01 | P2: OpenRouter | - | Implementing |
| CLOUD-02 | P2: OpenRouter | - | Implementing |
| CLOUD-03 | P2: OpenRouter | - | Implementing |
| CLOUD-04 | P2: OpenRouter | - | Implementing |
| CLOUD-05 | P2: OpenRouter | - | Implementing |
| CLOUD-06 | P2: OpenRouter | - | Implementing |
| CLOUD-07 | P2: OpenRouter | - | Implementing |
| CLOUD-08 | P2: OpenRouter | - | Implementing |
| CLOUD-09 | P2: OpenRouter | - | Implementing |
| MODEL-01 | P1: Ajustar o modelo | Design | Implementing |
| MODEL-02 | P1: Ajustar o modelo | Design | Implementing |
| MODEL-03 | P1: Ajustar o modelo | Design | Implementing |
| MODEL-04 | P1: Ajustar o modelo | Design | Implementing |
| CARD-01 | P2: Cartão de conquistas | - | Implementing |
| CARD-02 | P2: Cartão de conquistas | - | Implementing |
| CARD-03 | P2: Cartão de conquistas | - | Implementing |
| CARD-04 | P2: Cartão de conquistas | - | Implementing |
| CARD-05 | P2: Cartão de conquistas | - | Implementing |
| CARD-06 | P2: Cartão de conquistas | - | Implementing |
| BRAND-01 | P2: Marca | - | Implementing |
| BRAND-02 | P2: Marca | - | Implementing |
| BRAND-03 | P2: Marca | - | Implementing |
| BRAND-04 | P2: Marca | - | Implementing |
| EDGE-01 | Edge Cases | Design | Implementing |
| EDGE-02 | Edge Cases | Design | Implementing |
| EDGE-03 | Edge Cases | Design | Implementing |
| EDGE-04 | Edge Cases | Design | Implementing |

**Coverage:** 83 total, 0 mapped to tasks, 83 unmapped

---

## Sources

- Conversa com o usuário, registrada em `context.md` - escopo e decisões
- https://www.typeless.com/ - referência de produto pelo texto; nenhuma captura foi fornecida

---

## Success Criteria

- [ ] Um ditado de 3 minutos com 10 fatos sai com os 10 fatos na ordem falada.
- [ ] No notebook alvo (Intel i5 de 12ª geração, 16 GB de RAM, vídeo integrado), 30 segundos de fala viram texto inserido em até 5 segundos. A meta ainda precisa ser medida.
- [ ] Uma captura de rede durante um ditado local mostra zero conexões do app.
