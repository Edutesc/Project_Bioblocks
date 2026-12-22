# Conteúdo estruturado

## Contratos existentes

- Em Dev e Prod, AppContext conecta FirestoreQuestionSource ao serviço de sincronização. FirestoreQuestionRepository lê Questions. QuestionLocalRepository grava a coleção questions do LiteDB com QuestionDB.FromDomain e reconstrói o domínio com ToDomain.
- No Preview de questões, HardcodedQuestionSource fornece o modelo Question. QuestionUIManager seleciona o leitor de blocos para questionContent válido ou os containers legados conforme questionType.
- Question tem o campo opcional questionContent. O Firestore lê esse campo como mapa aninhado e QuestionDB guarda QuestionContentJson como JSON opcional no LiteDB. Documentos antigos continuam usando os campos questionText, questionType e questionImagePath. A versão do documento pertence ao novo formato.
- O leitor não conhece a sessão, o usuário nem eventos de resposta. A apresentação em produção continua a cargo de QuestionScene e AnswerScene, com o leitor integrado à ScrollView do enunciado.

## Antes da integração

Comparar os testes com a versão anterior. Conferir no ambiente de teste a pontuação, o ranking, o avatar, o bônus após cinco acertos, o bônus de mudança de nível e a reabertura offline. Uma prévia de conteúdo não exercita esses fluxos de conta. Qualquer migração de documentos e alteração dos conversores deve ser tratada em etapa separada.

## Experimentar no Unity

1. Abra `Assets/Scenes/ContentPreview/ContentPreviewScene.unity` e entre em Play Mode.
2. Use **Anterior** e **Próximo** para alternar entre texto com figura, texto curto, imagem isolada, duas figuras, fórmulas e leitura longa.
3. No objeto **ContentPreview**, edite **Examples** e **Illustrations** no Inspector. Para ver uma alteração durante o Play Mode, abra o menu do componente e selecione **Atualizar exemplo em Play Mode**. As edições da cena feitas em Play Mode são temporárias.
4. Para ajustar a apresentação, use `Assets/Prefabs/Content/QuestionContentStyle.asset`. As alterações em um ScriptableObject podem persistir mesmo em Play Mode. Reapresente o exemplo para aplicar o estilo.

A cena fica fora do build. As imagens de demonstração são referências locais a sprites existentes. Não é necessário selecionar um avatar, entrar em uma conta ou sincronizar o banco. O leitor não modifica os sprites e não assume a responsabilidade de destruí-los.

## Contrato da versão 1

- Cada documento tem uma lista não vazia de blocos em ordem de leitura. Cada bloco tem um identificador único dentro do documento.
- Text e Heading aceitam texto e a formatação de índices e cargas de ChemicalFormatter. Heading aceita níveis de 1 a 3. Ambos usam TextBlockView com prefabs distintos. Os caracteres exibidos dependem do atlas da fonte selecionada.
- Image pede uma chave de imagem e largura maior que zero e até 100% da coluna útil. Admite legenda e descrição alternativa. Se o provedor não encontrar a imagem, o leitor mostra a descrição ou um aviso.
- QuestionContentAdapter.TryCreate prioriza uma cópia de questionContent válido e produz um único bloco por questão legada ou com conteúdo estruturado inválido. Uma questão de imagem continua a usar a imagem como enunciado. O texto legado fica disponível como descrição alternativa.
- ContentRenderer.TryRender valida o documento antes de substituir o conteúdo atual. Um documento inválido preserva a leitura anterior e fornece um diagnóstico. O provedor síncrono da prévia serve apenas imagens locais. Na QuestionScene, o provedor assíncrono usa ImageSyncService e atualiza o bloco quando a imagem chega.

## Testes

No Test Runner do Unity, execute a suíte EditMode. StructuredContentTests cobre o modelo, a validação e a conversão de questões, inclusive a ida e volta por QuestionDB em memória. ContentRendererTests também entra em Play Mode para exercitar a cena de prévia, redimensionamento, legendas e imagem ausente.

## Persistência do questionContent

A versão 1 usa `schemaVersion: 1` e uma lista ordenada de blocos. Os tipos numéricos são 0 (Text), 1 (Image) e 2 (Heading). O campo Firestore `questionContent` é opcional. Um mapa inválido ou de versão desconhecida deixa disponíveis os campos legados; no cache, a propriedade opcional QuestionContentJson permite abrir os documentos já gravados sem migração destrutiva.

Os blocos de imagem devem usar a chave relativa à raiz Question do Storage (por exemplo, proteins/coluna_cromatografica). O pré-carregamento também enumera essas chaves. Na QuestionScene, as imagens estruturadas são carregadas pelo ImageSyncService (Resources na prévia). Manter os campos legados preenchidos durante a convivência com versões antigas do aplicativo.

O uploader do Editor e o código local da Cloud Function uploadQuestionBanks aceitam o conteúdo estruturado. A função preserva o conteúdo existente quando um cliente legado não envia o campo. A função precisa ser implantada separadamente antes do primeiro upload estruturado. Nenhum documento remoto foi alterado nesta etapa.

## Leitura na QuestionScene

`QuestionContentReader.prefab` reaproveita o estilo QuestionContentStyle e os três prefabs de blocos da prévia. Para perguntas estruturadas válidas, a instância é criada dentro do container de texto existente, sob o Content da ScrollView. Isso preserva a visibilidade definida pelos CanvasGroups e posiciona os botões de alternativas e dicas após a altura renderizada. Perguntas legadas de texto ou imagem continuam nos seus containers habituais.

As imagens começam com uma indicação de carregamento e, ao chegarem, atualizam apenas o bloco correspondente e a altura da ScrollView. Em caso de falha, aparece a descrição alternativa ou um aviso. O carregamento é cancelado ao trocar de pergunta ou destruir a cena. Sprites gerados e texturas baixadas são liberados, e os recursos compartilhados da prévia continuam pertencendo ao Unity. A ordem dos blocos e as regras de sessão, pontuação e temporizador permanecem independentes do leitor.
