# Readery

O **Readery** é uma aplicação web de estante virtual. Cada pessoa pode organizar seus livros, acompanhar o andamento das leituras e guardar avaliações e comentários pessoais.

O projeto está implementado como uma aplicação ASP.NET Core MVC com páginas Razor e banco de dados SQL Server.

## Funcionalidades

- Cadastro de conta com validação básica de e-mail e senha.

- Login e encerramento de sessão.

- Catálogo com livros globais e livros cadastrados por usuários.

- Busca de livros pelo título.

- Inclusão de livros na estante pessoal.

- Registro de estado de leitura, página atual, nota e comentário.

- Remoção de um livro da própria estante.

- Cadastro manual de livros com autor, gênero, sinopse e capa.

- Edição da capa de livros cadastrados pelo próprio usuário.

- Consulta e edição de nome, gênero, descrição e foto do perfil.

- Validação de uploads de capa e foto. São aceitos arquivos PNG e JPEG identificados pelo conteúdo.

- Envio de e-mail de boas-vindas após o cadastro, quando o SMTP está configurado.

O catálogo separa livros globais dos livros particulares: um livro com `UsuarioId` nulo fica disponível a todas as contas; um livro associado a um usuário pertence ao catálogo daquela conta.

## Tecnologias

| Componente | Tecnologia |
| --- | --- |
| Aplicação web | ASP.NET Core MVC, C# e Razor |
| Framework alvo | .NET 9 |
| Persistência | Entity Framework Core 8 e SQL Server |
| Interface | HTML, CSS e JavaScript |
| Processamento de imagens | SixLabors ImageSharp |
| Configuração local | Variáveis de ambiente e DotNetEnv |
| E-mail de cadastro | SMTP do Gmail |

## Estrutura do repositório

```
.
├── Database/
│   ├── schema.sql       # Cria o banco ReaderyDb e suas tabelas
│   └── insert.sql       # Insere dados iniciais de demonstração
└── ReaderyMVC/
    ├── Controllers/     # Ações MVC e regras dos fluxos da aplicação
    ├── Data/            # AppDbContext e mapeamento do Entity Framework
    ├── Models/          # Entidades e view models
    ├── Services/        # Hash de senha, e-mail e validação de imagens
    ├── Views/           # Páginas Razor
    ├── wwwroot/         # CSS, JavaScript, imagens e ícones
    ├── .env.example     # Exemplo de variáveis locais
    └── ReaderyMVC.csproj
```

## Requisitos

- SDK do .NET 9.

- Uma instância do Microsoft SQL Server acessível pela aplicação.

- SQL Server Management Studio ou `sqlcmd` para preparar o banco.

- Credenciais SMTP do Gmail se desejar que os e-mails de boas-vindas sejam enviados.

## Configuração local

### 1. Obtenha o código

```bash
git clone https://github.com/guirrs/Readery.git
cd Readery
```

### 2. Crie o banco de dados

O script `Database/schema.sql` cria o banco `ReaderyDb`, suas tabelas, relacionamentos e o trigger de log de cadastro. O script começa removendo um banco existente chamado `ReaderyDb` e criando-o novamente. **Isso apaga os dados atuais desse banco.** Execute-o apenas em um ambiente local descartável ou depois de fazer backup.

Com `sqlcmd` e LocalDB no Windows:

```
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -i Database/schema.sql
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -i Database/insert.sql
```

O primeiro comando cria o banco. O segundo adiciona editoras, gêneros, estados de leitura e livros de demonstração.

Se usar outra instância do SQL Server, ajuste os parâmetros de conexão dos comandos `sqlcmd` para essa instância. Também é possível executar os arquivos pela interface do SQL Server Management Studio.

### 3. Configure as variáveis locais

Crie `ReaderyMVC/.env` a partir de `ReaderyMVC/.env.example`. Altere a conexão para a instância de SQL Server usada e não compartilhe o arquivo `.env` nem envie senhas ao Git.

Exemplo de `.env` para LocalDB:

```
CONEXAOPADRAO=Server=(localdb)\MSSQLLocalDB;Database=ReaderyDb;Trusted_Connection=True;TrustServerCertificate=True;
SENHAEMAIL=
```

Para outra instância, substitua `CONEXAOPADRAO` pela string de conexão correspondente. Se a autenticação do SQL Server usar usuário e senha, mantenha esses dados apenas no `.env` local.

A aplicação exige `CONEXAOPADRAO` para iniciar. `SENHAEMAIL` é usada pelo serviço SMTP de boas-vindas. Para habilitar o envio pelo Gmail, configure uma senha de app conforme as regras da conta Google. A senha de app é um segredo: não a coloque neste README, no código nem em commits. Se o SMTP falhar durante o cadastro, a aplicação registra a falha e mantém a conta criada.

### 4. Restaure e execute

```bash
cd ReaderyMVC
dotnet restore
dotnet run
```

O perfil HTTP da configuração local usa `http://localhost:5150`. O perfil HTTPS usa `https://localhost:7049` e também disponibiliza HTTP na porta 5150. O terminal informa os endereços ativos ao iniciar.

A página inicial é a página pública. Para usar a estante, crie uma conta e entre no sistema.

## Banco de dados

O banco organiza usuários, livros, autores, editoras, gêneros, estados de leitura, estantes, avaliações e logs de cadastro. As relações entre livros e autores, e entre livros e gêneros, usam tabelas de associação.

O código configura índices únicos para evitar mais de uma estante do mesmo livro por usuário e mais de uma avaliação da mesma pessoa para o mesmo livro. O e-mail da conta, o nome do autor, o nome da editora, o gênero e o estado de leitura também têm restrições de unicidade no mapeamento ou no script SQL.

`Database/insert.sql` insere conteúdo de exemplo, mas não cria contas de demonstração. Cadastre um usuário pela aplicação.

## Segurança e uploads

- As senhas novas são armazenadas com `PasswordHasher<Usuario>`.

- Contas antigas com hash SHA-256 podem migrar para o formato atual no primeiro login bem-sucedido.

- A aplicação aplica validação antiforgery global às ações MVC.

- O endpoint de login limita tentativas por endereço IP a 10 por minuto.

- Livros e estantes são consultados levando em conta a sessão e a propriedade do registro.

- Capas aceitam PNG ou JPEG, até 5 MB. Fotos de perfil aceitam esses formatos, até 2 MB.

- As imagens são verificadas pelo conteúdo, pelas dimensões e pelo número de pixels, e depois regravadas em PNG.

## Limites conhecidos

- A tela de redefinição de senha existe, mas o fluxo atual não emite nem valida um token e não altera a senha.

- O botão de cadastro com Google aparece na interface, mas autenticação Google não está configurada no código.

- A página da estante mostra controles de filtro por gênero e estado de leitura; a lógica de filtragem desses controles ainda não está implementada nos scripts atuais.

- O envio de boas-vindas depende de credenciais SMTP válidas. Sem elas, a conta é criada, mas o e-mail não é enviado.

- O projeto não inclui atualmente uma solução (`.sln`) nem um projeto de testes automatizados.

## Contribuição

1. Crie uma branch para sua alteração.

1. Faça mudanças pequenas e descreva o comportamento esperado.

1. Verifique se o projeto compila com `dotnet build` a partir de `ReaderyMVC`.

1. Não inclua arquivos `.env`, senhas, tokens ou outros segredos no commit.

1. Abra um pull request com resumo, passos para testar e capturas de tela quando houver mudanças na interface.

## Licença

Não há um arquivo de licença no repositório neste momento. Consulte os responsáveis pelo projeto antes de redistribuir ou reutilizar o código.