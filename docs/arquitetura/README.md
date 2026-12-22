# Arquitetura do BioBlocks

Base auditada em `9ecae549` com Unity 6000.3.29f1. As etapas 1 a 3 registram o estado atual, as dependências e a convenção proposta. Os lotes abaixo identificam os caminhos já migrados. Os namespaces de destino continuam como proposta.

### Etapa 4 — primeiro lote concluído

A pasta `Assets/Script/Utils` passou a se chamar `Utilities`, com ChemicalFormatter e RetrySystem. ButtonDisabledOverlay e LoadingProgressUI passaram para `Assets/Script/UI/Components`. ButtonPressEffect passou para `Assets/Script/UI/Animations`. Os cinco scripts não referenciam outros arquivos C# do aplicativo. Os caminhos no inventário refletem essas mudanças. Os GUIDs e namespaces originais foram mantidos.

### Etapa 4 — segundo lote concluído

AlertManager, LoadingSpinnerComponent e a pasta SliderView passaram de `Assets/Scenes/Components` para `Assets/Script/UI/Components`. SlidePanel e DragToCloseSliderPanel formam um par. HalfViewComponent e HalfViewRegistry se referenciam mutuamente. Os quatro scripts de SliderView dependem apenas do próprio conjunto e de bibliotecas externas ao código do aplicativo. HalfViewComponent ainda localiza a barra inferior na hierarquia em execução. Verificar abertura, arraste, fechamento e restauração da interação com a barra em Play Mode, além de alertas e carregamento.

### Etapa 4 — terceiro lote concluído

De `Core/Helpers`, os utilitários TaskExtensions, MainThreadDispatcher e ConnectivityMonitor passaram para `Utilities`. O componente de mensagens de login e cadastro passou para `UI/Components/FeedBackManager.cs`. Preservamos a grafia original do arquivo e da classe `FeedbackManager`. Os quatro scripts mantêm seus GUIDs e permanecem no namespace global. Em Play Mode, verificar mensagens de autenticação, eventos de reconexão e execução de tarefas na thread principal.

### Etapa 4 — quarto lote concluído

A pasta `Assets/Script/Features/Questions/UI` reúne AnswerPanelImage, FeedbackUIElements, QuestionHintGraphic, QuestionScrollView e QuestionTransitionManager. Nesse lote, a única referência interna é de QuestionScrollView para QuestionHintGraphic. Os scripts mantêm seus GUIDs e o namespace global. Em Play Mode, conferir a rolagem de enunciados longos, a dica, o painel de alternativas, o feedback e a transição para a próxima questão.

### Etapa 4 — quinto lote concluído

Em `Assets/Script/Features/UserFeedback`, Models contém FeedbackQuestion, Interfaces reúne os dois contratos, Services contém UserFeedbackQuestionsDatabase e UI reúne os controles de texto, nota e escolha. UserFeedbackManager e UserFeedbackProgressIndicator permanecem na cena. Em Play Mode, conferir a exibição dos três tipos de pergunta, a validação dos campos obrigatórios e o indicador de progresso.

### Etapa 4 — sexto lote concluído

RankingRowUI e WeekResetCountdown passaram para Ranking/UI, BonusUIElements para Bonus/UI e DeleteAccountPanel para Player/UI. A coluna Features inclui todas as funcionalidades sob `Assets/Script/Features`. Os controladores permanecem nas cenas originais. Em Play Mode, conferir as linhas e os avatares do ranking, o contador semanal, a apresentação dos bônus e a abertura e o cancelamento do painel de exclusão de conta.

### Etapa 4 — sétimo lote concluído

Em `Assets/Script/Features/Avatars`, Models reúne AvatarDefinition e AvatarCatalog, Interfaces contém IAvatarSelectionService e UI contém AvatarCellController. Naquele lote, AvatarSelectionService permaneceu em Core/Avatars e AvatarCatalogPanelController em Scenes/Components/AvatarCatalog. Os recursos continuam em Assets/Resources/Avatars. Em Play Mode, conferir a seleção no catálogo, a atualização do cabeçalho e a persistência da escolha após reiniciar.

### Etapa 4 — oitavo lote concluído

Em `Assets/Script/Features`, Bonus/Models reúne BonusInfo e BonusType. Player/Interfaces contém IPlayerLevelService e Player/Settings contém PlayerLevelConfig. Naquele lote, PlayerLevelService permaneceu em Core/Player. Os quatro arquivos mantêm o namespace global e os campos originais. Em Play Mode, conferir a sequência de cinco acertos, a mudança de nível e a manutenção dos pontos ao reabrir o app.

### Etapa 4 — nono lote concluído

Em `Assets/Script/Features/Questions`, Models reúne AnsweredQuestionList.cs, QuestionHint.cs e QuestionStats.cs. Settings contém QuestionLevelConfig.cs, que define os temas dos níveis de perguntas. O ativo QuestionLevelConfig.asset permanece na pasta da cena. Naquele lote, o modelo Question e as chaves de armazenamento permaneceram em Core/Models. Em Play Mode, conferir dicas, histórico de respostas e temas das alternativas em níveis diferentes.

### Etapa 4 — décimo lote concluído

Em `Assets/Script/Infrastructure/ImageCache`, ImageCacheManifest, IImageCacheService e ImageCacheServiceStub ficam junto à pasta Repositories, que reúne IImageLocalRepository e ImageLocalRepository. Naquele lote, ImageCacheService e ImageSyncService permaneceram em LiteDB/Services/Images. A migração preserva o formato do manifesto e os caminhos do cache em disco. Em Play Mode, verificar a exibição de imagens com cache vazio e a reutilização dos arquivos após reiniciar sem conexão.

### Etapa 4 — décimo primeiro lote concluído

As pastas BonusRepository, NicknameRepository e StorageRepository passaram juntas com suas interfaces para `Assets/Script/Infrastructure/Firebase`. A matriz agrupa esses arquivos e o cache de imagens em Infrastructure. Naquele lote, Firebase representava os scripts que permaneciam em `Assets/Script/Firebase`. FirebaseStorageImageRepository continua vinculado à cena Initialization. Em ambiente de desenvolvimento, conferir a leitura dos bônus, a consulta de disponibilidade de apelido e o carregamento de uma imagem sem cache.

### Etapa 4 — décimo segundo lote concluído

Em `Assets/Script/Infrastructure/Firebase`, AppCheck contém FileBackedDebugAppCheckProvider, restrito ao Editor por UNITY_EDITOR. Exceptions contém ReauthenticationRequiredException. AdminRepository reúne FirestoreAdminRepository e IFirestoreAdminRepository. Os demais repositórios de Firestore permanecem nos locais anteriores. Em ambiente de desenvolvimento, conferir a inicialização do App Check no Editor e o fluxo de reautenticação.

### Etapa 4 — décimo terceiro lote concluído

Em `Assets/Script/Features/Authentication`, Interfaces reúne IAuthGate e IAuthRepository. Services contém LocalSessionState. Naquele lote, FirebaseAuthGate e AuthenticationRepository permaneceram em `Assets/Script/Firebase/Authentication`. A chave de sessão continua sendo `LocalSessionActive`. Em Play Mode, validar a reabertura offline com sessão ativa e confirmar que, após sair da conta, reiniciar offline não restaura a sessão.

### Etapa 4 — décimo quarto lote concluído

A pasta Models passou de `Assets/Script/LiteDB` para `Assets/Script/Infrastructure/LiteDB` com CachedImageDB, QuestionDB, RankingDB e UserDataDB. A coluna Infrastructure inclui esses modelos. As coleções, os campos e as conversões permanecem iguais. Em Play Mode, abrir uma sessão com cache existente sem conexão, conferir perfil, ranking, perguntas e imagens e verificar a sincronização ao reconectar.

### Etapa 4 — décimo quinto lote concluído

RankingRepository e UserRepository passaram para `Assets/Script/Infrastructure/Firebase` com as interfaces e o mapeador FirestoreUserDataMapper. Naquele lote, os modelos Ranking e UserData permaneceram em Core/Models. Em Play Mode, conferir o carregamento do perfil e os pontos do ranking semanal após reconectar.

### Etapa 4 — décimo sexto lote concluído

A pasta QuestionRepository passou para `Assets/Script/Infrastructure/Firebase` com os repositórios de perguntas e estatísticas e suas interfaces. A cena Initialization mantém a referência a FirestoreQuestionRepository. Em Play Mode, verificar o carregamento de perguntas e estatísticas em Dev e a reabertura com cache local sem conexão. O modo de prévia usa uma fonte diferente.

### Etapa 4 — décimo sétimo lote concluído

A pasta `Assets/Script/Infrastructure/LiteDB/Repositories` reúne Questions, Ranking e Users com as interfaces e implementações locais. Naquele lote, ILiteDBManager e LiteDBManager permaneceram em `Assets/Script/LiteDB`. A cena Initialization mantém as referências a QuestionLocalRepository e UserDataLocalRepository. Em Play Mode, verificar a leitura de perguntas, ranking e perfil com cache existente sem conexão e a atualização após reconectar.

### Etapa 4 — décimo oitavo lote concluído

A pasta `Assets/Script/Infrastructure/Synchronization/Interfaces` reúne IImageSyncService, IQuestionSyncService, IRankingSyncService e IUserDataSyncService. Naquele lote, as implementações permaneceram em `Assets/Script/LiteDB/Services`. Em Play Mode, conferir o carregamento de dados e imagens em cache sem conexão e a atualização de perguntas, perfil e ranking após reconectar.

### Etapa 4 — décimo nono lote concluído

A pasta `Assets/Script/Features/Questions/Services` reúne QuestionFilterService, QuestionSessionSelector, QuestionSetManager e LevelCalculator. A antiga pasta QuestionMock foi movida e renomeada para Services. LevelCalculator calcula estatísticas por dificuldade das perguntas. A progressão do jogador continua em PlayerLevelService. Em Play Mode, conferir a seleção do banco, a distribuição das dificuldades e as estatísticas de questões respondidas.

### Etapa 4 — vigésimo lote concluído

A pasta `Assets/Script/Features/Questions/Interfaces` reúne IAnsweredQuestionsManager, IQuestionDatabase, IQuestionSource e IStatisticsProvider. As implementações permanecem nas pastas originais. O gerenciador simulado agora referencia o contrato fora da cena. Em Play Mode, conferir a origem das perguntas na prévia e em Dev, o histórico de respostas e o total de questões usado na progressão.

### Etapa 4 — vigésimo primeiro lote concluído

A pasta `Assets/Script/Features/Questions/Databases` reúne os dez bancos de perguntas definidos em C#. Naquele lote, HardcodedQuestionSource permaneceu em Core/Questions e usou os mesmos tipos no modo de prévia. Em Play Mode, conferir a seleção dos bancos e o carregamento de perguntas com texto e imagem na prévia.

### Etapa 4 — vigésimo segundo lote concluído

Em `Assets/Script/Features/Questions`, Models recebe QuestionSet, Services recebe QuestionBankStatistics e QuestionStorageKeys, e Mocks recebe FakeAnsweredQuestionsManager. Os arquivos preservam seus tipos, namespaces e GUIDs. Em Play Mode, conferir a seleção de bancos, estatísticas por dificuldade, chaves de imagens e histórico de respostas no modo de prévia.

### Etapa 4 — vigésimo terceiro lote concluído

FirestoreQuestionSource passou para Features/Questions/Adapters. FirebaseAuthGate passou para Infrastructure/Firebase/Authentication, BonusFirestore para Infrastructure/Firebase/BonusRepository e ImageCacheService para Infrastructure/ImageCache. Os quatro scripts mantêm seus GUIDs e nomes de tipos. Em Play Mode, conferir a autenticação, o carregamento de perguntas em Dev, a recuperação de imagens em cache e a concessão de bônus.

### Etapa 4 — vigésimo quarto lote concluído

CircularProgressIndicator passou para Features/Questions/UI e ProgressBarManager para Features/Player/UI. A pasta ReAuthentication passou para Features/Authentication/UI com ReAuthenticationUI. UserFeedbackProgressIndicator passou para Features/UserFeedback/UI. Os quatro scripts e a pasta de reautenticação mantêm os GUIDs originais. Em Play Mode, conferir as porcentagens de perguntas respondidas, a barra de nível, a reautenticação e a barra de progresso da avaliação.

### Etapa 4 — vigésimo quinto lote concluído

Ranking passou para Features/Ranking/Models, IUserRealtimeListenerService para Features/Player/Interfaces, UserAvatarSyncHelper para Features/Avatars/Services e UserBonusManager para Infrastructure/Firebase/BonusRepository. Os campos do ranking, a coleção UserBonus e os contratos de atualização permanecem iguais. UserAvatarSyncHelper e UserBonusManager ainda referenciam scripts de cenas. Em Play Mode, conferir pontuação semanal, atualização de avatar, sincronização em tempo real e concessão de bônus.

### Etapa 4 — vigésimo sexto lote concluído

BarsManager e NavigationBottomBarManager passaram para `Assets/Script/UI/Components/Navigation`. PathwayButton passou para `Assets/Script/Features/Pathway/UI`. A classe base das barras continua compartilhada com TopBarManager. O prefab PersistentBottomBar e a cena PathwayScene preservam suas referências. Em Play Mode, conferir navegação entre cenas, visibilidade das barras e seleção da trilha de estudo.

### Etapa 4 — vigésimo sétimo lote concluído

Question passou para Features/Questions/Models. UserData passou para Features/Player/Models e UserDataStore para Features/Player/Services. O GUID da antiga pasta Core/Models acompanha a pasta Player/Models. Todos os tipos, campos, chaves e eventos foram preservados. Em Play Mode, conferir carregamento de perguntas, perfil, pontuação, nível e recuperação da sessão offline.

### Etapa 4 — vigésimo oitavo lote concluído

AnswerButtonThemeManager e QuestionBackgroundThemeManager passaram para Features/Questions/UI. QuestionCounterManager passou para Features/Questions/Services e QuestionSession para Features/Questions/Models. Os quatro scripts preservam seus GUIDs e conteúdos, inclusive as referências das cenas existentes. Em Play Mode, conferir temas das perguntas e alternativas, contagem e avanço da sessão.

### Etapa 4 — vigésimo nono lote concluído

QuestionBonusUIFeedback, QuestionBottomUIManager, QuestionCanvasGroupManager e QuestionTimerManager passaram para Features/Questions/UI. Os quatro componentes possuem referências diretas na QuestionScene. Seus GUIDs e os eventos, campos e temporizações permanecem iguais. Em Play Mode, conferir a contagem de tempo, o feedback de bônus, a visibilidade dos grupos e a navegação entre perguntas.

### Etapa 4 — trigésimo lote concluído

AnswerModalManager e QuestionHintButtonManager passaram para Features/Questions/UI. QuestionContentAdapter passou para Features/Questions/Adapters. Os dois componentes mantêm os vínculos das cenas e o adaptador conserva o namespace QuestionSystem. Em Play Mode, conferir a abertura e o arraste do modal de respostas, a persistência da seleção, o botão de dicas e a adaptação de enunciados de texto e imagem.

### Etapa 4 — trigésimo primeiro lote concluído

ILiteDBManager e LiteDBManager passaram para Infrastructure/LiteDB. FirestoreQuestionDatabase passou para Features/Questions/Adapters. O nome app_cache.db, as coleções e os contratos permanecem iguais. As cenas Initialization e QuestionScene mantêm as referências aos componentes. Em Play Mode, conferir a abertura do banco local e o carregamento de perguntas com cache existente e sem conexão.

### Etapa 4 — trigésimo segundo lote concluído

A pasta Services passou de Assets/Script/LiteDB para Assets/Script/Infrastructure/Synchronization. ImageSyncService, QuestionSyncService, RankingSyncService e UserDataSyncService mantêm seus GUIDs e as referências na cena Initialization. A antiga pasta LiteDB ficou vazia e seu metadado de pasta foi removido após verificar que o GUID não era referenciado. Em Play Mode, conferir o funcionamento offline com cache e a atualização de imagens, perguntas, ranking e usuários após reconectar.

### Etapa 4 — trigésimo terceiro lote concluído

AvatarSelectionService passou para Features/Avatars/Services e AvatarCatalogPanelController para Features/Avatars/UI. A cena Initialization mantém os vínculos dos dois componentes. As pastas antigas Core/Avatars e Scenes/Components/AvatarCatalog ficaram vazias e seus metadados de pasta sem referências foram removidos. Os recursos, identificadores e operações de persistência dos avatares permanecem iguais. Em Play Mode, conferir abertura do catálogo, escolha, atualização do cabeçalho e recuperação da seleção após reiniciar.

### Etapa 4 — trigésimo quarto lote concluído

TopBarManager passou para UI/Components/Navigation, junto das demais barras. QuestionUIManager passou para Features/Questions/UI e QuestionSceneBonusManager para Infrastructure/Firebase/BonusRepository. Todos os GUIDs, campos e regras de apresentação, navegação e bônus permanecem iguais. Em Play Mode, conferir a navegação superior, exibição de perguntas com texto e imagem e ativação dos bônus.

### Etapa 4 — trigésimo quinto lote concluído

IFirestoreRepository e UserRealtimeListenerService passaram para Infrastructure/Firebase/Firestore. Naquele lote, FirestoreRepository permaneceu na pasta anterior. Os contratos, os caminhos de documentos e os callbacks de pontuação e questões respondidas permanecem iguais. Em Play Mode, conferir atualização do perfil, pontuação e histórico após reconectar, assim como cancelamento dos listeners ao sair da conta.

### Etapa 4 — trigésimo sexto lote concluído

QuestionAnswerManager e QuestionBonusManager passaram para Features/Questions/UI. As referências da AnswerScene e da QuestionScene, os campos serializados, a sequência de cinco acertos e a duração do bônus permanecem iguais. Em Play Mode, conferir alternativas de texto e imagem, o bloqueio após escolher uma resposta e a ativação do bônus após cinco acertos consecutivos.

### Etapa 4 — trigésimo sétimo lote concluído

DatabaseStatisticsManager passou para Features/Questions/Services e PlayerLevelService para Features/Player/Services. Ambos preservam os GUIDs e os cálculos de total de questões, nível e bônus. As pastas vazias QuestionSystem e Core/Player foram removidas com seus metadados de pasta sem referências. Em Play Mode, conferir o denominador de estatísticas, a progressão de nível e a concessão de bônus após atingir o próximo nível.

### Etapa 4 — trigésimo oitavo lote concluído

HardcodedQuestionSource passou para Features/Questions/Adapters, junto das outras fontes de perguntas. DatabaseExporter passou para Features/Questions/Services. As pastas antigas Core/Questions e Databases ficaram vazias e seus metadados de pasta sem referências foram removidos. Os tipos de bancos, formatos de exportação e comportamento da prévia permanecem iguais. Em Play Mode, conferir a seleção de bancos no modo de prévia. A matriz de dependências foi regenerada a partir do CSV para eliminar uma duplicação de linhas.

### Etapa 4 — trigésimo nono lote concluído

QuestionLoadManager e AnsweredQuestionsManager passaram para Features/Questions/Services. As referências das cenas Initialization, PathwayScene e QuestionScene permanecem iguais, assim como a seleção de perguntas, registro de acertos e operações de cache e sincronização. A antiga pasta AnsweredQuestions ficou vazia e seu metadado de pasta sem referências foi removido. Em Play Mode, conferir o carregamento de questões em modo de prévia, o histórico de respostas offline e as contagens após reconectar.

### Etapa 4 — quadragésimo lote concluído

AuthenticationRepository e FirestoreRepository passaram, respectivamente, para Infrastructure/Firebase/Authentication e Infrastructure/Firebase/Firestore. A antiga árvore Assets/Script/Firebase ficou vazia e seus metadados de pasta sem referências foram removidos. Os tipos, contratos, chaves e operações no Firebase permanecem iguais. Em Play Mode, conferir autenticação, recuperação da sessão, pontuação e sincronização em ambiente de desenvolvimento.

### Recuperação do cache do Unity após o lote 40

O Editor apresentou `CS2001` para caminhos anteriores de AuthenticationRepository e FirestoreRepository, além de erros `ExtensionOfNativeClass` durante o carregamento de cenas. A comparação com o estado anterior à reorganização confirmou que os GUIDs e os metadados de todos os scripts foram preservados e que as cenas, prefabs e ativos versionados estavam intactos.

A atualização simples de ativos não corrigiu o cache. Com o Editor fechado, os diretórios gerados `Library/Bee` e `Library/ScriptAssemblies` foram movidos para uma cópia temporária. O Unity 6000.3.29f1 recompilou o projeto e executou a suíte EditMode, com 414 testes aprovados, nenhum reprovado e um ignorado. Ao reabrir o Editor, Initialization completou a configuração dos serviços e navegou para PathwayScene em Dev, com zero erros no Console.

Antes de continuar a reorganização, recompilar no Unity e verificar a inicialização em Play Mode. Se os caminhos antigos persistirem após Refresh, fechar o Editor e reconstruir apenas os caches de compilação indicados acima. Manter Assets, ProjectSettings e os dados locais do jogador intactos. A validação de builds de dispositivos ainda requer uma execução específica por plataforma.

## 1. Auditoria

A organização atual mistura infraestrutura, funcionalidades e cenas. Para localizar uma regra, comece pelo fluxo abaixo e consulte o [inventário por arquivo](dependencias.csv) antes de mover o script.

| Área atual | Arquivos C# | Responsabilidade observada |
|---|---:|---|
| Assets/Script/Core | 8 | Composição, navegação, configuração, modelos, jogador, avatares e fontes de perguntas |
| Assets/Script/Content | 9 | Documentos, blocos, validação, apresentação e estilo |
| Assets/Script/Features/Authentication | 4 | Contratos, sessão local e interface de reautenticação |
| Assets/Script/Infrastructure/Firebase | 27 | Autenticação, App Check, exceções e repositórios de administração, bônus, apelidos, imagens, ranking, usuários, perguntas e estatísticas |
| Assets/Script/Infrastructure/ImageCache | 6 | Serviço de cache, manifesto, contrato, implementação de teste e repositório local de imagens |
| Assets/Script/Infrastructure/LiteDB/Models | 4 | Registros locais de imagens, perguntas, ranking e usuários |
| Assets/Script/Infrastructure/LiteDB/Repositories | 6 | Contratos e repositórios locais de perguntas, ranking e usuários |
| Assets/Script/Infrastructure/Synchronization/Interfaces | 4 | Contratos de sincronização de imagens, perguntas, ranking e usuários |
| Assets/Script/Infrastructure/LiteDB | 2 | Gerenciador e contrato do banco local |
| Assets/Script/Infrastructure/Synchronization/Services | 4 | Implementações de sincronização de imagens, perguntas, ranking e usuários |
| Assets/Script/UI e Utilities | 19 | Navegação, painéis, alertas, efeitos, carregamento, formatação química e tentativas |
| Assets/Script/Features/Questions | 54 | Adaptadores, bancos em código, interfaces, modelos, serviços, simuladores, temas e apresentação de perguntas e respostas |
| Assets/Script/Features/UserFeedback | 8 | Modelo, contratos, banco de perguntas e controles de avaliação |
| Assets/Script/Features/Ranking | 3 | Modelo, linha do ranking e contagem regressiva semanal |
| Assets/Script/Features/Bonus | 3 | Modelos e elementos visuais de bônus |
| Assets/Script/Features/Player | 8 | Modelo, estado compartilhado, contratos de nível e atualização em tempo real, configuração, progresso e painel de exclusão de conta |
| Assets/Script/Features/Avatars | 7 | Catálogo, definição, contrato e serviço de seleção, sincronização e interface de avatar |
| Assets/Script/Features/Pathway/UI | 1 | Botão de seleção da trilha |
| Assets/Scenes | 15 | Controladores, componentes comuns, contratos e regras de negócio |
| Assets/Editor | 50 | Ferramentas e testes, incluindo auxiliares |

Dos 242 arquivos, 226 usam o namespace global, nove usam `BioBlocks.Content` e sete usam `QuestionSystem`. Este último aparece em várias pastas, incluindo `Features/Questions/Models/Question.cs` e o adaptador em Features/Questions/Adapters. As duas cenas de perguntas usam subpastas chamadas `Scripts` para seus coordenadores.

### Fluxos que precisam permanecer estáveis

- **Inicialização.** [AppContext](../../Assets/Script/Core/AppContext.cs) localiza componentes com GetComponent, constrói repositórios, injeta dependências e expõe serviços estáticos. Remover um componente do objeto pode interromper a inicialização mesmo com o projeto compilando.
- **Perguntas.** Em Dev e Prod, FirestoreQuestionSource usa QuestionSyncService, que coordena FirestoreQuestionRepository, QuestionLocalRepository e sincronização de imagens. **Há perguntas no LiteDB.** [QuestionDB](../../Assets/Script/Infrastructure/LiteDB/Models/QuestionDB.cs) faz a conversão com Question via FromDomain e ToDomain. QuestionPreviewMode usa HardcodedQuestionSource e FakeAnsweredQuestionsManager. Testar apenas a prévia deixa o armazenamento real sem cobertura.
- **Blocos.** [QuestionContentAdapter](../../Assets/Script/Features/Questions/Adapters/QuestionContentAdapter.cs) faz a ponte em memória. QuestionUIManager apresenta o conteúdo estruturado válido na ScrollView e mantém os containers originais para questões legadas. ContentPreviewController exercita a renderização em separado. A imagem com o enunciado incorporado continua sendo um único recurso até haver texto e ilustração separados. Ver [conteúdo estruturado](../../StructuredContent.md).
- **Interação.** QuestionManager coordena sessão, tempo e seleção. AnswerModalManager controla a cena aditiva. Verificar arraste antes da escolha com tempo correndo, bloqueio após a escolha, reabertura com a seleção preservada e feedback persistente. Confirmar que avançar limpa o estado e que rever uma resposta não pontua duas vezes.
- **Progressão.** QuestionManager registra a sequência em QuestionBonusManager, cujo limiar padrão é cinco acertos. QuestionScoreManager chama PlayerLevelService.CheckAndHandleLevelUp, que consulta PlayerLevelConfig e concede bônus de nível. Há também bônus por conclusão de lista. Validar cada gatilho isolado e a coincidência de sequência e mudança de nível.
- **Perfil e ranking.** UserDataStore concentra estado compartilhado. UserAvatarSyncHelper conhece UserHeaderManager. RankingManager obtém RankingSyncService via AppContext e lê o cache local. Verificar avatar após reiniciar, pontos semanais, ranking offline e atualização após reconectar.

## 2. Dependências atuais

Cada célula conta pares distintos de arquivos de origem e destino. A linha usa a coluna. A diagonal conta referências entre arquivos da mesma área. As áreas sem entradas foram omitidas das colunas.

| Origem | Core | Infrastructure | Scenes | Content | Features | UI | Utilities | Editor |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Core | 11 | 39 | 0 | 0 | 18 | 0 | 2 | 0 |
| Infrastructure | 3 | 67 | 0 | 5 | 57 | 0 | 2 | 0 |
| Scenes | 28 | 25 | 4 | 2 | 100 | 13 | 3 | 0 |
| Content | 0 | 0 | 0 | 22 | 0 | 0 | 2 | 0 |
| Features | 16 | 14 | 6 | 12 | 153 | 7 | 4 | 0 |
| UI | 6 | 1 | 0 | 0 | 6 | 7 | 0 | 0 |
| Utilities | 0 | 0 | 0 | 0 | 0 | 0 | 0 | 0 |
| Editor | 15 | 34 | 9 | 14 | 112 | 1 | 3 | 43 |

### Prioridades antes de separar assemblies

1. **Core e cenas.** AppContext usa AnsweredQuestionsManager e IAnsweredQuestionsManager. FakeAnsweredQuestionsManager usa a mesma interface. UserAvatarSyncHelper acessa o cabeçalho. O contrato já está em Features/Questions. AppContext referencia a implementação agora em Features/Questions/Services. Fazer a UI observar a alteração de avatar reduziria o acoplamento com o cabeçalho. Manter a montagem dos componentes em um único ponto.
2. **Persistência.** AuthenticationRepository conhece IUserDataLocalRepository. Serviços em LiteDB também usam Firebase. Separar contratos de negócio e coordenação de sincronização antes de criar assemblies por tecnologia. Os ciclos da matriz são entre pastas, sem implicar ciclos entre cada par de classes.
3. **Modelos compartilhados.** Entre arquivos de execução, 43 referenciam Question.cs, 33 referenciam UserData.cs e 27 referenciam AppContext.cs. Migrar esses tipos em mudanças pequenas, preservando nomes de campos, chaves, coleções, IDs e conversões.
4. **Build iOS.** [A lista global](../../ProjectSettings/EditorBuildSettings.asset) habilita QuestionHintScene. [O perfil iOS](../../Assets/Settings/Build%20Profiles/iOS%20Profile.asset) usa `m_OverrideGlobalSceneList: 1` e omite essa cena, referenciada pelo campo hintSceneName de QuestionScene. Há risco de falha ao abrir a dica com esse perfil. Confirmar em build antes de corrigir em tarefa separada.
5. **Editor.** QuestionSceneIntegrationTests e ContentRendererTests usam caminhos literais. Há dois tipos FakeAnsweredQuestionsManager em assemblies distintos, um em Features/Questions/Mocks e outro em QuestionScoreManagerTests. Manter essa separação ao introduzir namespaces.

### Como consultar e atualizar o inventário

O [CSV](dependencias.csv) usa caminhos relativos à raiz e separa listas com `|`. Filtre a primeira coluna para encontrar as saídas de um arquivo. Busque o caminho completo na terceira coluna para localizar consumidores. A última coluna mostra ativos que apontam diretamente ao script. Uma célula vazia não prova que o script está sem uso.

A análise atualizada após a integração do ContentRenderer encontrou 866 pares de arquivos e 115 pares script–ativo. Para repetir a medição na mesma configuração do Editor, use os seguintes critérios.

1. Ler os arquivos, símbolos de compilação e referências dos arquivos de resposta de Assembly-CSharp e Assembly-CSharp-Editor em `Library/Bee/artifacts`. Criar compilações Roslyn separadas com a primeira referenciada pela segunda. Conferir o conjunto com os arquivos C# versionados em Assets, excluindo os oito do plugin NativeGallery.
2. Para cada SimpleNameSyntax resolvido por GetSymbolInfo, obter o tipo nomeado ou o tipo que declara o membro e os arquivos de declaração da definição original. Deduplicar por origem e destino, removendo autorreferências. Agrupar pelo diretório abaixo de Script ou por Scenes e Editor.
3. Cruzar o GUID do .meta de cada script com m_Script em 14 cenas, 30 prefabs e 17 arquivos .asset versionados em Assets. Deduplicar por script e caminho. Conferir também os perfis de build.

A análise estática não cobre todas as chamadas implícitas, reflexão, eventos configurados no Inspector, referências indiretas via prefab, nomes de cena em strings ou outros símbolos de plataforma. As contagens medem vínculos, não frequência de execução.

## 3. Estrutura e namespaces propostos

Manter `Assets/Script` e organizar por funcionalidade. O modelo pertence ao módulo responsável por suas regras. Compartilhar um tipo entre telas não exige movê-lo para Core. Manter Content como módulo reutilizável por perguntas e pelo futuro livro.

| Destino sob Assets/Script | Namespace proposto | Exemplos e origem |
|---|---|---|
| Core/Application | BioBlocks.Core.Application | AppContext e composição dos serviços |
| Core/Navigation, Settings, Interfaces, Models | BioBlocks.Core seguido da subpasta | Navegação, ambiente e contratos ou tipos transversais |
| Content/Models, Rendering, Styling, Validation, Services | BioBlocks.Content | ContentBlock, ContentDocument, ContentRenderer e validação. Preservar o namespace existente |
| Features/Questions | BioBlocks.Features.Questions | Question, QuestionHint, QuestionSet, bancos, seleção, sessão, tempo e QuestionContentAdapter |
| Features/Authentication | BioBlocks.Features.Authentication | Contratos de autenticação e estado da sessão |
| Features/Player | BioBlocks.Features.Player | UserData, UserDataStore, PlayerLevelConfig e PlayerLevelService |
| Features/Avatars | BioBlocks.Features.Avatars | Catálogo, definição e seleção de avatar |
| Features/Ranking | BioBlocks.Features.Ranking | Ranking, contratos e apresentação semanal |
| Features/Bonus | BioBlocks.Features.Bonus | BonusInfo, BonusType e concessão compartilhada. A sequência de respostas pertence a Questions |
| Features/Pathway, UserFeedback | BioBlocks.Features.Pathway e BioBlocks.Features.UserFeedback | Trilha e formulários de avaliação |
| Features/DigitalBook | BioBlocks.Features.DigitalBook | Futuro índice, capítulos e adaptadores para Content |
| Infrastructure/Firebase, LiteDB, ImageCache, Synchronization | BioBlocks.Infrastructure seguido da subpasta | Repositórios concretos, QuestionDB, cache e sincronização |
| UI/Components, Animations, Themes | BioBlocks.UI seguido da subpasta | Controles reutilizáveis de Scenes/Components e Script/UI |
| Utilities | BioBlocks.Utilities | ChemicalFormatter, RetrySystem, TaskExtensions, MainThreadDispatcher e ConnectivityMonitor |

Em cada funcionalidade, adicionar `Models`, `Services`, `Adapters`, `Interfaces` e `UI` ao caminho e ao namespace conforme a necessidade. Exemplo de destino para o adaptador de perguntas em `Assets/Script/Features/Questions/Adapters/QuestionContentAdapter.cs` com namespace `BioBlocks.Features.Questions.Adapters`. Usar PascalCase e nomes de arquivo iguais aos tipos principais. Evitar pastas vazias. Ao importar System, desambiguar AppContext com alias explícito se necessário.

Manter cenas e seus coordenadores em `Assets/Scenes`. Usar, por exemplo, `BioBlocks.Scenes.Question.QuestionScene` e `BioBlocks.Scenes.Question.AnswerScene`. Manter ferramentas e testes em `Assets/Editor` e `Assets/Editor/Tests` com raízes `BioBlocks.Editor` e `BioBlocks.Editor.Tests`. Preservar caminhos de prefabs, Resources, imagens e plugins.

### Direção pretendida

- Cenas coordenam serviços das funcionalidades e componentes de UI. A UI compartilhada recebe dados e comunica ações.
- Questions e DigitalBook convertem seus próprios modelos em ContentDocument. Content recebe imagens por contrato e pode usar Utilities. Hoje TextBlockView e ImageBlockView usam ChemicalFormatter.
- Funcionalidades definem contratos de persistência. Infrastructure implementa esses contratos e traduz registros locais e remotos. Core/Application é o ponto de composição autorizado a conhecer implementações concretas.
- Validar a direção das dependências antes de introduzir arquivos .asmdef. Pastas e namespaces por si só não impõem isolamento.

### Sequência segura para as próximas etapas

1. Registrar uma linha de base dos testes EditMode e dos fluxos acima. Começar por utilitários e componentes com poucos consumidores. Manter Content estável.
2. Separar movimentos físicos e mudanças de namespace em commits distintos. Mover cada arquivo pelo Unity ou junto com seu .meta, preservando o GUID. Conferir caminhos literais, referências por reflexão e tipos serializados por nome.
3. Extrair contratos e adaptadores de Questions, depois revisar jogador, avatares, ranking e bônus. Isolar persistência e composição por último. Evitar mudanças de esquema na mesma etapa.
4. A cada lote, recompilar, executar EditMode, abrir cenas e prefabs afetados, verificar scripts ausentes e testar os fluxos relevantes em Play Mode. Conferir cache frio, cache existente, reconexão e perfis de build. Em caso de regressão, reverter o lote antes de avançar.
