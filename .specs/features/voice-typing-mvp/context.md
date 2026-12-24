# Voice Typing MVP Context

**Gathered:** 2026-12-24
**Spec:** `.specs/features/voice-typing-mvp/spec.md` (ainda não escrita)
**Status:** Em discussão

---

## Feature Boundary

App de ditado por voz no estilo do Typeless: a pessoa fala e recebe o texto limpo no app que está usando. Pedido original: "quero fazer uma app estilo https://www.typeless.com/ mas com um diferencial atrativo e com bom marketing".

---

## Implementation Decisions

### Diferencial

- "Privacidade comprovável", escolhida entre quatro opções. Descrição da opção: "Sua voz nunca sai do seu PC", tudo local e funciona sem internet.

### Processamento

- user: "local, ou conexão com openrouter. as duas opções. da pra fazer finetunning em um modelo pequeno pra resolver isso?"
- O fine-tuning é uma pergunta do usuário, ainda não uma decisão.

### Objetivo da primeira versão

- "Vender desde o início". Descrição da opção: inclui conta, limite do plano grátis e assinatura.

### Marketing

- "Nome e marca" e "Viralidade no app".
- Landing page e kit de lançamento foram oferecidos e não escolhidos.

---

## Specific References

- https://www.typeless.com/ - referência de produto. Se o visual do site vincula ou é só inspiração: em aberto.

---

## Deferred Ideas

- Landing page
- Kit de lançamento

---

## Round 2 Answers (2026-12-24)

### Cobrança

- "Licença vitalícia (Recomendado)". Descrição da opção: plano grátis limitado e pagamento único para liberar tudo, com chave de licença e sem conta. Substitui a conta e a assinatura descritas na opção "Vender desde o início".

### Prova de privacidade

- user: "coloque informações de ações do tipo "... gerando prompt", "excluindo arquivos de audio""
- O app mostra cada etapa enquanto acontece. Painel de rede, modo cofre e código aberto foram oferecidos e não escolhidos.

### Idiomas

- user: "pt-br e ingles. seleciona qual usar no momento da instalação, e so carrega os arquivos dessa linguagem"

### Recursos

- Escolhidos: "Dicionário pessoal" e "Tom por aplicativo".
- user: "tem que melhorar o texto falado seguindo praticas de prompt engineering ou usar ASD-STE100 o que fizer mais sentido. em resumo eu vou falar muita coisa, e tem que sair um prompt bom baseado no que eu falei, mas tendo todas informações e na mesma ordem. crie um tom 'prompting' tbm"
- Editar por voz e histórico local foram oferecidos e não escolhidos.

### Propostas ditas ao usuário, ainda sem confirmação explícita

- Windows primeiro; local por padrão; OpenRouter desligado de início, com chave do cliente, só texto e provedores sem retenção; Typeless como inspiração.

---

## Round 3 Answers (2026-12-24)

- Nome: "Type With Voice".
- Cobrança: user: "faça algo funcional, sem licença, full access. decidimos depois que funcionar". Substitui, nesta versão, a licença vitalícia da rodada 2.
- Tom Prompting: "Adapta ao tamanho (Recomendado)". Fala curta vira parágrafo; fala longa ganha títulos e listas em Markdown, na ordem falada.
- Viralidade: "Cartão de conquistas (Recomendado)". Imagem gerada no PC com palavras ditadas, tempo economizado e "0 áudios enviados", sem conteúdo dos ditados.

---

## Hardware alvo (2026-12-24)

- user: "vai ser executado em um notebook i5 12 gen, 16gb de ram, e video padrão"
- Consequência: a escolha dos modelos é feita pelo desempenho só com CPU ou vídeo integrado. O PC de desenvolvimento (i5-13400 e RTX 3050) serve para o fine-tuning, não como referência de velocidade.

---

## Escolhas de desenho (2026-12-24)

- Arquitetura: ".NET 10 + WPF (Recomendado)".
- Fine-tuning: "Sim, vira P1 (Recomendado)". Descrição da opção: primeiro o app ditando com o modelo pronto, depois o ajuste do 0,8B, antes de considerar a versão concluída.

---

## Entrega do modelo ajustado (2026-12-24)

- user: "Dentro do instalador (Recomendado)". O modelo de texto ajustado vai no instalador e serve aos dois idiomas; nada é publicado. O app baixa só os arquivos de voz do idioma escolhido.
- O arquivo fica em `models/text.gguf`, fora do Git. `default-model.json` guarda o SHA-256, conferido pelo teste e por `installer/build.ps1`.

---

## Visual (2026-12-24)

- user: "quero estilo apple premium"; depois "não gostei do verde, use uma cor premium. melhore o cartão, esta muito fraco de leyout, talvez parecer uma cartão real, ticket".
- Proposta: grafite e champanhe, temas claro e escuro, cartão em formato de ingresso. user: "deixe so a parte de cima do cartão. faça".
- Consequência: o cartão não tem canhoto, código de barras nem a frase da marca. O app segue o tema do Windows. O aviso flutuante é escuro nos dois temas.

---

## Escolha do modelo ajustado (2026-12-24)

- Casos corretos em 100 (pt-BR/en): original 76/75, primeiro ajuste 95/93, segundo ajuste 93/92. Foi adotado o segundo.
- Motivo: em 42 falas novas por idioma, lidas uma a uma, o primeiro ajuste escrevia errado ("Precisado que você", "Você se o ônibus") e mudava pedidos. A nota não mede isso, porque só procura palavras.
- Falha rara do segundo: responder em outro idioma. `LanguageGuard` trata como falha do modelo e vale TEXT-11.
