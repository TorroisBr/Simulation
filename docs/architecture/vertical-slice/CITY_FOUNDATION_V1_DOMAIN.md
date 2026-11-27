# City Foundation v1 — contrato técnico de domínio

**Proposta normativa para integração e revisão pela General Architecture.** O contrato concretiza o recorte aprovado no roadmap `d496af79a35bec9c9632c146579fa62f3d6eb76e`, cujo documento City Foundation tem o blob `3eb75cc4d3c7ed0f5747a47cfb85fe45df0e714f`. A autoria do domínio City está delegada. A General Architecture mantém as fronteiras entre aplicativos, o registro versionado e a atribuição da implementação.

## 1. Identidade, entrada e limites

| Item | Valor normativo |
|---|---|
| Gerador | `city.orthogonal-grid`, versão inteira `1` |
| Regras | `city.orthogonal-grid/rules-v1` |
| Formato | `simulation.city.project`, `schemaVersion` `1`, extensão `.city.json` |
| Entrada de geração | Uma seed `Int64`, de `-9223372036854775808` a `9223372036854775807`, inclusive |
| Coordenadas | Plano local em centímetros inteiros. X cresce à direita e Y para cima. A origem é o canto inferior esquerdo da área total. |
| Dimensões | Duas colunas e duas linhas de quarteirões. Faixa viária de `800 cm`. Extensão máxima de `18400 × 16400 cm`. |
| Contagens | 9 interseções, 12 segmentos viários, 4 quarteirões, 16 lotes e 16 footprints |
| Limites do leitor | `65536` bytes e profundidade JSON máxima `8`, contando o objeto raiz como nível `1` |

A seed é a única entrada configurável. A interface pode iniciar em `0`. O documento guarda a seed como texto decimal ASCII, sem `+`, zeros à esquerda ou `-0`. Coordenadas e contagens são números inteiros JSON. Toda aritmética do domínio é inteira. Use `Int64` para produtos, áreas e estado do gerador.

## 2. Geração determinística

### Estado e ordem dos sorteios

Use Park–Miller com multiplicador `48271` e módulo `p = 2147483647`. Inicialize o estado como `1 + modEuclidiano(seed, p − 1)`, em que o resto euclidiano está entre `0` e `p − 2`. Cada `Next(n)` primeiro atualiza o estado para `(48271 × estado) mod p` e depois retorna `estado mod n`. A redução por módulo faz parte do contrato. Duas seeds podem produzir a mesma geometria e ainda têm identidades de documento distintas.

Consuma os quatro primeiros sorteios nesta ordem, sempre com `Next(3)`:

1. Largura da coluna `0`, depois largura da coluna `1`. Cada largura é `6000 + 1000 × sorteio`.
2. Altura da linha `0`, depois altura da linha `1`. Cada altura é `5000 + 1000 × sorteio`.

Depois, percorra os quarteirões por linha crescente e, dentro de cada linha, por coluna crescente. Em cada quarteirão, processe primeiro a faixa sul e depois a norte. Para cada faixa, consuma um `Next(3)` para a divisão, seguido dos quatro sorteios de implantação do lote oeste e dos quatro do lote leste. Consuma inclusive os sorteios com `n = 1`. São **76 sorteios por documento**. A geração termina em uma passagem, sem resselecionar a seed ou tentar outro layout.

### Ruas e quarteirões

Use `i` para coluna e `j` para linha. A interseção `(j,i)` tem coordenadas `(Xᵢ,Yⱼ)`. Comece em `X₀ = Y₀ = 400`. Para cada coluna, `Xᵢ₊₁ = Xᵢ + 800 + larguraᵢ`. Para cada linha, `Yⱼ₊₁ = Yⱼ + 800 + alturaⱼ`.

- Crie um segmento horizontal em cada par de interseções vizinhas da mesma linha, orientado de oeste para leste. Crie um vertical em cada par vizinho da mesma coluna, orientado de sul para norte. Cada cruzamento tem uma interseção explícita e os segmentos terminam nela. A conectividade vem das referências aos nós.
- A superfície viária em cada interseção é um quadrado de `400 cm` de semilado. Entre os quadrados, cada segmento ocupa um retângulo de `800 cm` de largura, cortado nas faces dos quadrados. As superfícies podem compartilhar bordas. O mapa inteiro ocupa `[0, X₂ + 400] × [0, Y₂ + 400]`.
- O quarteirão `(j,i)` é `[Xᵢ + 400, Xᵢ₊₁ − 400] × [Yⱼ + 400, Yⱼ₊₁ − 400]`. Ele referencia os quatro segmentos limítrofes na ordem semântica sul, norte, oeste, leste.

### Lotes e footprints

Para um quarteirão `[x₀,y₀,x₁,y₁]`, corte em `yₘ = y₀ + (y₁ − y₀)/2`. A faixa `0` ocupa o sul e tem frente para o segmento sul. A faixa `1` ocupa o norte e tem frente para o segmento norte. Cada faixa usa seu próprio corte:

\[
x_c=x_0+(x_1-x_0)\,\bigl(45+5\,\operatorname{Next}(3)\bigr)/100.
\]

As divisões desse layout são exatas em centímetros. O lote `0` vai de `x₀` a `x_c`, e o lote `1` de `x_c` a `x₁`. Os quatro lotes cobrem o quarteirão. A frente de cada lote é toda a sua borda sul ou norte, conforme a faixa, e tem comprimento positivo.

O retângulo edificável usa recuo frontal de `500 cm`, traseiro de `300 cm` e lateral de `300 cm` em ambos os lados. Na faixa sul, o recuo frontal reduz a área a partir de `yMin`. Na faixa norte, a partir de `yMax`. Para cada lote, derive o único footprint na ordem:

1. Largura `w = 1200 + 300 × Next(4)`.
2. Altura `h = 1000 + 200 × Next(4)`.
3. `dx = Next(larguraEdificável − w + 1)`.
4. `dy = Next(alturaEdificável − h + 1)`.

O canto inferior esquerdo do footprint é o do retângulo edificável acrescido de `(dx,dy)`. Seu canto superior direito soma `(w,h)`. Encostar no limite do retângulo edificável é permitido. O menor retângulo edificável tem `2100 × 1700 cm`, suficiente para todos os tamanhos previstos.

## 3. IDs, proveniência e JSON canônico

Os IDs são derivados dos índices estruturais. Os índices são escritos em decimal sem preenchimento. A identidade de uma entidade fora do documento é o par `(documentId, id)`.

| Entidade | ID e referências |
|---|---|
| Documento | `city.orthogonal-grid/v1/<seed-decimal>` |
| Interseção | `n-<j>-<i>` |
| Segmento horizontal | `h-<j>-<i>`, de `n-j-i` a `n-j-(i+1)` |
| Segmento vertical | `v-<j>-<i>`, de `n-j-i` a `n-(j+1)-i` |
| Quarteirão | `b-<j>-<i>`, com quatro segmentos limítrofes |
| Lote | `l-<j>-<i>-<faixa>-<lote>`, com quarteirão e segmento de frente |
| Edifício | `f-<j>-<i>-<faixa>-<lote>`, com o lote correspondente |

### Schema fechado

As linhas abaixo definem os campos obrigatórios e sua ordem de serialização. Todos os nomes e valores textuais admitidos neste schema são ASCII. `rect` é sempre o array de quatro inteiros `[xMin,yMin,xMax,yMax]`, com área positiva.

| Objeto | Campos em ordem |
|---|---|
| Raiz | `format`, `schemaVersion`, `resultSha256`, `city` |
| `city` | `documentId`, `origin`, `intersections`, `streets`, `blocks`, `lots`, `buildings` |
| `origin` | `generatorId`, `generatorVersion`, `rulesId`, `seed`, `rulesSha256`, `requestSha256` |
| Interseção | `id`, `x`, `y` |
| Segmento | `id`, `fromId`, `toId` |
| Quarteirão | `id`, `rect`, `southStreetId`, `northStreetId`, `westStreetId`, `eastStreetId` |
| Lote | `id`, `blockId`, `frontStreetId`, `rect` |
| Edifício | `id`, `lotId`, `rect` |

`intersections`, `streets`, `blocks`, `lots` e `buildings` são arrays ordenados pelo `id` com comparação ordinal ascendente. Todos os IDs, referências, identificadores de formato e hashes são strings. `schemaVersion`, `generatorVersion`, `x`, `y` e os elementos de `rect` são números inteiros. Cada objeto admite somente os campos acima, uma vez cada, com os tipos definidos. A largura viária e as superfícies de rua são derivadas das regras e do grafo. Os retângulos de quarteirões, lotes e edifícios são materializados no arquivo.

A codificação canônica é UTF-8 sem BOM, sem espaços entre tokens, com inteiros decimais mínimos, strings ASCII literais entre aspas e exatamente um LF após o objeto raiz. Os hashes são SHA-256 em 64 caracteres hexadecimais minúsculos.

**`rulesSha256`** é o hash dos bytes da linha abaixo, seguida de um LF. O manifesto identifica as constantes da revisão. As fórmulas e a ordem dos sorteios deste contrato completam o significado de `rules-v1`.

```text
city.orthogonal-grid/rules-v1|cm|grid=2x2|road=800|width=6000,7000,8000|height=5000,6000,7000|frontage=45,50,55|setbacks=500,300,300|footprint-width=1200,1500,1800,2100|footprint-height=1000,1200,1400,1600|rng=48271,2147483647
```

**`requestSha256`** é o hash UTF-8 de cinco linhas. Cada linha, inclusive a última, termina em LF. Substitua os dois valores entre `< >` pelos textos indicados.

```text
simulation.city.request/v1
city.orthogonal-grid
1
<rulesSha256>
<seed-decimal>
```

**`resultSha256`** é o hash UTF-8 do objeto `city` na forma canônica, do `{` ao `}` inclusive, sem LF. O hash integral do arquivo, quando registrado como evidência, inclui o LF final. O hash esperado do manifesto de regras é a9d265ce34be09f2de8322d0048b919ab01a22c9209b0adfb3e6f08830c25963. Os três hashes têm cálculos distintos e verificáveis. Nenhum deles depende do caminho do arquivo, da cultura, do relógio ou do host.

## 4. Validação, Save/Reopen e falhas

Um único validador City atende o gerador, o codec e futuros consumidores. Ele exige as contagens e conjuntos exatos de IDs, unicidade, referências válidas e coincidência entre os IDs e suas posições ou entidades-pai. O documentId deve ser city.orthogonal-grid/v1/<seed-decimal>, derivado da seed declarada em forma canônica. Exige também:

- Grafo de `3 × 3` interseções com coordenadas nos eixos esperados, X₀ = Y₀ = 400 cm, 12 segmentos com os extremos prescritos e um único componente. Para cada par de eixos X consecutivos, subtraia 800 cm da diferença e exija largura em {6000, 7000, 8000}. Para cada par de eixos Y consecutivos, faça o mesmo e exija altura em {5000, 6000, 7000}. Segmentos são ortogonais, de comprimento positivo, sem duplicatas ou interseções fora de um nó comum.
- Quatro quarteirões delimitados pelos segmentos declarados, com os retângulos exatos derivados das faces viárias. Cada lote está no quarteirão declarado, tem frente sobre a faixa viária correta e integra a partição completa em duas faixas e dois lotes por faixa. Em cada faixa, usando Int64, exija que 100 × (x_c − x₀) seja exatamente 45, 50 ou 55 vezes (x₁ − x₀). Bordas podem coincidir. Interiores de lotes diferentes não podem se sobrepor.
- Um footprint por lote, com largura em {1200, 1500, 1800, 2100} cm e altura em {1000, 1200, 1400, 1600} cm, contido no retângulo com recuos e separado das superfícies viárias. O desvio de qualquer conjunto geométrico discreto produz city.invalid-geometry. Valide também o manifesto, o digest da solicitação e o digest do resultado.

**Open** lê com os limites definidos, valida a forma, os hashes e toda a geometria, e compara os bytes recebidos à reserialização canônica. Só então publica o documento na interface. Em caso de falha, o documento e a câmera anteriores permanecem disponíveis. O leitor verifica a consistência do arquivo materializado sem executar o gerador. Os digests verificam consistência de conteúdo. A correspondência exata entre seed e layout é verificada por regeneração.

**Save** valida e grava os bytes canônicos em um temporário no mesmo diretório. O commit é a publicação ou substituição atômica local, após concluir a gravação do temporário. Substituir um arquivo existente exige autorização explícita no host. Antes do commit, uma falha preserva o arquivo de destino anterior. Save/Reopen preserva os bytes, IDs, geometria e origem. O estado da câmera fica no host.

**Regeneração** recebe a identidade, versão e regras exatas do documento, além da seed. Produz um novo candidato em memória e compara o digest do resultado. Divergência retorna `city.regeneration-mismatch`, sem alterar o documento aberto. Mudança em qualquer regra que afete a saída congelada requer nova versão do gerador. Leitura compatível da geometria materializada e disponibilidade de regeneração são capacidades distintas.

| Falha | Disposição |
|---|---|
| Seed inválida ou identidade de geração desconhecida | `city.invalid-input` ou `city.unsupported-generator`. Sem documento gerado. |
| Leitura falha, tamanho excedido, JSON inválido ou profundidade excedida | `city.io`, `city.file-too-large` ou `city.invalid-json`, respectivamente. Sem publicar documento. |
| Formato/schema ou tuple de origem desconhecidos | `city.unsupported-schema` ou `city.unsupported-generator`. Sem fallback. |
| Campos, tipos, contagens, IDs ou referências inválidos | `city.invalid-document`. |
| Manifesto, solicitação ou resultado divergente | `city.digest-mismatch`. |
| Invariante espacial inválido | `city.invalid-geometry`. |
| Bytes fora da forma canônica | `city.noncanonical`. |
| Falha na publicação do arquivo | `city.io`. A operação informa se chegou ao ponto de commit. |

Para entrada de arquivo, a precedência segue a ordem da tabela a partir de leitura. Um discriminador de formato, schema ou origem ausente ou de tipo errado recebe city.invalid-document. Para um discriminador bem tipado e desconhecido, aplique city.unsupported-schema ou city.unsupported-generator antes das demais verificações do schema correspondente. Chaves duplicadas são JSON inválido para este codec. Dentro de cada classe, percorra campos na ordem do schema, entidades por ID ordinal e verificações geométricas na ordem acima. Forneça o código e um JSON Pointer para o primeiro erro identificável. Todo `Int64` é uma entrada válida. Se a construção falhar na validação, retorne `city.invalid-geometry` ou `city.invalid-document` com o diagnóstico correspondente e nenhum resultado parcial.

## 5. Host e fronteira de consumo

- **`City.Core`** possui os tipos, o gerador e o validador. **`City.ProjectFiles`** possui o codec e a gravação. As duas bibliotecas são .NET puro, sem tipos de UI. Avalonia fica em **`City.Studio`**, com o Shared Viewport já identificado pela árvore `8f7b204878c1235b1e0c049762daff537407c92b`.
- O host oferece seed, Generate, Save, Open, pan, zoom e Fit sobre os limites totais, com X à direita e Y projetado para cima na tela. O mínimo de inspeção exibe ID do documento, seed, versão e digest. Para a seleção factual, a precedência é edifício → lote → quarteirão → segmento → interseção. Em empate na mesma camada, vence o menor ID ordinal. A seleção mostra o ID, as dimensões e as referências já presentes no documento.
- Um futuro Viewer usa os tipos e o codec City para abrir o documento validado, em modo somente leitura e sem executar a geração. As coordenadas locais e os DTOs independentes de UI deixam aberta a apresentação em Atlas, Web e Unity. A qualificação da distribuição e do host Atlas fica sob General Architecture.
- O documento descreve geometria local. Sua identidade é própria e seus dados não incluem população, economia, `WorldId`, identidade de City da Simulation, Hex, ocupação ou autoridade de mutação. O recorte usa apenas a geometria retangular do domínio City e o viewport compartilhado.

## 6. Vetores e aceitação

Estes são vetores de referência derivados das fórmulas. Os arrays de coordenadas estão em centímetros.

| Seed | Estado inicial | Primeiro estado | `X` | `Y` |
|---:|---:|---:|---|---|
| `0` | `1` | `48271` | `[400,8200,15000]` | `[400,6200,13000]` |
| `-1` | `2147483646` | `2147435376` | `[400,7200,15000]` | `[400,7200,13000]` |
| `9223372036854775807` | `8` | `386168` | — | — |
| `-9223372036854775808` | `2147483639` | `2147097479` | — | — |

Para a seed `0`, os primeiros nove estados são `48271`, `182605794`, `1291394886`, `1914720637`, `2078669041`, `407355683`, `1105902161`, `854716505` e `564586691`. O quarteirão `b-0-0` tem `rect` `[800,800,7800,5800]`. Seu lote `l-0-0-0-0` tem frente `h-0-0` e `rect` `[800,800,4300,3300]`. O footprint `f-0-0-0-0` tem `rect` `[1744,1572,3844,2772]`.

A implementação deve:

1. Congelar quatro arquivos canônicos e seus SHA-256 integrais para as seeds da tabela, depois de conferir os vetores. Em dois processos com culturas e diretórios distintos, comparar bytes, digests e IDs. Gerar, salvar, reabrir e salvar novamente deve reproduzir os mesmos bytes.
2. Cobrir negativos de versão e formato, profundidade e tamanho, chave repetida, tipo ou campo inválido, digest divergente, ordem não canônica, ID duplicado, referência quebrada, rua desconectada ou cruzamento sem nó, lote sem frente ou sobreposto, largura/altura ou corte de faixa geometricamente coerente mas fora do conjunto discreto, e footprint fora dos recuos. Nos casos de geometria, recomputar os digests do fixture alterado para exercitar o diagnóstico espacial. Verificar preservação do documento aberto e do destino de Save quando uma operação falha antes do commit.
3. Validar o build bloqueado e o pacote Windows x64 offline. Na aceitação nativa, gerar `0` e `-1`, confirmar a diferença visível da malha, usar pan/zoom/Fit, inspecionar rua, lote e edifício, salvar, encerrar o Studio e reabrir em outro processo. Conferir digest e fatos selecionados. Registrar source commit, identidade do pacote, hashes dos arquivos e resultado da inspeção.

**Fronteira de entrega.** Os identificadores, constantes, limites, decisões de serialização e vetores acima são as escolhas deste contrato. Não foram executados. A General Architecture deve registrar este conteúdo em Git e fixar o commit e o blob integrais antes da revisão independente. O parecer fica em registro separado, com verificação de aplicabilidade ao tip. O handoff de implementação depende desse PASS e da designação explícita do responsável City. Esta entrega foi feita no chat, sem escrever arquivos, iniciar implementação ou comunicar um aceite em nome da General Architecture.
