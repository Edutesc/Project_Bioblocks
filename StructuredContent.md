# Conteúdo estruturado

## Contratos existentes

- Em Dev e Prod, AppContext conecta FirestoreQuestionSource ao serviço de sincronização. FirestoreQuestionRepository lê Questions. QuestionLocalRepository grava a coleção questions do LiteDB com QuestionDB.FromDomain e reconstrói o domínio com ToDomain.
- No Preview de questões, HardcodedQuestionSource fornece o modelo Question. QuestionUIManager seleciona texto ou imagem conforme questionType.
- Os blocos vivem em memória. O adaptador lê os campos existentes sem escrever em Question, QuestionDB, cache ou Firestore. A versão do documento pertence ao novo formato.
- O leitor não conhece a sessão, o usuário nem eventos de resposta. A apresentação em produção continua a cargo de QuestionScene e AnswerScene.

## Antes da integração

Comparar os testes com a versão anterior. Conferir no ambiente de teste a pontuação, o ranking, o avatar, o bônus após cinco acertos, o bônus de mudança de nível e a reabertura offline. Uma prévia de conteúdo não exercita esses fluxos de conta. Qualquer migração de documentos e alteração dos conversores deve ser tratada em etapa separada.
