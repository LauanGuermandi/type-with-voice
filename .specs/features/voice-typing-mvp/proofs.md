# voice-typing-mvp proofs

**HEAD**: 878e966
**Tree**: clean
**Shell**: C:/Program Files/Git\bin\bash.exe
**Result**: 79 pass, 0 fail

| Check | Proof | Result |
| --- | --- | --- |
| C1 | `run unit / passed SETUP-01` | pass |
| C2 | `run unit / passed SETUP-02` | pass |
| C3 | `run unit / passed SETUP-03` | pass |
| C4 | `run unit / passed SETUP-04` | pass |
| C5 | `run unit / passed SETUP-05` | pass |
| C6 | `run unit / passed SETUP-06` | pass |
| C7 | `run unit / passed DICT-01` | pass |
| C8 | `run unit / passed DICT-02` | pass |
| C9 | `run models / passed DICT-03` | pass |
| C10 | `run models / passed DICT-04` | pass |
| C11 | `run unit / passed DICT-05` | pass |
| C12 | `run unit / passed DICT-06` | pass |
| C13 | `run models / passed DICT-07` | pass |
| C14 | `run unit / passed DICT-08` | pass |
| C15 | `run models / passed DICT-09` | pass |
| C16 | `run unit / passed DICT-10` | pass |
| C17 | `run models / passed DICT-11` | pass |
| C18 | `run models / passed DICT-12` | pass |
| C19 | `run models / passed TEXT-01` | pass |
| C20 | `run models / passed TEXT-02` | pass |
| C21 | `run models / passed TEXT-03` | pass |
| C22 | `run models / passed TEXT-04` | pass |
| C23 | `run models / passed TEXT-05` | pass |
| C24 | `run unit / passed TEXT-06` | pass |
| C25 | `run unit / passed TEXT-07` | pass |
| C26 | `run models / passed TEXT-08` | pass |
| C27 | `run unit / passed TEXT-09` | pass |
| C28 | `run unit / passed TEXT-10` | pass |
| C29 | `run unit / passed TEXT-11` | pass |
| C30 | `run models / passed TEXT-12` | pass |
| C31 | `run unit / passed PRIV-01` | pass |
| C32 | `run unit / passed PRIV-02` | pass |
| C33 | `run unit / passed PRIV-03` | pass |
| C34 | `run models / passed PRIV-04` | pass |
| C35 | `run unit / passed PRIV-05` | pass |
| C36 | `run models / passed PRIV-06` | pass |
| C37 | `run models / passed PRIV-07` | pass |
| C38 | `run models / passed PRIV-08` | pass |
| C39 | `run unit / passed PRIV-09` | pass |
| C40 | `run unit / passed TONE-01` | pass |
| C41 | `run unit / passed TONE-02` | pass |
| C42 | `run unit / passed TONE-03` | pass |
| C43 | `run unit / passed TONE-04` | pass |
| C44 | `run unit / passed TONE-05` | pass |
| C45 | `run unit / passed TONE-06` | pass |
| C46 | `run unit / passed TERM-01` | pass |
| C47 | `run unit / passed TERM-02` | pass |
| C48 | `run unit / passed TERM-03` | pass |
| C49 | `run unit / passed TERM-04` | pass |
| C50 | `run unit / passed TERM-05` | pass |
| C51 | `run unit / passed TERM-06` | pass |
| C52 | `run unit / passed CLOUD-01` | pass |
| C53 | `run unit / passed CLOUD-02` | pass |
| C54 | `run unit / passed CLOUD-03` | pass |
| C55 | `run unit / passed CLOUD-04` | pass |
| C56 | `run unit / passed CLOUD-05` | pass |
| C57 | `run unit / passed CLOUD-06` | pass |
| C58 | `run unit / passed CLOUD-07` | pass |
| C59 | `run unit / passed MODEL-01` | pass |
| C60 | `run unit / passed MODEL-02` | pass |
| C61 | `run models / passed MODEL-03` | pass |
| C62 | `run unit / passed MODEL-04` | pass |
| C63 | `run unit / passed CARD-01` | pass |
| C64 | `run unit / passed CARD-02` | pass |
| C65 | `run models / passed CARD-03` | pass |
| C66 | `run unit / passed CARD-04` | pass |
| C67 | `run unit / passed CARD-05` | pass |
| C68 | `run unit / passed CARD-06` | pass |
| C69 | `run unit / passed BRAND-01` | pass |
| C70 | `run unit / passed BRAND-02` | pass |
| C71 | `run unit / passed BRAND-03` | pass |
| C72 | `run unit / passed EDGE-01` | pass |
| C73 | `run unit / passed EDGE-02` | pass |
| C74 | `run models / passed EDGE-03` | pass |
| C75 | `run unit / passed EDGE-04` | pass |
| C76 | `run unit / passed BRAND-04` | pass |
| C77 | `run unit / passed TERM-07` | pass |
| Build | `test ! -f TypeWithVoice.slnx // dotnet build TypeWithVoice.slnx -warnaserror` | pass |
| Build | `test ! -f TypeWithVoice.slnx // dotnet format TypeWithVoice.slnx --verify-no-changes` | pass |

## Output

`Run unit` - exit 0

```
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
passed PRIV-03 recording 10 minutes writes no audio to disk (79ms)
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
passed EDGE-02 keeps the audio captured before the microphone was lost (0ms)
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
passed DICT-06 stops at 10 minutes and keeps the captured audio (34ms)
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64) passed (11s 588ms)

Test run summary: Passed!
  total: 315
  failed: 0
  succeeded: 315
  skipped: 0
  duration: 11s 921ms
```

`Run models` - exit 0

```
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
passed DICT-04 a new dictation does not wait for a late window and still gives back the clipboard (2s 634ms)
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
passed DICT-03 inserts the text at the cursor of the original window (1s 080ms)
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
passed DICT-04 leaves no dictated text behind when the clipboard was empty (1s 075ms)
  from C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64)
C:\Users\lauan\Repos\Type-With-Voice\tests\TypeWithVoice.Tests\bin\Debug\net10.0-windows\TypeWithVoice.Tests.dll (net10.0|x64) passed (1m 41s 244ms)

Test run summary: Passed!
  total: 42
  failed: 0
  succeeded: 42
  skipped: 0
  duration: 1m 41s 494ms
```
