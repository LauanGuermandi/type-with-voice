namespace TypeWithVoice.Core.Terms;

/// <summary>Everyday words that are also names or acronyms. In lower case they are the word, not the term.</summary>
internal static class CommonWords
{
    private const string Portuguese = """
        a ai aí ainda agora água alma alto amanhã amigo amor ano antes ao aos apenas aqui as até azul
        banco bar base bem boa bom brasa caixa cada café calma cara carta casa cedo céu claro com como conta cor
        da dado dados dar das de dela dele dia diz do dos e é ela ele eles em era essa esse esta está este eu
        faz fé fez fim fio flor foi fora força foz gente globo grande há hoje hora ia ideia ir isso
        já lá lado lar leve lhe livre logo lua luz mãe mais mar mas me meio mel melhor mesa meta meu mil minha moto muito mundo
        na nada nas nem no nós nos nova novo num o oi olá onde os ou ouro outro
        pai paz pé pela pelo pra para pode ponto por porto pós pouco praia primo pro que quem
        rede rei rio rir rua sal se sei sem ser seu sim só sob sol som sou sua sul
        tal tela tem ter teu tim tinha tio todo tu tudo um uma vai vale vem ver vez via vida viva vivo você voz vou
        """;

    private const string English = """
        a access act add age ago aid aim air all am amazon an and any apple are arc art as ask at
        bad base be best big bit block blue book box bus but buy by call can car case chat chrome clear cloud come cursor cut
        day did do dog done drive edge end excel eye far fast few fire fit flow for form fun
        gap get give go gold good got had has have he help her him his home hot how i if in it its
        jam job just keep key kind last late law let like line link live look loop lot love
        make man map may me mean men meta mint more most my near need new next no nor not notes notion now
        of off office old on one open or our out outlook own page pages pass pay people play post
        ran real red rest ride right ring run rust safe say see sense set she shift sign sit slack so some spark spring square stone stripe sun swift
        table take target team teams tell ten that the then they this tide time to too top try two
        up us use visa vision was way we well who why will win wing wise with word words work yes you your zoom
        """;

    private static readonly HashSet<string> Words =
        new((Portuguese + " " + English).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);

    public static bool Contains(string term) => Words.Contains(term);
}
