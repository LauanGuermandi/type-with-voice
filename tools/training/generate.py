"""Makes the training data: clean texts written for this project become messy speech by rules.

The only sources are the files in texts/, so no dictation of anyone is used, and the right answer is always known.

  generate.py <output.jsonl> [--per-language 4000] [--seed 1] [--cases <folder>]
  generate.py --check <data.jsonl> [--cases <folder>]
"""
import argparse
import json
import random
import re
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
CASES = HERE.parent / "Evaluate" / "cases"
LANGUAGES = ("pt-BR", "en")
LONGEST_PARAGRAPH = 60  # PromptBuilder.LongestParagraphWords
SHARED_WORDS = 6  # a sequence this long in common with an evaluation case is a repetition

# imperative -> what people say, infinitive
VERBS = {verb.split()[0].capitalize(): verb.split()[1:] for verb in """
crie cria criar|coloque coloca colocar|mostre mostra mostrar|inclua inclui incluir|traduza traduz traduzir
deixe deixa deixar|desenvolva desenvolve desenvolver|avise avisa avisar|feche fecha fechar|guarde guarda guardar
use usa usar|gere gera gerar|leia lê ler|remova remove remover|calcule calcula calcular|ignore ignora ignorar
faça faz fazer|explique explica explicar|salve salva salvar|escreva escreve escrever|comece começa começar
cite cita citar|evite evita evitar|termine termina terminar|sugira sugere sugerir|encontre encontra encontrar
corrija corrige corrigir|mantenha mantém manter|monte monta montar|reserve reserva reservar|prefira prefere preferir
liste lista listar|prepare prepara preparar|proponha propõe propor|indique indica indicar|sincronize sincroniza sincronizar
permita permite permitir|revise revisa revisar|destaque destaca destacar|compare compara comparar|aponte aponta apontar
reescreva reescreve reescrever|responda responde responder|adicione adiciona adicionar|defina define definir
ordene ordena ordenar|documente documenta documentar|redesenhe redesenha redesenhar|peça pede pedir|troque troca trocar
teste testa testar|execute executa executar|pule pula pular|registre registra registrar|envie envia enviar
tente tenta tentar|separe separa separar|devolva devolve devolver|limite limita limitar|atualize atualiza atualizar
fale fala falar|instale instala instalar|altere altera alterar|apague apaga apagar|prometa promete prometer
pinte pinta pintar|some soma somar|mande manda mandar|conte conta contar|agradeça agradece agradecer|marque marca marcar
aceite aceita aceitar|esconda esconde esconder|pesquise pesquisa pesquisar|descarte descarta descartar|diga diz dizer|mova move mover
rode roda rodar|toque toca tocar|desenhe desenha desenhar|anote anota anotar|confira confere conferir|dê dá dar
escolha escolhe escolher|planeje planeja planejar|mencione menciona mencionar
""".strip().replace("\n", "|").split("|")}
ENGLISH_VERBS = set("""Create Put Show Include Translate Keep Build Notify Close Use Generate Read Remove Calculate Ignore Make
Explain Save Write Start Quote Avoid End Suggest Find Fix Plan Leave Choose List Prepare Propose Recommend Sync Let Review
Highlight Compare Point Rewrite Answer Add Set Sort Document Redesign Ask Change Test Run Skip Record Send Try Split Return
Limit Update Paint Tell Thank Mark Accept Hide Discard Move Rename Do Draw Research Check Give Say Separate Mention""".split())

SPEECH = {
    "pt-BR": {
        "corrections": ["{w}, não, {r}", "{w}, não, {r}", "{w}, quer dizer, {r}", "{w}, aliás, {r}", "{w}, não, na verdade {r}",
                        "{w}, ou melhor, {r}", "{w}, não, espera, {r}", "{w}, desculpa, {r}", "{w}... não, {r}", "{w}, opa, {r}"],
        "again": ["Não, ", "Quer dizer, ", "Não, espera, ", "Aliás, ", "Não, esquece, "],
        "forget": ["Não, esquece isso.", "Ah, não, deixa isso pra lá.", "Pensando bem, não precisa disso."],
        "fillers": ["é,", "tipo,", "assim,", "sabe,", "né,", "ahn,", "tipo assim,", "olha,"],
        "openers": ["é, então,", "então,", "bom,", "ahn,", "olha,", "seguinte,", "tá,", "beleza,"],
        "links": ["e", "aí", "e aí", "ah, e", "e também", "também"],
        "endings": ["tá", "né", "beleza", "por favor", "ok"],
        "numbers": dict(zip("2 3 4 5 6 7 8 9 10 12 20 30 40 50".split(),
                            "dois três quatro cinco seis sete oito nove dez doze vinte trinta quarenta cinquenta".split())),
    },
    "en": {
        "corrections": ["{w}, no, {r}", "{w}, no, {r}", "{w}, I mean, {r}", "{w}, actually, {r}", "{w}, no, actually {r}",
                        "{w}, or rather, {r}", "{w}, no, wait, {r}", "{w}, sorry, {r}", "{w}... no, {r}", "{w}, oops, {r}"],
        "again": ["No, ", "I mean, ", "No, wait, ", "Actually, ", "No, forget it, "],
        "forget": ["No, forget that.", "Oh, no, never mind that.", "On second thought, that's not needed."],
        "fillers": ["um,", "like,", "you know,", "uh,", "well,", "I mean,"],
        "openers": ["um, so,", "so,", "okay,", "uh,", "look,", "well,", "alright,"],
        "links": ["and", "then", "and then", "oh, and", "and also", "also"],
        "endings": ["okay", "you know", "right", "please"],
        "numbers": dict(zip("2 3 4 5 6 7 8 9 10 12 20 30 40 50".split(),
                            "two three four five six seven eight nine ten twelve twenty thirty forty fifty".split())),
    },
}
# What people say between the ideas. None of it is written.
RAMBLING = {
    "pt-BR": {
        "openers": ["Bom, deixa eu te explicar.", "Então, é o seguinte.", "Olha só.", "Deixa eu pensar aqui.", "Bom, vamos lá.",
                    "É, então, eu estava pensando aqui.", "Seguinte, presta atenção."],
        "asides": ["Isso é muito importante.", "Não sei se eu fui claro.", "Deixa eu ver o que mais.", "Isso está me incomodando.",
                   "Enfim.", "Sei lá.", "Entendeu?", "Como é que eu vou dizer.", "Isso é importante para mim.", "O que mais.",
                   "Você entendeu, né.", "Não gosto disso.", "É isso.", "Isso não deveria acontecer."],
        "again": ["É aquilo que eu falei, ", "Então, como eu disse, ", "Repetindo, ", "Porque assim, ", "", "", ""],
        "closers": ["Acho que é isso.", "É isso aí.", "Por enquanto é só isso.", "Era isso que eu queria."],
        "breaks": ["porque", "para", "que", "mas", "quando", "e", "com", "sem", "se", "então", "só"],
    },
    "en": {
        "openers": ["Okay, let me explain.", "So, here's the thing.", "Look.", "Let me think here.", "Alright, let's go.",
                    "Um, so, I was thinking here."],
        "asides": ["This is very important.", "I don't know if I was clear.", "Let me see what else.", "This is bothering me.",
                   "Anyway.", "I don't know.", "You see?", "How do I put this.", "That matters to me.", "What else.",
                   "You get it, right.", "I don't like that.", "That's it.", "That shouldn't happen."],
        "again": ["It's what I said, ", "So, like I said, ", "Again, ", "Because, like, ", "", "", ""],
        "closers": ["I think that's it.", "That's about it.", "That's all for now.", "That's what I wanted."],
        "breaks": ["because", "to", "that", "but", "when", "and", "with", "without", "if", "so", "for"],
    },
}
THOUSAND = ("mil", "thousand")
SLOT = re.compile(r"\{([^{}]+)\}")


def load(language):
    """Returns the subjects, [(title, [sentence])], the messages, [(spoken, {tone: written})], and the plain sentences."""
    subjects, messages, plain, section = [], [], [], 0
    for line in (HERE / "texts" / f"{language}.txt").read_text(encoding="utf-8").splitlines():
        if line.startswith("# "):
            subjects.append((line[2:], []))
        elif " | " in line:
            spoken, formal, informal, neutral = line.split(" | ")
            messages.append((spoken, {"Formal": formal, "Informal": informal, "Neutral": neutral}))
        elif line.startswith("="):
            section += 1  # the messages come first, then the plain sentences
        elif line:
            (plain if section == 2 else subjects[-1][1]).append(line)
    return subjects, messages, plain


def load_rambling(language):
    """Returns [(title, [[written, spoken, spoken, spoken]])]. The spoken forms use the values of the written one: {1}, {2}."""
    subjects = []
    for line in (HERE / "texts" / f"rambling.{language}.txt").read_text(encoding="utf-8").splitlines():
        if line.startswith("# "):
            subjects.append((line[2:], []))
        elif line:
            subjects[-1][1].append(line.split(" | "))
    return subjects


def lower_first(text):
    return text if re.match(r"I\b|[A-Z]{2}", text) else text[:1].lower() + text[1:]


def ask(rng, language, sentence):
    """Turns an instruction into the way a person asks for it. Other sentences stay as they are."""
    first, _, rest = sentence.partition(" ")
    if language == "pt-BR":
        if first == "Não" and rest.split(" ")[0].capitalize() in VERBS:
            verb, _, rest = rest.partition(" ")
            said = VERBS[verb.capitalize()]
            return rng.choice([f"não {said[0]} {rest}", f"não {said[0]} {rest}", f"não quero que você {verb} {rest}",
                               f"não é pra {said[1]} {rest}"])
        if first in VERBS:
            said = VERBS[first]
            return rng.choice([f"{said[0]} {rest}", f"{said[0]} {rest}", f"{said[0]} {rest}", f"{first.lower()} {rest}",
                               f"eu quero que você {first.lower()} {rest}", f"preciso que você {first.lower()} {rest}",
                               f"você pode {said[1]} {rest}", f"é pra {said[1]} {rest}"])
    else:
        if sentence.startswith("Do not "):
            return rng.choice(["don't ", "don't ", "I don't want you to ", "please don't "]) + sentence[7:]
        if first in ENGLISH_VERBS:
            return rng.choice(["", "", "", "I want you to ", "I need you to ", "can you ", "you should "]) + lower_first(sentence)
    return lower_first(sentence)


def fill(rng, language, spoken, written, corrections):
    """Chooses the values. Some are said wrong first, so the speech has both and the written text only the right one."""
    speech = SPEECH[language]
    values = []

    def said(slot):
        options = slot[1].split("/")
        right = rng.choice(options)
        values.append(right)
        if len(options) == 1 or rng.random() > corrections:
            return right
        wrong = rng.choice([o for o in options if o != right])
        following = re.match(r"(?: \w+){1,2}", spoken[slot.end():])
        tail = following[0] if following and rng.random() < 0.25 else ""
        return rng.choice(speech["corrections"]).format(w=wrong + tail, r=right)

    said_text = SLOT.sub(said, spoken)
    written_text = re.sub(r"\{(\d+)\}", lambda m: values[int(m[1]) - 1], written)
    return said_text, written_text


def numbered(template):
    """The written side of an instruction: the same sentence, with its slots numbered."""
    count = iter(range(1, 99))
    return SLOT.sub(lambda _: "{%d}" % next(count), template)


def spell_numbers(rng, language, said, written):
    """Some numbers are said as words. The written text keeps the form that was said."""
    for digits, word in SPEECH[language]["numbers"].items():
        whole = rf"(?<![\w.,/]){digits}(?![\w/]|[.,]\d)"
        if re.search(whole, written) and rng.random() < 0.25:
            if language == "pt-BR" and digits == "2":
                continue  # "dois" and "duas" depend on the noun
            said, written = re.sub(whole, word, said), re.sub(whole, word, written)
    return said, written[:1].upper() + written[1:]


def mess_up(rng, language, said):
    """Adds contractions, fillers and repeated words, never touching what the sentence says."""
    if language == "pt-BR" and rng.random() < 0.75:
        said = shorten(said)
    words = said.split(" ")
    if len(words) > 4 and rng.random() < 0.3:
        places = [i for i in range(1, len(words) - 1) if words[i] not in THOUSAND]  # "8 thousand" is one number
        words.insert(rng.choice(places), rng.choice(SPEECH[language]["fillers"]))
    if len(words) > 4 and rng.random() < 0.15:
        at = rng.randrange(len(words) - 2)
        if words[at].isalpha() and words[at].lower() not in ("não", "no", *THOUSAND):
            words.insert(at, words[at])
    return " ".join(words)


def speak(rng, language, sentences):
    """Joins the sentences as a transcriber writes them: full stops or commas, with links between the sentences."""
    speech = SPEECH[language]
    text = ""
    for i, sentence in enumerate(sentences):
        question = sentence.endswith("?")
        body = sentence.rstrip(".?")
        if i == 0:
            body = f"{rng.choice(speech['openers'])} {body}" if rng.random() < 0.45 else body
        elif rng.random() < 0.45 and not body.startswith(tuple(speech["again"])):
            body = f"{rng.choice(speech['links'])} {body}"
        if rng.random() < 0.15 and not question:
            body += ", " + rng.choice(speech["endings"])
        joined = i + 1 < len(sentences) and not question and rng.random() < 0.2
        starts = not text or text.endswith((". ", "? "))
        text += (body[:1].upper() + body[1:] if starts else body) + ("? " if question else ", " if joined else ". ")
    return text.strip()


def instructions(rng, language, subjects, count):
    title, chosen = rng.choice(subjects)
    if count > len(chosen):
        chosen = chosen + rng.choice([s for s in subjects if s[0] != title])[1]
    kept = sorted(rng.sample(range(len(chosen)), min(count, len(chosen))))
    said, written = [], []
    for i in kept:
        template = chosen[i]
        if rng.random() < 0.06 and "{" in template:  # the whole sentence is said again
            options = SLOT.search(template)[1].split("/")
            wrong, right = rng.sample(options, 2)
            other = {"w": SLOT.sub(wrong, template, count=1), "r": SLOT.sub(right, template, count=1)}
            rest = [rng.choice(s[1].split("/")) for s in SLOT.finditer(other["r"])]
            first, second = (SLOT.sub(lambda _, v=iter(rest): next(v), other[k]) for k in "wr")
            said += [mess_up(rng, language, ask(rng, language, first)),
                     rng.choice(SPEECH[language]["again"]) + ask(rng, language, second)]
            written.append(second)
            continue
        spoken, right = fill(rng, language, ask(rng, language, template), numbered(template), 0.35)
        spoken, right = spell_numbers(rng, language, spoken, right)
        said.append(mess_up(rng, language, spoken))
        written.append(right)
    if len(kept) < len(chosen) and rng.random() < 0.05:  # a sentence is said and then given up
        extra = rng.choice([chosen[i] for i in range(len(chosen)) if i not in kept])
        dropped, _ = fill(rng, language, ask(rng, language, extra), "", 0)
        said += [dropped, rng.choice(SPEECH[language]["forget"])]
    return title, speak(rng, language, said), written


def broken(rng, language, said):
    """A pause to think becomes a full stop in the transcript: "I want it. Because it is slow"."""
    words = said.split(" ")
    places = [i for i in range(3, len(words) - 2) if words[i].lower() in RAMBLING[language]["breaks"]]
    for at in rng.sample(places, min(len(places), rng.choice([0, 0, 1, 1, 2]))):
        words[at - 1] = words[at - 1].rstrip(",.") + "."
        words[at] = words[at][:1].upper() + words[at][1:]
    if rng.random() < 0.12 and len(words) > 6:  # a sentence that starts twice
        words = [*words[:3], words[2].rstrip(",.") + "...", *words]
    return " ".join(words)


def asked(rng, language, subject):
    """A subject of the plain texts in the form of the rambling ones: the same words, asked in two ways."""
    title, sentences = subject
    return title, [[s, *(ask(rng, language, numbered(s)) for _ in range(2))] for s in sentences]


def rambling(rng, language, subjects):
    """Someone thinking aloud: each idea in other words, sometimes twice, with asides. It is written once, and well."""
    speech = RAMBLING[language]
    title, ideas = rng.choice(subjects)
    if rng.random() < 0.25:  # the person changes the subject, so the model cannot guess what comes next
        ideas = rng.sample(ideas, min(3, len(ideas))) + rng.sample(rng.choice(subjects)[1], 2)
    kept = sorted(rng.sample(range(len(ideas)), rng.choice([n for n in (1, 2, 2, 3, 4, 5, 5, 6, 6) if n <= len(ideas)])))
    said, written, unsaid = [], [], []

    def add(sentence):
        end = "?" if sentence.endswith("?") else "."
        body = mess_up(rng, language, broken(rng, language, sentence.rstrip("?.")))
        said.append(body[:1].upper() + body[1:] + end)

    if rng.random() < 0.35:
        said.append(rng.choice(speech["openers"]))
    for i in kept:
        values = []

        def choose(slot):
            values.append(rng.choice(slot[1].split("/")))
            return values[-1]

        text = SLOT.sub(choose, ideas[i][0])
        first, *others = rng.sample(ideas[i][1:], len(ideas[i]) - 1)

        def spoken(form, correct):
            def value(slot):
                right = values[int(slot[1]) - 1]
                others = [o for o in SLOT.findall(ideas[i][0])[int(slot[1]) - 1].split("/") if o != right]
                if correct and others and right.isdigit() and rng.random() < 0.2:
                    return rng.choice(SPEECH[language]["corrections"]).format(w=rng.choice(others), r=right)
                return right
            return SLOT.sub(value, form)

        add(spoken(first, True))
        written.append(text)
        if rng.random() < 0.2:
            add(rng.choice(speech["again"]) + spoken(others[0], False))
        elif rng.random() < 0.35:
            unsaid.append(spoken(others[0], False))
        if rng.random() < 0.25:
            said.append(rng.choice(speech["asides"]))
        if len(unsaid) > 0 and i != kept[-1] and rng.random() < 0.3:
            add(rng.choice(speech["again"]) + unsaid.pop(0))
    if unsaid and rng.random() < 0.7:  # an idea comes back at the end
        add(rng.choice(speech["again"]) + unsaid.pop())
    if rng.random() < 0.25:
        said.append(rng.choice(speech["closers"]))
    text = " ".join(said)
    if len(text.split()) > LONGEST_PARAGRAPH:
        right = f"# {title}\n\n" + "\n".join(f"- {w}" for w in written)
    else:
        right = " ".join(written)
    return {"language": language, "tone": "Prompting", "speech": text, "written": right}


def shorten(said):
    """The contractions of spoken Portuguese."""
    for full, short in (("para o ", "pro "), ("para os ", "pros "), ("para a ", "pra "), ("para ", "pra "), ("está ", "tá ")):
        said = re.sub(rf"\b{full}", short, said)
    return said


def everyday(rng, language, plain):
    """Sentences that are already right: the model must only take out what the speech added."""
    chosen = rng.sample(plain, rng.choice([1, 1, 2, 3, 4]))
    informal = rng.random() < 0.3
    said = [mess_up(rng, language, lower_first(s[:-1])) + s[-1] for s in chosen]
    written = [shorten(s) if informal and language == "pt-BR" else s for s in chosen]
    return {"language": language, "tone": "Informal" if informal else "Neutral",
            "speech": speak(rng, language, said), "written": " ".join(written)}


def example(rng, language, subjects, messages, plain, thinking):
    kind = rng.random()
    if kind < 0.45:
        return rambling(rng, language, thinking if kind < 0.25 else [asked(rng, language, s) for s in rng.sample(subjects, 2)])
    if rng.random() < 0.2:
        return everyday(rng, language, plain)
    kind = rng.random()
    if kind < 0.6:
        long = kind < 0.25
        title, speech, written = instructions(rng, language, subjects, rng.randint(7, 11) if long else rng.randint(1, 5))
        if len(speech.split()) > LONGEST_PARAGRAPH:
            text = f"# {title}\n\n" + "\n".join(f"- {w}" for w in written)
        else:
            text = " ".join(written)
        return {"language": language, "tone": "Prompting", "speech": speech, "written": text}

    tone = rng.choice(["Formal", "Informal", "Neutral"])
    said, written = [], []
    for spoken, by_tone in rng.sample(messages, rng.choice([1, 1, 2, 2, 3])):
        spoken, right = fill(rng, language, spoken, by_tone[tone], 0.35)
        said.append(mess_up(rng, language, spoken) + ("?" if right.endswith("?") else "."))
        written.append(right)
    return {"language": language, "tone": tone, "speech": speak(rng, language, said), "written": " ".join(written)}


def words(text):
    return re.findall(r"\w+", text.lower())


def sequences(text):
    found = words(text)
    return {tuple(found[i:i + SHARED_WORDS]) for i in range(len(found) - SHARED_WORDS + 1)}


def evaluation_sequences(folder):
    """What the training data must not contain. Marks become the speech that the evaluation really uses."""
    found = set()
    for language in LANGUAGES:
        lines = (Path(folder) / f"{language}.txt").read_text(encoding="utf-8").splitlines()
        for line in lines:
            found |= sequences(re.sub(r"\[([^\]|]+)[^\]]*\]", r"\1", line[2:]).replace("~", ""))
    if not found:
        sys.exit(f"No evaluation cases in {folder}.")
    return found


def repeats(entry, forbidden):
    return not forbidden.isdisjoint(sequences(entry["speech"]) | sequences(entry["written"]))


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("output", nargs="?")
    parser.add_argument("--check")
    parser.add_argument("--per-language", type=int, default=4000)
    parser.add_argument("--seed", type=int, default=1)
    parser.add_argument("--cases", default=str(CASES))
    options = parser.parse_args()
    sys.stdout.reconfigure(encoding="utf-8")
    sys.stderr.reconfigure(encoding="utf-8")
    forbidden = evaluation_sequences(options.cases)

    if options.check:
        entries = [json.loads(line) for line in Path(options.check).read_text(encoding="utf-8").splitlines()]
        repeated = [e["speech"] for e in entries if repeats(e, forbidden)]
        if repeated:
            sys.exit(f"{len(repeated)} of {len(entries)} examples repeat an evaluation case. First: {repeated[0]}")
        print(f"{len(entries)} examples, none repeats an evaluation case.")
        return
    if not options.output:
        parser.error("say where to write the data")

    rng = random.Random(options.seed)
    entries, dropped = {}, 0
    for language in LANGUAGES:
        subjects, messages, plain = load(language)
        thinking = load_rambling(language)
        wanted = len(entries) + options.per_language
        while len(entries) < wanted:
            entry = example(rng, language, subjects, messages, plain, thinking)
            if repeats(entry, forbidden):
                dropped += 1
            else:
                entries[entry["speech"]] = entry
    shuffled = list(entries.values())
    rng.shuffle(shuffled)
    with open(options.output, "w", encoding="utf-8", newline="\n") as file:
        file.writelines(json.dumps(e, ensure_ascii=False) + "\n" for e in shuffled)
    print(f"{len(shuffled)} examples written, {dropped} dropped because they repeated an evaluation case.")


if __name__ == "__main__":
    main()
