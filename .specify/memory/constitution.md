# Project Constitution — YouTube Audio Extractor (Multi-User Platform)

## 1. Visão do Produto e Propósito
Este documento estabelece os princípios fundamentais, regras de negócio, padrões arquiteturais e restrições técnicas para evoluir o aplicativo console existente em .NET 8 (que lê listas de URLs do YouTube e utiliza `yt-dlp` para baixar vídeos, extrair o áudio e converter para `.mp3`) em uma **plataforma web multi-usuário** composta por API backend e SPA frontend.

Cada usuário possui sua própria conta, isolamento estrito de recursos e histórico/filas de processamento independentes.

---

## 2. Stack Tecnológica Obrigatória
* **Backend / API:** .NET 8 ou superior (C#, ASP.NET Core Web API).
* **Processamento de Mídia:** `yt-dlp` (e `ffmpeg` quando necessário para extração/conversão em `.mp3`) executado de forma assíncrona e controlada.
* **Banco de Dados:** PostgreSQL (UTF-8, com migrations versionadas).
* **Armazenamento de Arquivos (Object Storage):** Amazon S3 (ou provedor compatível configurado para o tier gratuito), com geração de URL de download.
* **Frontend:** Vue 3 (Composition API com `<script setup>`) e TypeScript.
* **Validação no Frontend:** Zod (schemas como fonte de verdade para formulários, payloads e contratos de API).
* **Componentes UI:** PrimeVue.
* **Estilização:** Tailwind CSS.
* **Fluxo de Especificação e Agente:** GitHub Spec-Kit executado via **OpenCode**.

---

## 3. Regras de Negócio e Domínio Inegociáveis

### 3.1. Isolamento Multi-Usuário
* Toda entidade pertencente ao usuário (contas, identidades vinculadas, envios em lote, itens/jobs de extração, arquivos `.mp3` e registros de cota) deve ser vinculada explicitamente ao identificador do usuário (`UserId`).
* Nenhuma operação de leitura, listagem, geração de URL de download, cancelamento ou exclusão pode ocorrer sem validação de posse do usuário autenticado.

### 3.2. Armazenamento S3 e Disponibilização de Download
* Após a conversão para `.mp3`, o arquivo final deve ser enviado ao bucket S3 em prefixo segregado por usuário/job (ex.: `users/{userId}/jobs/{jobId}/{fileName}.mp3`), e o arquivo temporário local deve ser removido do servidor de processamento.
* O acesso ao arquivo `.mp3` pelo usuário deve ser feito por meio de **URL de download** (preferencialmente URL pré-assinada/temporária gerada pela API após validar posse, expiração e status do arquivo, evitando exposição pública irrestrita do bucket).

### 3.3. Retenção e Exclusão Automática em 5 Dias
* Cada arquivo `.mp3` gerado fica disponível para download por **exatamente 5 dias** a partir da conclusão do processamento/upload no S3 (`ExpiresAt = CompletedAt + 5 days`).
* Após os 5 dias:
  * A API deve bloquear imediatamente a geração de novas URLs de download e marcar o item como expirado (`Expired`).
  * Um processo agendado/background de limpeza deve excluir o objeto correspondente no bucket S3 e registrar a confirmação da exclusão no PostgreSQL (idempotente e tolerante a falhas).

### 3.4. Limite do Plano Free (Máximo de 10 Arquivos Baixados/Processados)
* Usuários no **plano Free** possuem uma cota máxima de **10 arquivos** concluídos/baixados.
* **Regra crítica de contagem:** Essa cota de 10 arquivos é **cumulativa/não-renovável pela expiração** — ou seja, **mesmo após os arquivos expirarem e serem excluídos depois de 5 dias, eles continuam contando para o limite máximo de 10 arquivos do usuário no plano Free**.
* A verificação e reserva/incremento da cota devem ser protegidas contra condições de corrida (race conditions) no PostgreSQL quando o usuário enviar múltiplos links simultaneamente (ex.: se o usuário já usou 8 de 10 e enviar 5 links, no máximo 2 podem ser aceitos ou o lote deve respeitar estritamente o saldo restante conforme regra de validação da API).

### 3.5. Envios Múltiplos e Concorrência Máxima de 5 Downloads Simultâneos por Usuário
* O usuário pode submeter **múltiplas URLs** em uma única requisição/lote ou em requisições paralelas, bem como acompanhar/baixar múltiplos arquivos.
* O sistema deve impor um **limite máximo de 5 processamentos/downloads simultâneos ativos por usuário** (ex.: itens nos estados `Downloading` / `Processing` / `Uploading` para aquele `UserId`).
* Itens excedentes enviados pelo mesmo usuário devem permanecer em fila (`Queued` / `Pending`) até que um dos 5 slots ativos do usuário seja liberado — nunca ultrapassando 5 execuções simultâneas por usuário, além de respeitar um limite global de concorrência do servidor.

### 3.6. Autenticação Própria Extensível para Google OAuth/OIDC
* A aplicação deve iniciar com **autenticação própria** (cadastro e login com e-mail/senha, hash seguro de senha e tokens/sessão seguros).
* O modelo de dados de usuários e autenticação deve separar a entidade central `User` das identidades/provedores de login (`UserLogin` / `ExternalIdentity`, ex.: `Local`, `Google`), permitindo adicionar login com conta Google no futuro sem refatorar chaves estrangeiras ou dados de domínio.

---

## 4. Padrões de Arquitetura Backend (.NET 8+)
* **Separação de Camadas:** Manter fronteiras claras entre API/Endpoints (HTTP, validação, DTOs, `ProblemDetails`), Aplicação/Domínio (regras de cota Free, concorrência por usuário, ciclo de vida dos jobs, políticas de expiração) e Infraestrutura (PostgreSQL, `yt-dlp`/`ffmpeg`, cliente S3, background workers).
* **Execução Assíncrona:** Nenhum download ou conversão `yt-dlp` ocorre dentro do ciclo síncrono de requisição HTTP.
* **Segurança de Processo:** Validar e normalizar URLs antes de enfileirar; passar argumentos ao `yt-dlp` via `ArgumentList` (nunca via concatenação de string shell); aplicar timeouts e isolamento de diretórios temporários por job.
* **Persistência e Concorrência:** Utilizar transações e controle de concorrência no PostgreSQL para garantir integridade da cota do plano Free (10 arquivos) e do semáforo/controle de 5 slots simultâneos por usuário.

---

## 5. Padrões de Frontend (Vue 3 + TypeScript + Zod + PrimeVue + Tailwind)
* **TypeScript Estrito:** Tipagem forte em contratos, stores/composables e componentes; evitar `any`.
* **Validação com Zod:** Todos os formulários (cadastro, login, envio de múltiplas URLs) e respostas críticas da API devem ser validados com schemas **Zod**.
* **UI e Estilização:** Usar **PrimeVue** para componentes ricos (DataTable para fila/histórico e countdown de expiração de 5 dias, barras/tags de cota do plano Free `X/10`, FileUpload/Textarea para múltiplas URLs, Toasts, Dialogs) e **Tailwind CSS** para layout, espaçamento e responsividade.
* **Clareza para o Usuário:** Exibir de forma transparente:
  * Saldo utilizado do plano Free (ex.: `7 de 10 arquivos utilizados`).
  * Status de cada item (`Na fila`, `Processando`, `Disponível`, `Expirado`, `Falha`) e tempo restante antes da expiração de 5 dias.
  * Botão/ação de download utilizando a URL fornecida pela API enquanto o item estiver válido.

---

## 6. Diretrizes para o Agente (OpenCode + GitHub Spec-Kit)
* **Fluxo Orientado a Especificação:** Seguir rigorosamente as etapas do GitHub Spec-Kit (`specify` -> `plan` -> `tasks` -> `implement`), mantendo total aderência a esta constituição.
* **Entregas Incrementais e Testáveis:** Cada etapa implementada deve compilar sem erros e incluir testes unitários/integração para as regras críticas (isolamento por usuário, cota de 10 arquivos do plano Free mesmo após expiração, teto de 5 downloads simultâneos por usuário e rotina de expiração/exclusão em 5 dias).
* **Sincronia entre Backend e Frontend:** Alterações em endpoints, status de job ou contratos de erro devem ser refletidas imediatamente nos schemas Zod e tipos TypeScript do frontend.
* **Segurança e Configuração:** Nenhuma credencial (PostgreSQL, chaves AWS S3, secrets JWT, futuros client IDs do Google) pode ser versionada no repositório; fornecer `.env.example` / `appsettings.Development.json` apenas com placeholders.