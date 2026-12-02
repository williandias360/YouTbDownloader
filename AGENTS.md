# AGENTS.md

YouTbDownloader baixa vídeos do YouTube e extrai o áudio convertendo para `.mp3`.

## Stack

**Atual (código neste repositório)**
- .NET 8 (console app, `net8.0`)
- `Microsoft.Extensions.DependencyInjection`
- `Squid-Box.SevenZipSharp` (extração de FFmpeg no Windows)
- yt-dlp e FFmpeg (binários baixados em runtime)

**Alvo (ainda não presente no repositório)**
- Vue 3 + TypeScript, TailwindCSS
- PostgreSQL, Dapper, Npgsql
- Minimal API, FluentValidation, SignalR

> Não adicione essas dependências "alvo" sem que a tarefa peça explicitamente.

## Estrutura

**Atual**
- `YouTbDownloader/` — entrypoint (`Program.cs`), `Application/`, `Config/Ioc.cs`, `Infrastructure/`
- `YouTbDownloader.Conversor.Application/` — serviços (yt-dlp, FFmpeg, execução de comandos)
- `YouTbDownloader.Conversor.Entities/` — entidades e interfaces
- `YouTbDownloader.Shared.infrastructure/` — `HttpClientDownload`

**Alvo**
- Endpoint (Minimal API) → Application (Service, ViewModel, DTO) → Infrastructure (Repositories, HttpClient) → Entities (domínio e validação)

## Convenções
- Camadas não pulam o padrão MVC: `Controller -> Application (services) -> Infrastructure (Repository)`.
- Toda entrada deve ser validada.
- Erros de domínio são classes traduzidas na borda.
- Lógica nasce com testes; `dotnet test` sempre verde.
- Nunca commitar secrets; use `dotnet secrets`.
- Prefira funções puras; métodos pequenos e legíveis.
- Código e mensagens em português do Brasil.

## Fluxo de trabalho

Seguir o [GitHub Spec Kit](https://github.com/github/spec-kit) (Spec-Driven Development). Rodar um comando por vez no chat do agente e revisar o artefato antes de avançar:

1. **Constituição** (uma vez por projeto): `/speckit-constitution` — princípios de qualidade, testes e manutenibilidade.
2. **Especificar**: `/speckit-specify <descrição>` — cria `specs/<NNN>-<feature>/spec.md` com o *quê* e o *porquê*, sem detalhes técnicos.
3. **Planejar**: `/speckit-plan <stack e restrições>` — gera `plan.md`, `research.md`, `data-model.md`, `contracts/` e `quickstart.md`.
4. **Tarefas**: `/speckit-tasks` — gera `tasks.md` ordenado e verificável.
5. **Implementar**: `/speckit-implement` — executa as tarefas.
6. **Convergir**: `/speckit-converge` — repetir implement/converge até o relatório indicar `Converged`.

- Não pular etapas nem avançar sem revisar o artefato anterior.
- Apoio opcional: `/speckit-clarify` (lacunas na spec), `/speckit-checklist` (qualidade), `/speckit-analyze` (consistência entre spec, plan e tasks).
- Versionar `specs/` e a constituição.
- A sintaxe canônica atual usa hífen (`/speckit-specify`); versões antigas usavam ponto (`/speckit.specify`). Usar a sintaxe que o agente instalado expõe.
- Permissões do agente em `.vscode/settings.json`:
  - allow: `dotnet run`, `dotnet test`, `npx tsc`, `node`, `git status/diff/add/commit`
  - deny: `rm -rf`, `sudo`, `git push --force`, leitura de `.env`
  - `git push` exige aprovação manual.
