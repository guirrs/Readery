# Readery — vulnerabilidades exploráveis e testes locais

Este guia trata apenas de situações que uma pessoa mal-intencionada poderia tentar explorar na aplicação: acesso ou alteração indevida de dados, abuso de uploads, falsificação de requisições, tentativas repetidas de login, enumeração de contas e exposição de segredos.

Os problemas listados foram atribuídos à primeira versão do Readery. A versão 1.1 inclui correções para vários deles. A inspeção estática do snapshot da `main`, commit `5f51ea8`, confirmou correções em alguns pontos, mas encontrou outros ainda incompletos. Por isso, este documento separa **reproduzir na v1.0** de **verificar na v1.1**. Só considere um item corrigido depois de executar o teste na cópia da versão correspondente.

A falha de conexão do `AppDbContext` foi corrigida e não aparece aqui: uma falha de configuração, sem impacto de segurança por si só, não é uma vulnerabilidade explorável por um invasor. Erros puramente visuais ou funcionais também foram excluídos, exceto quando afetam uma proteção de segurança.

## Limites de segurança

Execute todos os testes em uma cópia local, com banco descartável e usuários fictícios. Não faça varreduras contra o GitHub, hospedagem ou sistemas de outras pessoas sem autorização explícita.

- Use somente contas, livros e endereços de e-mail de teste que você controla.

- Faça backup do banco antes de executar scripts destrutivos.

- Não teste senhas ou chaves encontradas contra serviços reais. Se forem reais, revogue-as ou troque-as com o responsável.

- Não dispare grandes volumes de requisições nem arquivos gigantes.

- Não publique cookies, tokens antiforgery, senhas, chaves ou dados pessoais nas evidências.

- Em testes de exclusão, use sempre registros descartáveis e confirme o banco antes e depois.

## Preparar as versões de teste

Clone o repositório e consulte tags e commits para identificar a referência exata da v1.0 e da v1.1:

```bash
git clone https://github.com/guirrs/Readery.git
cd Readery
git fetch --all --tags
git tag --list
git log --oneline --decorate --all -30
```

Troque para a tag ou o commit oficial de cada versão. Não adivinhe a referência:

```bash
git switch --detach <tag-ou-commit-da-versao>
```

Use uma cópia/banco separado por versão. O `Database/schema.sql` pode apagar e recriar `ReaderyDb`; rode-o apenas em uma base descartável. Configure `ReaderyMVC/.env` com `CONEXAOPADRAO`, instale o SDK .NET 9 e inicie a aplicação:

```bash
cd ReaderyMVC
dotnet restore
dotnet build
dotnet run
```

Use apenas a URL local indicada pelo terminal, como `http://localhost:5150`. Crie duas contas fictícias, A e B, e livros de teste para os cenários de autorização.

## Usar as ferramentas

### DevTools do navegador

1. Abra a aplicação local e entre com uma conta de teste.

1. Pressione F12 e selecione **Network**.

1. Ative **Preserve log** para manter as requisições após navegações.

1. Execute uma ação normal, como adicionar um livro à estante.

1. Selecione a requisição e examine URL, método, campos enviados e status HTTP.

1. Use **Console** para procurar erros JavaScript que possam impedir uma proteção ou requisição.

1. Não copie cookies ou tokens para relatórios. Eles representam a sessão de teste.

### Burp Suite Community

Use o Burp somente para a aplicação local e para contas próprias.

1. Inicie o Burp e abra **Proxy**.

1. Configure o navegador para usar o proxy local do Burp ou use o navegador embutido do Burp.

1. Abra o Readery em `localhost` e entre com a conta de teste.

1. Faça uma ação normal e localize a requisição em **HTTP history**.

1. Clique com o botão direito e escolha **Send to Repeater**.

1. Em **Repeater**, altere somente o identificador de teste necessário, como `livroid`, e envie a solicitação para `localhost`.

1. Observe status e corpo da resposta. Depois confira no banco se houve alteração indevida.

1. Limpe ou descarte o histórico antes de compartilhar a tela. Não inclua `Cookie` ou tokens em capturas públicas.

Não use Intruder ou automação em grande escala. Os casos deste guia exigem poucos pedidos controlados.

### OWASP ZAP

Comece com análise passiva. Uma varredura ativa pode enviar formulários, alterar dados e acionar exclusões.

1. Inicie a aplicação local e o ZAP.

1. Em **Quick Start**, escolha **Manual Explore** e informe a URL de `localhost`.

1. Navegue manualmente pelas telas e fluxos de teste usando contas fictícias.

1. Consulte **Alerts** e confirme cada alerta na requisição e resposta local.

1. Não rode **Active Scan** contra produção nem contra um serviço de terceiros. Se precisar de varredura ativa, use uma cópia descartável, dados fictícios e exclua endpoints de exclusão ou operações irreversíveis.

O ZAP pode encontrar cabeçalhos ausentes e outros avisos de configuração. Este README considera vulnerabilidade somente quando há um caminho de exploração e impacto demonstrável.

### SQL Server Management Studio ou Azure Data Studio

Use a ferramenta para conferir o efeito real no banco. Conecte-se à instância local e selecione `ReaderyDb`. Em cada teste, compare somente registros fictícios antes e depois da ação.

### .NET CLI

Use o CLI para garantir que está testando uma aplicação que inicia e compila:

```bash
cd ReaderyMVC
dotnet restore
dotnet build
dotnet run
```

A execução e a inspeção manual abaixo não substituem testes automatizados nem testes em uma base SQL Server descartável.

## Testes de vulnerabilidades

### 1. Acesso indevido a livro privado por ID (IDOR)

**Impacto possível:** uma conta autenticada pode adicionar à própria estante um livro privado pertencente a outra conta, se o servidor confiar somente no ID enviado pelo navegador.

**Consequências:** exposição de informações de livros privados e alteração não autorizada das associações da estante. IDs difíceis de adivinhar ou botões ocultos na interface não impedem a exploração, pois o invasor pode modificar a requisição.

**Como se defender:** valide a autorização no servidor em toda requisição, consultando o livro junto com a condição de que seja global ou pertença ao usuário autenticado. Use a identidade da sessão, não um `UsuarioId` recebido do cliente. Aplique a mesma regra em leitura, criação, edição e exclusão, e mantenha testes automatizados com duas contas distintas.

**Preparação:** A cadastra um livro privado. B é outra conta. Anote o ID interno do livro de A.

**Reproduzir na v1.0:**

1. Entre como B e adicione um livro público permitido.

1. No DevTools, abra **Network** e selecione o POST para `Livro/CriarCard`.

1. Envie a requisição para Burp Repeater.

1. Troque `livroid` pelo ID do livro privado de A, mantendo a sessão local de B.

1. Envie uma única requisição.

1. Atualize a estante de B e consulte a tabela `Estante`.

**Vulnerável se:** o servidor retorna sucesso e cria uma estante para B com o livro privado de A.

**Correção esperada na v1.1:** o servidor recusa o ID e não grava associação. Livros globais e livros próprios continuam permitidos.

**Status do código v1.1 revisado:** a consulta filtra por livros globais ou pertencentes ao usuário da sessão. Confirme o resultado em execução.

### 2. Abuso de upload para explorar validação fraca ou consumir recursos

**Impacto possível:** uma pessoa autenticada envia conteúdo disfarçado de imagem ou uma imagem de dimensões extremas para provocar erro, alto consumo de memória ou indisponibilidade.

**Consequências:** falhas no processamento, consumo excessivo de memória/CPU ou armazenamento e indisponibilidade da aplicação. Se arquivos forem servidos de forma insegura, conteúdo enviado também pode representar risco para quem o abre ou visita.

**Como se defender:** não confie apenas na extensão ou no MIME informado pelo navegador. Limite o tamanho do arquivo e as dimensões/pixels antes da decodificação; valide a assinatura e decodifique com biblioteca mantida; re-encode para um formato permitido. Armazene uploads fora de caminhos executáveis, gere nomes no servidor e aplique cotas e limites de frequência. Recuse arquivos inválidos sem persistir o conteúdo.

**Preparação:** crie uma imagem pequena válida. Crie também um arquivo de texto chamado `falso.jpg`. Opcionalmente gere uma imagem local com dimensão acima de 4000 pixels. Não use dados de terceiros.

**Reproduzir na v1.0:**

1. Entre com uma conta de teste e abra o envio de capa ou foto do perfil.

1. Envie primeiro a imagem válida e confirme que o fluxo normal funciona.

1. Envie `falso.jpg` com MIME `image/jpeg` se a ferramenta permitir editar o cabeçalho.

1. Envie uma imagem de teste acima dos limites dimensionais definidos pelo produto.

1. Observe a resposta, o log e se o arquivo foi armazenado.

**Vulnerável se:** o servidor aceita conteúdo que não é imagem real ou tenta decodificar sem validar limites e sofre erro ou consumo anormal de recursos.

**Correção esperada na v1.1:** validar o formato pelo conteúdo, tamanho, dimensões e quantidade de pixels antes de decodificar. Recusar o conteúdo inválido sem gravá-lo.

**Status do código v1.1 revisado:** `ValidadorImagem` aplica esses tipos de verificação e normaliza a imagem para PNG. Faça o teste dinâmico com arquivos pequenos e controlados.

### 3. Falsificação de requisição (CSRF)

**Impacto possível:** se uma ação de alteração aceitar POST sem token antiforgery, uma página externa pode tentar provocar uma ação usando a sessão ativa da vítima.

**Consequências:** enquanto a vítima estiver autenticada, o navegador pode enviar uma ação não desejada em seu nome, como alterar dados ou executar outra operação de escrita disponível. CSRF não revela automaticamente a senha nem permite ler qualquer resposta; o impacto depende das ações vulneráveis.

**Como se defender:** exija e valide token antiforgery em todas as operações que alteram estado, incluindo chamadas AJAX, e mantenha operações de leitura sem efeitos colaterais. Configure cookies de sessão com `SameSite` apropriado e valide `Origin`/`Referer` como defesa adicional, não como substituto do token. Nunca desative a proteção só para fazer o AJAX funcionar: envie o token corretamente no cabeçalho/campo esperado e teste a recusa de requisições sem token.

**Teste negativo com Burp:**

1. Entre em uma conta fictícia e capture uma alteração de perfil própria em Burp.

1. Envie a requisição sem o campo/cabeçalho do token antiforgery.

1. Confirme que a resposta é recusada, normalmente com HTTP 400.

1. Consulte o banco e confirme que o perfil não foi alterado.

**Teste de navegador local:** use somente duas origens locais e um usuário descartável. A página de teste deve submeter um formulário simples para a rota de alteração do Readery, sem token. Não use origem externa nem conta real. O servidor deve recusar o POST e manter os dados iguais.

**Vulnerável se:** a ação aceita a solicitação sem token e altera os dados da conta autenticada.

**Correção esperada na v1.1:** ações POST sem token válido são recusadas. O cliente AJAX também precisa enviar o token para que a operação legítima funcione.

**Status do código v1.1 revisado:** o filtro antiforgery global está configurado. O JavaScript do perfil parece não enviar corretamente o token e contém uma referência a `formData` antes de sua criação. Confirme tanto a recusa do POST sem token quanto o funcionamento do POST legítimo.

### 4. Tentativas repetidas de login (brute force)

**Impacto possível:** sem limitação, um invasor pode tentar muitas combinações de senha contra uma conta.

**Consequências:** descoberta de senha e tomada de conta, com possível acesso a dados pessoais, alteração ou exclusão de conteúdo e uso da conta para abuso. Tentativas intensas também podem degradar o serviço.

**Como se defender:** aplique limitação de tentativas por IP e por conta, atrasos progressivos e monitoramento de padrões, sem depender de um único controle. Considere MFA, senhas fortes e bloqueio de senhas conhecidamente comprometidas. Evite bloqueio permanente fácil de abusar para causar negação de serviço e não revele se o usuário ou a senha estavam incorretos. Armazene senhas com hash adaptativo e salt, nunca em texto puro.

**Teste controlado:**

1. Use uma conta fictícia na aplicação local.

1. Envie tentativas inválidas pelo login, em baixa quantidade.

1. Continue somente até ultrapassar o limite configurado.

1. Registre o status HTTP e a mensagem retornada.

1. Aguarde a janela expirar e confirme que o bloqueio temporário termina.

**Vulnerável se:** não há limite por endereço IP ou a sequência continua sem qualquer atraso ou recusa após ultrapassar o limite.

**Correção esperada na v1.1:** o rate limiter interrompe tentativas repetidas dentro da janela configurada.

**Status do código v1.1 revisado:** há política de 10 requisições por minuto por IP aplicada ao POST de login. Confirme o resultado localmente. Não faça teste de carga.

### 5. Enumeração de contas por mensagens de cadastro ou redefinição

**Impacto possível:** um invasor descobre se um endereço de e-mail está cadastrado ao comparar respostas públicas.

**Consequências:** perda de privacidade sobre quem usa o serviço e criação de listas de alvos para phishing, engenharia social ou tentativas de login direcionadas.

**Como se defender:** para redefinição de senha, responda com mensagem e status equivalentes exista ou não a conta e envie eventual instrução apenas ao endereço informado. Evite diferenças evidentes de tempo de resposta. No cadastro, considere verificação por e-mail e uma resposta que não confirme publicamente a existência da conta; aplique rate limit e monitoramento. Remova fluxos de redefinição que não funcionam, em vez de simular um envio.

**Teste controlado:** use um endereço fictício cadastrado por você e outro endereço fictício inexistente.

1. Envie cada endereço pelo formulário público de cadastro duplicado e registre texto, status e comportamento.

1. Se a rota de redefinição ainda existir, repita com os mesmos endereços fictícios.

1. Compare o conteúdo e o status das respostas. Não teste endereços reais.

**Vulnerável se:** a resposta revela claramente se a conta existe, por exemplo, com mensagens diferentes para os dois endereços.

**Correção esperada:** quando a funcionalidade deve permanecer, respostas públicas devem ser indistinguíveis. Se o produto não oferece redefinição de senha, remova a rota, a tela e os links em vez de exibir uma confirmação de envio inexistente.

**Status do código v1.1 revisado:** o cadastro ainda informa quando o e-mail já está cadastrado. A rota de redefinição e mensagens diferentes para e-mail existente/inexistente também ainda aparecem no snapshot `main` `5f51ea8`. Esse comportamento parece continuar enumerável e precisa de decisão/correção.

### 6. Exposição de credenciais no repositório

**Impacto possível:** se uma senha, token ou chave publicada ainda for válida, alguém pode usar esse segredo para acessar o serviço correspondente.

**Consequências:** acesso não autorizado ao banco, e-mail ou APIs, vazamento ou alteração de dados, envio de mensagens abusivas e custos inesperados. Um segredo removido do arquivo atual ainda pode permanecer acessível no histórico Git; deve ser tratado como comprometido até ser revogado.

**Como se defender:** mantenha segredos em um gerenciador de segredos ou configuração protegida fora do repositório, use placeholders em exemplos e faça varredura automática no código e histórico. Aplique privilégio mínimo e credenciais distintas por ambiente. Se houver exposição, revogue/rotacione imediatamente, investigue o uso e só então limpe o histórico quando apropriado; apagar o texto do commit atual não invalida a credencial.

**Verificação local:**

1. Inspecione arquivos versionados de configuração e exemplos de ambiente sem copiar valores para este documento.

1. Procure connection strings, senhas, chaves e tokens com uma ferramenta local de secret scanning.

1. Revise o histórico relevante com `git log --all -- .env.example appsettings.json`.

1. Peça ao responsável para identificar se cada valor é placeholder ou segredo real.

1. Se for segredo real, revogue-o e faça a rotação no serviço. Não tente autenticar em serviços reais com credenciais encontradas.

**Vulnerável se:** um segredo real, válido e com permissões úteis está publicamente acessível no repositório ou histórico.

**Correção esperada na v1.1:** remover segredos do código e histórico quando possível, usar placeholders em exemplos e rotacionar credenciais já expostas. O `.gitignore` deve impedir que o `.env` local seja adicionado novamente.

**Status do código v1.1 revisado:** `.gitignore` ignora `.env`, mas o exemplo de ambiente ainda contém valores com aparência de senha. A leitura não confirma que sejam credenciais válidas; valide com o responsável e substitua por placeholders.

## Resumo da inspeção estática da v1.1

| Risco explorável | Status observado no código v1.1 revisado |
| --- | --- |
| Adicionar livro privado de outra conta | Filtro de propriedade presente; confirmar por teste local. |
| Upload inválido ou imagem excessiva | Validador reforçado; confirmar resposta e persistência em execução. |
| CSRF em POST/AJAX | Filtro global presente; envio do token no perfil aparenta incompleto. |
| Brute force de login | Limite de 10 tentativas por minuto configurado. |
| Enumeração de contas | Mensagens de cadastro e redefinição ainda parecem revelar existência. |
| Segredos no repositório | `.env` é ignorado; exemplos ainda precisam de revisão. |

A inspeção estática não prova o resultado em execução. Registre, para cada caso, versão, commit, passos, resposta HTTP e estado dos dados fictícios antes e depois.