# Conteúdo estruturado

## Contratos existentes

- Em Dev e Prod, AppContext conecta FirestoreQuestionSource ao serviço de sincronização. FirestoreQuestionRepository lê Questions. QuestionLocalRepository grava a coleção questions do LiteDB com QuestionDB.FromDomain e reconstrói o domínio com ToDomain.
- No Preview de questões, HardcodedQuestionSource fornece o modelo Question. QuestionUIManager seleciona texto ou imagem conforme questionType.
- Os blocos vivem em memória. O adaptador lê os campos existentes sem escrever em Question, QuestionDB, cache ou Firestore. A versão do documento pertence ao novo formato.
- O leitor não conhece a sessão, o usuário nem eventos de resposta. A apresentação em produção continua a cargo de QuestionScene e AnswerScene.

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
- QuestionContentAdapter.TryCreate produz um único bloco por questão legada. Uma questão de imagem continua a usar a imagem como enunciado. O texto legado fica disponível como descrição alternativa.
- ContentRenderer.TryRender valida o documento antes de substituir o conteúdo atual. Um documento inválido preserva a leitura anterior e fornece um diagnóstico. O provedor síncrono da prévia serve apenas imagens locais. A sincronização assíncrona de imagens e a integração à QuestionScene ficam para as próximas fases.

## Testes

No Test Runner do Unity, execute a suíte EditMode. StructuredContentTests cobre o modelo, a validação e a conversão de questões, inclusive a ida e volta por QuestionDB em memória. ContentRendererTests também entra em Play Mode para exercitar a cena de prévia, redimensionamento, legendas e imagem ausente.
