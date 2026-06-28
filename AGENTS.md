# AGENTS.md

## Repo-Überblick

- Die Dateien stammen aus einer Mitschrift bzw. Arbeitsstand eines Twitch-Streams.
- Kleines C#/.NET-Projekt mit `#agent.csproj`; der aktive Einstiegspunkt ist `Program.cs`.
- Frühere experimentelle `Program*.cs`/`Programm*.cs`-Varianten liegen im Backup unter `Backup/original-2026-06-27/`.
- Zielcode nutzt einen OpenAI-kompatiblen lokalen Endpoint (`http://localhost:1234/v1`) mit `ApiKey = "lm-studio"`.
- `bin/`, `obj/`, `.DS_Store` und persistierte Runtime-JSONs unter `Data/*.json` sind per `.gitignore` ausgeschlossen.
- Aktuelle Struktur: `App/` für Menüfluss, `Agent/` für kleine Demo-Klassen, Prompts, Tools und Trace-Ausgabe, `Features/` für fachliche Bausteine wie AI-Health, Chat, Memories, Approvals, FileBuddy, LocalRag und Terminal, `Components/Pages` für Blazor/Radzen-Seiten, `Components/Shared` für wiederverwendbare UI-Bausteine, `Configuration/` für JSON-/Key-Value-Settings, `Logging/` für den eigenen Console-Logger, `Infrastructure/` für Clients, `Services/` für Prompt-Laden, `Utilities/` für Hilfslogik und `Web/` für Hosting, Minimal-API-Endpunkte und fokussierte Web-Runner.

## Arbeitsweise

- Änderungen minimal halten und nur Dateien anfassen, die für die konkrete Aufgabe nötig sind.
- Originaldateien aus dem Stream-Kontext vor größeren Änderungen sichern; aktuelles Backup liegt unter `Backup/original-2026-06-27/`.
- Bei unklaren Workflows lieber ein `TODO:` mit kurzer Begründung ergänzen, statt Verhalten zu erfinden.
- `Program.cs` ist der explizite Einstiegspunkt und entscheidet zwischen Console-Playground und Web-Playground.
- Das Console-Menü enthält sieben Demos: Agent-Loop, Datei-Dry-Run, Zwei-Agenten-Workflow, Structured Output, Agent-as-Tool, ApprovalRequired-Flow und lokales Repo-RAG.
- Settings werden über `appsettings.json`, `appsettings.Development.json` und `AGENT_PLAYGROUND__...`-Umgebungsvariablen geladen; dazu gehören Endpoint, Modell, API-Key, Log-Level, Tool-Invocation-Limits, Tool-Ausgabe-Limits und Trace-Preview-Limits.
- Logging läuft über `IPlaygroundLogger`/`ConsolePlaygroundLogger` mit `Trace`, `Debug`, `Information`, `Warning` und `Error`; die letzten Einträge sind über die Blazor-Seite `/logs` sichtbar und löschbar.
- Prompts werden über `PromptLoader` aus `Agent/Prompts/*.md` geladen; bei fehlenden Dateien gibt es bewusst Fallbacks im Code.
- Approval-Anfragen werden mit `System.Text.Json` in `Data/approvals.json` persistiert.
- Chats werden in `Data/chats.json`, Memories in `Data/memories.json` persistiert; beide Dateien bleiben per `.gitignore` unversioniert.
- Structured FileBuddy muss defensive Parsing-Fehlerbehandlung behalten, weil lokale LM-Studio/Qwen-Antworten bei JSON-Schema-Anfragen leer oder nicht als JSON nutzbar sein können.

## Nützliche Befehle

- `dotnet restore` — NuGet-Abhängigkeiten wiederherstellen.
- `dotnet build` — Projekt bauen.
- `dotnet run` — Playground-Menü starten.
- `/opt/homebrew/bin/dotnet run -- --web --urls http://localhost:5062` — Web-Playground starten.
- `AGENT_PLAYGROUND__AgentPlayground__MinimumLogLevel=Trace dotnet run` — Beispiel für Settings-Override per Environment.
- `/opt/homebrew/bin/dotnet build --no-restore` — schneller Build nach Codeänderungen, wenn Restore bereits erledigt ist.

## Web-Playground

- `GET /` und `GET /dashboard` — Blazor/Radzen-Dashboard mit Metriken, Demo-Aktionen, Approval-Grid und Nachvollziehbarkeits-Timeline.
- `GET /chat` — Blazor-Seite für persistente Chats mit OpenAI-kompatiblem Endpoint oder Ollama.
- `GET /terminal` — Blazor-Terminal mit Agent-Loop und Session-Memory.
- `GET /advanced` — Blazor-Seite für Structured Output, ApprovalRequired-Flow und lokales Repo-RAG.
- `GET /approvals` — Blazor-Seite für persistente Human-in-the-loop-Approvals.
- `GET /webhooks` — Blazor-Seite für Webhook-Simulation.
- `GET /memories` — Blazor-Seite für lokale Chat-Memories.
- `GET /logs` — Blazor-Seite für In-Memory-Logs mit Level-Filter und Löschen.
- `GET /settings` — Blazor-Seite zum Bearbeiten von `appsettings.json`; Änderungen benötigen meist einen Neustart.
- `GET /health` — einfacher Healthcheck.
- `POST /demo/loop` — Agent-Loop als JSON ausführen.
- `GET /demo/loop/stream?message=...&sessionId=...` — Agent-Loop über Server-Sent Events streamen; mit `sessionId` bleibt die Terminal-Session erhalten.
- `POST /demo/workflow` — Scanner/Reviewer-Workflow starten.
- `POST /demo/filebuddy/structured` — Datei-Buddy als typisiertes JSON ausführen.
- `POST /demo/approval-required` — ApprovalRequired-Tool-Flow mit Approve/Reject ausführen.
- `POST /demo/rag` — lokale Repo-RAG-Frage ausführen.
- `POST /api/approvals`, `GET /api/approvals`, `POST /api/approvals/{id}/approve`, `POST /api/approvals/{id}/reject` — Human-in-the-loop-API.
- `POST /webhooks/file-event` — Webhook-Spielplatz, erzeugt eine Approval-Anfrage statt echte Dateiaktionen auszuführen.

## Lokale Voraussetzungen

- .NET SDK mit Unterstützung für `net10.0`.
- In der Codex-`zsh`-Shell ist Homebrew nicht im `PATH`; nutze bei Bedarf `/opt/homebrew/bin/fish` und `/opt/homebrew/bin/dotnet`.
- Verifizierte lokale .NET-Version: `/opt/homebrew/bin/dotnet --version` → `10.0.301`.
- Für Agent-Läufe: lokaler OpenAI-kompatibler Server auf `http://localhost:1234/v1`, z. B. LM Studio.
- Agent-Läufe gegen LM Studio brauchen in Codex ggf. Eskalation außerhalb der Sandbox, sonst kann `localhost:1234` mit `Permission denied` fehlschlagen.
- Im Playground sind echte Dateiänderungen für Datei-Experimente bewusst als Dry-Run umgesetzt.
- Lokale Modelle können langsam antworten; UI-Tests für Chat und Agent-Demos brauchen realistische Wartezeiten.
- LM Studio kann unter `http://127.0.0.1:1234` anzeigen, während die Settings `http://localhost:1234/v1` nutzen; beide Varianten sind lokal gemeint.

## Bekannte TODOs

- TODO: Dashboard-Metriken können später als eigene Shared-Komponente extrahiert werden, falls weitere Kennzahlen dazukommen.
- TODO: Structured Output optional mit Reparaturparser oder modellabhängigem Kompatibilitätsmodus erweitern.
- TODO: Chat-Antworten später streamen, damit langsame lokale Modelle noch besser nachvollziehbar sind.
