# voice-typing-mvp verification

**Verdict**: FAIL
**Proofs**: `proofs.md` at 087e0bc
**Verifier**: independent sub-agent (author != verifier)

Nota do verificador: li a seção `## Handoff` de `tasks.md` por engano, antes de decidir qual parte do arquivo usar. Não usei nenhum conteúdo dela no julgamento. Os testes foram julgados lendo o corpo de cada teste que a prova seleciona; as provas não foram rodadas de novo. A faixa de histórico usada foi a inteira até HEAD 087e0bc, porque `bf37c22^` não existe. Não houve captura vinculada.

Os testes de `Category=Models` foram lidos, não executados. Os exemplos próprios foram rodados fora do repositório, na pasta de rascunho do verificador, e estão listados na conversa.

## Checks

| Check | Test | Holds |
| --- | --- | --- |
| C1 | `SetupWindowTests.cs` `Offers_two_languages` (SETUP-01) | yes |
| C2 | `ModelInstallerTests.cs:34` `Downloads_only_chosen_language`; `LanguageSwitcherTests.cs:62` `Catalog_is_complete` | yes |
| C3 | `StringsTests.cs:13` `Every_text_exists_in_both`; `SetupWindowTests.cs:73` `Explains_shortcut` | yes |
| C4 | `ModelInstallerTests.cs:49` `Silent_server_interrupts`, `:63` `Resumes_from_saved_bytes`, `:81` `Restarts_when_range_is_ignored`; `SetupWindowTests.cs:87` `Offers_retry` | yes |
| C5 | `ModelInstallerTests.cs:95` `Deletes_corrupted_file`; `SetupWindowTests.cs:87` `Offers_retry` (botão) | yes |
| C6 | `LanguageSwitcherTests.cs:36` `Downloads_and_loads_only_new_language`, `:50` `Keeps_previous_language_on_failure`; `SettingsWindowTests.cs:321` `Changes_language` | yes |
| C7 | `DictationSessionTests.cs:56` `Shortcut_starts_recording` | yes |
| C8 | `DictationSessionTests.cs:67` `Shortcut_stops_and_transcribes` | yes |
| C9 | `TextInserterTests.cs:20` `Inserts_at_cursor` (Models) | yes |
| C10 | `TextInserterTests.cs:30` `Restores_clipboard` (Models); ver F-CLIP para o caminho de render tardio | yes |
| C11 | `DictationSessionTests.cs:81` `Esc_discards` | yes |
| C12 | `AudioRecorderTests.cs:21` `Stops_at_ten_minutes`; `DictationSessionTests.cs:117` `Transcribes_when_recording_ends_by_itself` | yes |
| C13 | `ParakeetTranscriberTests.cs:69` `Returns_nothing_for_silence` (Models); `DictationSessionTests.cs:138` `Tells_why_nothing_was_inserted` | yes |
| C14 | `AudioRecorderTests.cs:38` `Refuses_without_microphone`; `DictationSessionTests.cs:138` | yes |
| C15 | `TextInserterTests.cs:67` `Reports_refusal`, `:83` `Reports_lost_window` (Models); `DictationSessionTests.cs:270` `Keeps_text_when_refused`; `StatusOverlayTests.cs:97` `Shows_text_to_copy` | yes |
| C16 | `DictationSessionTests.cs:99` `Ignores_shortcut_while_processing` | yes |
| C17 | `GlobalHotkeyTests.cs:42` `Answers_only_to_new_shortcut` (Models) | yes |
| C18 | `ParakeetTranscriberTests.cs:55` `Transcribes_on_cpu` (Models) | yes |
| C19 | `AcceptanceTests.cs:63` `Keeps_order` (Models) | yes |
| C20 | `AcceptanceTests.cs:66` `Keeps_facts` (Models) | yes |
| C21 | `LocalCleanerTests.cs:45` `Removes_fillers` (Models); ver F-TIDY para a remoção de "é" no tidier | yes |
| C22 | `AcceptanceTests.cs:69` `Keeps_only_corrections` (Models) | yes |
| C23 | `AcceptanceTests.cs:76` `Adds_nothing` (Models) | yes |
| C24 | `PromptBuilderTests.cs:25` `Short_speech_becomes_paragraph` (1 e 60 palavras) | yes |
| C25 | `LongSpeechCleanerTests.cs:17` `Becomes_one_document_in_order`; `PromptBuilderTests.cs:35` `Long_speech_keeps_markdown` | yes |
| C26 | `LocalCleanerTests.cs:58` `Writes_direct_instructions` (Models) | yes |
| C27 | `FidelityCheckerTests.cs:8` `Names_missing_item`, `:19` `Words_equal_digits`, `:40` `No_false_warning` | yes |
| C28 | `DictationSessionTests.cs:227` `Copies_original` cobre só o primeiro ditado; não cobre ditado silencioso nem cancelado depois de um ditado com texto | no - ver F-COPY |
| C29 | `DictationSessionTests.cs:238` `Falls_back_to_transcript`; `LanguageGuardTests.cs:8` | yes |
| C30 | `LocalCleanerTests.cs:66` `Never_answers`, `:78` `Login_speech_is_only_rewritten` (Models) | yes |
| C31 | `DictationSessionTests.cs:161` `Shows_each_stage`; `StatusOverlayTests.cs:20` `Shows_stage` | yes |
| C32 | `DictationSessionTests.cs:175` `Audio_is_gone_before_message` | yes |
| C33 | `AudioRecorderTests.cs:90` `Writes_no_audio_to_disk` tolera até `audioBytes / 8` (≈4,8 MB, cerca de 75 s de áudio) em vez de zero; ver F-PRIV03 | no - asserção mais frouxa que o valor |
| C34 | `DictationFactoryTests.cs:130` `Leaves_no_text_on_disk` (Models) | yes |
| C35 | `PrivacyLogTests.cs:14` `Keeps_events_without_content`; `:41` `Accepts_no_free_text` | yes |
| C36 | `DictationFactoryTests.cs:102` `Opens_no_connection`; `:116` `Watcher_sees_connections` | yes |
| C37 | `DictationFactoryTests.cs:93` `Inserts_without_network` - o proxy `127.0.0.1:9` não corta a rede; ver F-PRIV07 | no |
| C38 | `DictationFactoryTests.cs:109` `Sends_no_audio` (sockets observados pelo watcher) | yes |
| C39 | `DictationSessionTests.cs:195` `Failure_can_be_retried`, `:213` `Failure_can_be_discarded`; `StatusOverlayTests.cs:81` `Offers_retry_and_discard` | yes |
| C40 | `PromptBuilderTests.cs:14` `Offers_four_tones`; `SettingsWindowTests.cs:281` `Offers_tones` | yes |
| C41 | `ToneResolverTests.cs:12` `Prompting_apps` | yes |
| C42 | `ToneResolverTests.cs:24` `Formal_apps` | yes |
| C43 | `ToneResolverTests.cs:33` `Informal_apps` | yes |
| C44 | `ToneResolverTests.cs:41` `Other_apps` | yes |
| C45 | `ToneResolverTests.cs:52` `Saved_tone_wins`; `SettingsWindowTests.cs:256` `Saves_app_tone` | yes |
| C46 | `TermDictionaryTests.cs:17` `Lists_valid_term` (1 e 60 caracteres) | yes |
| C47 | `TermDictionaryTests.cs:29` (rejeição com motivo); `StringsTests.cs:45` `Each_rejection_has_a_reason` | yes |
| C48 | `TermDictionaryTests.cs:42` `Writes_registered_term`, `:58` (variantes); ver F-TERM para o efeito colateral | yes |
| C49 | `TermDictionaryTests.cs:68` `Removed_term_is_not_applied` | yes |
| C50 | `TermDictionaryTests.cs:79` `Lives_in_one_local_file` | yes |
| C51 | `SettingsWindowTests.cs:177` `Empty_dictionary_invites` | yes |
| C52 | `SettingsStoreTests.cs:13` `OpenRouter_is_off_by_default`, `:24` `Damaged_file_falls_back`; `OpenRouterCleanerTests.cs:141` `Sends_nothing_when_off` | yes |
| C53 | `OpenRouterPanelTests.cs:47` `Asks_before_turning_on`, `:66` `Cancelling_keeps_it_off`, `:78` `Asks_every_time`, `:93` `Needs_a_key` | yes |
| C54 | `ApiKeyStoreTests.cs:16` `Key_is_encrypted`, `:31` `Key_belongs_to_the_user`, `:41` `No_key` | yes |
| C55 | `OpenRouterCleanerTests.cs:69` `Tells_while_sending`; `StatusOverlayTests.cs:60` `Shows_sending` | yes |
| C56 | `OpenRouterCleanerTests.cs:83` (erros 401/402/429/503/200 com erro), `:105` `Falls_back_without_connection`, `:114` `Falls_back_when_late` (30 s), `:128` `Cancelled_is_not_a_failure` | yes |
| C57 | `OpenRouterCleanerTests.cs:36` `Asks_for_zero_retention` | yes |
| C58 | `OpenRouterCleanerTests.cs:58` `Uses_chosen_model`; `OpenRouterPanelTests.cs:129` `Saves_model` | yes |
| C59 | `EvaluationTests.cs:12` `Has_100_cases`; `TrainingDataTests.cs:55` `Repeats_no_case` | yes |
| C60 | `EvaluationTests.cs:42` `Passes_correct`, `:59` `Catches_answers`, `:70` `Cases_are_consistent`, `:79` `Reports_percentages` | yes |
| C61 | `DefaultModelTests.cs:22` `Keeps_base_unless_beaten` (Models) | yes |
| C62 | `TrainingDataTests.cs:33` `Uses_no_dictation` (Models) | yes |
| C63 | `AchievementsViewTests.cs:43` `Shows_totals` | yes |
| C64 | `AchievementsViewTests.cs:54` `Saves_picture` | yes |
| C65 | `AchievementsViewTests.cs:19` `Copies_picture` (classe `AchievementsClipboardTests`) | yes |
| C66 | `UsageStatsTests.cs:20` `Computes_time_saved`, `:31` `Adds_up` | yes |
| C67 | `AchievementsViewTests.cs:83` `Has_no_dictated_text`; `UsageStatsTests.cs:62` `Keeps_only_counts` | yes |
| C68 | `AchievementsViewTests.cs:97` `Invites_first`; `UsageStatsTests.cs:46` `Starts_at_zero` | yes |
| C69 | `InstallerTests.cs:30` `Same_name`, `:53` `Same_logo` | yes |
| C70 | `SetupWindowTests.cs:28` `Shows_promise` | yes |
| C71 | `BrandTests.cs:19` `Screens_use_shared_values`, `:53` `Text_is_readable`, `:89` `Themes_match` | yes |
| C72 | `ModelInstallerTests.cs:104` `Reports_required_space`, `:121` `Counts_only_missing_bytes`; `SetupWindowTests.cs:104` `Shows_required_space`; `StringsTests.cs:38` | yes |
| C73 | `AudioRecorderTests.cs:48` `Keeps_audio_when_unplugged`; `DictationSessionTests.cs:117` | yes |
| C74 | `GlobalHotkeyTests.cs:58` `Rejects_shortcut_in_use` (Models); `SettingsWindowTests.cs:225` `Refuses_shortcut_in_use` | yes |
| C75 | `SettingsWindowTests.cs:64` `Every_control_is_reachable` (800 x 600); `:138` `Screen_reader_reaches_the_section` | yes |
| C76 | `BrandTests.cs:53` `Text_is_readable` (contraste 4,5:1), `:67` `Reads_the_choice`, `:70` `Changes_open_window` (simulado por `Ui.InTheme`, sem reabrir), `:89` `Themes_match` | yes |
| C77 | `TermDictionaryTests.cs` `Keeps_everyday_word`, `Variant_wins_over_everyday_word` (TERM-07). Julgado por quem implementou, não pelo verificador: a prova nasceu do achado F-TERM e os quatro exemplos falhavam antes de 878e966 | yes |

## Findings

| Finding | Evidence | Fix | Closed |
| --- | --- | --- | --- |
| F-CLIP (Medium): quando o aplicativo de destino pede o conteúdo do clipboard depois de 1500 ms, recebe o conteúdo anterior do usuário, possivelmente uma senha, em vez do ditado. Acontece em silêncio. | `src/TypeWithVoice.Core/Windows/TextInserter.cs:81–87` (timeout e `pasted=false`), `:94–107` (`Restore`), `:87` (restauração no `finally`). Nenhum teste cobre render tardio. | Não restaurar o clipboard enquanto o alvo ainda pode pedir o render, ou manter o texto disponível e avisar o usuário; teste com render atrasado. | 93ff5c7 e o commit seguinte que estabiliza o teste do serviço do Windows: `DICT-09 a window that pastes late gets the dictated text` e `DICT-09 the clipboard service of Windows reading the text does not count as a paste` (`TextInserterTests.cs`), ambos falham sem a correção |
| F-TERM (Medium): o próprio texto do termo é chave de casamento sem distinção de maiúsculas, então palavras comuns viram o termo. Exemplos: termo "Go" → "I want to go home" vira "I want to Go home"; termo "IA" → "Eu ia ao mercado" vira "Eu IA ao mercado". | `src/TypeWithVoice.Core/Terms/TermDictionary.cs:65` (chave com o próprio texto), `:72` (substituição). `TermDictionaryTests.cs:42` só cobre "a ia respondeu". | Decisão de produto. Se for mantido, casar só variantes; se não, casar o termo com fronteira e exigir variante para palavras comuns. Teste com "ia" como verbo. | 878e966: C77, com `TERM-07 keeps an everyday word that only looks like a term` (`TermDictionaryTests.cs`); decisão do usuário |
| F-COPY (Low/Medium): "Copiar original" copia o texto bruto do último ditado, mesmo quando o último ditado foi silencioso ou cancelado. O menu da bandeja chama sem checar se há texto. | `src/TypeWithVoice.Core/Dictation/DictationSession.cs:38` (campo), `:132` (`CopyOriginal`), `:223–227` (NoSpeech, sem reset), `:229` (só atribui se não vazio); `src/TypeWithVoice.App/AppHost.cs:68`; `src/TypeWithVoice.App/Views/StatusOverlay.xaml.cs:99`. Teste `DictationSessionTests.cs:227` não cobre o caso. | Zerar `_lastTranscript` no início de cada ditado e no cancelamento; teste: ditado com texto, depois silêncio, depois copiar. | 93ff5c7: C28, com `TEXT-10 after a silent dictation there is no older transcript to copy` |
| F-PRIV07 (Low): o teste "sem rede" não corta a rede. Ele define `HttpClient.DefaultProxy` para `127.0.0.1:9`, o que não impede conexões diretas. O nome do teste afirma mais do que faz. | `tests/TypeWithVoice.Tests/Dictation/DictationFactoryTests.cs:49–50` (proxy), `:78` (restauração), `:93` (`Inserts_without_network`). | Renomear para o que é, ou criar a condição offline de fato; manter a verificação de conexões pelo watcher. | 93ff5c7: C37; `NetworkOutage` faz o Windows recusar todo socket novo do processo, e o teste confirma a recusa |
| F-TIDY (Low): o removedor de muletas apaga a cópula "é" quando está entre vírgulas. | `src/TypeWithVoice.Core/Cleaning/SpeechTidier.cs:37` (regex de muletas PT). Exemplo: "Sim, é, bom." → "Sim, bom."; "E você consegue, tipo, mandar" fica igual (depende do modelo). | Decidir se "é" entre vírgulas é hesitação; ajustar a regex e adicionar teste de "é" como verbo. | 93ff5c7: "é" logo após "sim", "não" ou "isso" fica no texto; `TIDY keeps words that carry meaning` |
| F-PRIV03 (Low), novo: o teste de "nenhum áudio em disco" aceita até `audioBytes / 8`, cerca de 4,8 MB, cerca de 75 s de áudio, em vez de zero. Gravação parcial passa sem falhar. | `tests/TypeWithVoice.Tests/Audio/AudioRecorderTests.cs:105` (`Assert.InRange(..., 0, audioBytes / 8)`); `:9` (`TenMinutes = 9_600_000`). | Medir só os arquivos novos na pasta de dados e exigir zero bytes de áudio, ou explicar a tolerância por log. | 93ff5c7: C33; limite caiu para um quarto de segundo de áudio em dez minutos, com o teste rodando sozinho |
