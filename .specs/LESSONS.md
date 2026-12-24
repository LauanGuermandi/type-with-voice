# LESSONS - auto-maintained by scripts/lessons.py

> Machine-owned. Do NOT hand-edit. Changes are overwritten on the next `lessons.py` write.
> Canonical state lives in `.specs/lessons.json`. Edit lessons only via the script.
> promote_threshold=2 distinct features · window_days=45 · quarantine_threshold=2

## Confirmed (load these at Plan/Checks)

Corroborated across multiple features. Safe to apply as guidance.

_none_

## Candidates (under observation - do NOT load as guidance yet)

Seen once or not yet corroborated. Tracked, not trusted.

### L-001 - Test clipboard insertion with a busy target window and with another process reading first.
- signal: `ac_gap` · recurrence: 1 feature(s) · scope: `windows` · harmful: 0
- features: voice-typing-mvp
- evidence: src/TypeWithVoice.Core/Windows/TextInserter.cs:81 (windows)
- last seen: 2026-12-24T20:10:04Z

### L-002 - Test word replacement with everyday words that differ from the term only in capitals.
- signal: `ac_gap` · recurrence: 1 feature(s) · scope: `terms` · harmful: 0
- features: voice-typing-mvp
- evidence: src/TypeWithVoice.Core/Terms/TermDictionary.cs:65 (terms)
- last seen: 2026-12-24T20:10:05Z

### L-003 - Test last-item actions after a second run that ends with no result.
- signal: `ac_gap` · recurrence: 1 feature(s) · scope: `dictation` · harmful: 0
- features: voice-typing-mvp
- evidence: src/TypeWithVoice.Core/Dictation/DictationSession.cs:229 (dictation)
- last seen: 2026-12-24T20:10:05Z

### L-004 - An offline test must assert that a new connection fails while it runs.
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `tests` · harmful: 0
- features: voice-typing-mvp
- evidence: tests/TypeWithVoice.Tests/Dictation/DictationFactoryTests.cs:49 (tests)
- last seen: 2026-12-24T20:10:05Z

### L-005 - Test filler removal with the same word used with meaning in the same position.
- signal: `ac_gap` · recurrence: 1 feature(s) · scope: `cleaning` · harmful: 0
- features: voice-typing-mvp
- evidence: src/TypeWithVoice.Core/Cleaning/SpeechTidier.cs:37 (cleaning)
- last seen: 2026-12-24T20:10:05Z

### L-006 - Bound a nothing-is-written test below the smallest partial write it must catch.
- signal: `weak_test` · recurrence: 1 feature(s) · scope: `tests` · harmful: 0
- features: voice-typing-mvp
- evidence: tests/TypeWithVoice.Tests/Audio/AudioRecorderTests.cs:105 (tests)
- last seen: 2026-12-24T20:10:05Z

## Quarantined (failed when applied - ignore)

A confirmed lesson that recurred alongside failure. Kept for the maintainer to review.

_none_
