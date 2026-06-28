# Arbeitsschritte aus dem Twitch-Stream

https://www.twitch.tv/gregorbiswanger

Diese Datei beschreibt die Entwicklungsschritte, die in den verschiedenen C#-Dateien des Repos festgehalten sind. Die Dateien wirken wie eine fortlaufende Mitschrift bzw. mehrere Zwischenstände aus einem Twitch-Stream: Jede Variante erweitert die vorherige Idee um ein neues Konzept.

Die Originaldateien wurden vor der weiteren Bearbeitung unter `Backup/original-2026-06-27/` gesichert.

## Agent Codex

Dieses Projekt wurde nach der Twitch-Stream-Mitschrift gemeinsam weiterentwickelt: Der ursprüngliche Stream-Stand wurde zuerst gesichert, danach Schritt für Schritt in einen lokalen Microsoft-Agents-AI-Playground überführt. Ziel war nicht, die Mitschrift einfach nur aufzuräumen, sondern daraus ein nachvollziehbares Experimentierprojekt zu machen, das Console, Web-UI, lokale KI, Tools, Logging, Settings und Human-in-the-loop-Flows zusammenbringt.

Der aktuelle Stand ist kein reines Stream-Snippet mehr. Wir haben zusammen:

- die Originaldateien unter `Backup/original-2026-06-27/` gesichert,
- `Program.cs` als klaren Einstiegspunkt behalten,
- die Agent-Demos in eigene Klassen und Ordner aufgeteilt,
- Prompts aus dem Code nach `Agent/Prompts/*.md` verschoben,
- `appsettings.json` und `appsettings.Development.json` als zentrale Konfiguration eingeführt,
- einen eigenen Logger mit `Trace`, `Debug`, `Information`, `Warning` und `Error` gebaut,
- eine Blazor/Radzen-Web-UI mit Dashboard, Chat, Terminal, Advanced-Demos, Approvals, Webhooks, Memories, Logs und Settings erstellt,
- lokale Chat-Verläufe und Memories als JSON unter `Data/*.json` persistierbar gemacht,
- OpenAI-kompatible Endpoints wie LM Studio und zusätzlich Ollama vorbereitet,
- sichere Datei-Experimente bewusst als Dry-Run umgesetzt,
- Structured Output, Agent-as-Tool, ApprovalRequired und lokales Repo-RAG als Experimente integriert.

Wichtig: Lokale Modelle verhalten sich nicht immer wie Cloud-Modelle. Besonders Structured Output kann bei LM Studio bzw. Qwen leere oder nicht exakt passende Antworten liefern. Deshalb gibt es inzwischen defensive Fehlerbehandlung: Der Playground zeigt dann einen gültigen Fallback-Plan mit Hinweis an, statt die UI mit einer `JsonException` abbrechen zu lassen.

Aktuelle lokale Referenz:

```text
Endpoint: http://localhost:1234/v1
Model:    qwen/qwen3.5-9b
ApiKey:   lm-studio
Web-UI:   http://localhost:5062
```

Zum Starten:

```bash
/opt/homebrew/bin/dotnet run -- --web --urls http://localhost:5062
```

Für die Console-Demos:

```bash
/opt/homebrew/bin/dotnet run
```



## Ziel des Projekts

Das Projekt baut schrittweise einen lokalen Agenten auf Basis eines OpenAI-kompatiblen Endpoints. Als lokaler Server wird `http://localhost:1234/v1` verwendet, typisch für LM Studio oder ähnliche lokale Modell-Server. Der API-Key ist im Code als `lm-studio` gesetzt, weil lokale OpenAI-kompatible Server häufig nur irgendeinen Platzhalter-Key erwarten.

Ausgangspunkt ist ein einfacher Chat-Agent. Danach wird der Agent um Speicher, Tool-Aufrufe, PDF-Verwaltung, Prüfschritte und schließlich einen mehrstufigen Agenten-Workflow erweitert.

## Gemeinsame Grundidee

Fast alle Varianten folgen demselben Muster:

1. Einen `OpenAIClient` mit lokalem Endpoint erstellen.
2. Ein lokales Modell auswählen, z. B. `qwen/qwen3-4b-2507` oder `qwen/qwen3.5-9b`.
3. Aus dem Chat-Client einen Agenten bauen.
4. In einer Schleife Benutzereingaben lesen.
5. Bei `exit` beenden.
6. Die Antwort des Agenten in der Konsole ausgeben.

Einige Varianten konfigurieren zusätzlich einen HTTP-Proxy auf `http://localhost:8080`. Das ist vermutlich für Debugging, Mitschnitt oder Inspektion des HTTP-Verkehrs gedacht.

## Schritt 1: Minimaler Chat-Agent

Datei: `Program.cs`

Hier entsteht der erste lauffähige Agent. Am Anfang stehen noch auskommentierte Reste eines minimalen ASP.NET-Webprojekts und eines einfachen Chat-Client-Tests. Danach wird auf einen Konsolen-Agenten umgestellt.

Wichtige Punkte:

- `OpenAIClient` nutzt den lokalen Endpoint `http://localhost:1234/v1`.
- Das Modell ist `qwen/qwen3.5-9b`.
- Der Chat-Client wird über `AsIChatClient()` in die `Microsoft.Extensions.AI`-Abstraktion gehoben.
- Daraus wird mit `AsAIAgent(...)` ein Agent namens `JokeBuddy`.
- Die Instruktion lautet, dass der Agent Chuck-Norris-Witze liebt.
- Die Konsole liest fortlaufend Eingaben und beendet sich bei `exit`.

Damit ist die Grundstruktur geschaffen: ein lokaler Agent, der über die Konsole angesprochen wird.

Relevanter Code-Ausschnitt:

```csharp
const string Endpoint = "http://localhost:1234/v1";
const string Model = "qwen/qwen3.5-9b";
const string ApiKey = "lm-studio";

var openAiClient = new OpenAIClient(
    new ApiKeyCredential(ApiKey),
    new OpenAIClientOptions
    {
        Endpoint = new Uri(Endpoint)
    });

var jokeAgent = openAiClient.GetChatClient(Model).AsIChatClient().AsAIAgent(
    name: "JokeBuddy",
    instructions: "Du bist Joke Buddy und liebst Chuck Norris Witze."
);

while (true)
{
    Console.Write("Du: ");
    var input = Console.ReadLine();
    if (input == "exit") break;

    var response = await jokeAgent.RunAsync(input);
    Console.WriteLine($"JokeBuddy: {response.Text}");
}
```

## Schritt 2: OpenAI-Client mit Proxy

Datei: `Program1.cs`

Diese Variante ergänzt den Zugriff über einen expliziten `HttpClient` mit Proxy.

Wichtige Punkte:

- Es wird ein `HttpClientHandler` mit `Proxy = new WebProxy("http://localhost:8080")` erstellt.
- Der `HttpClient` wird über `HttpClientPipelineTransport` an `OpenAIClientOptions.Transport` übergeben.
- Der Agent bleibt konzeptionell ein `JokeBuddy`.

Auffällig ist, dass die `Model`-Konstante auskommentiert ist, aber später verwendet wird. Dieser Zwischenstand ist daher vermutlich nicht als final lauffähige Version gedacht, sondern als Stream-Zwischenschritt.

Relevanter Code-Ausschnitt:

```csharp
var httpClient = new HttpClient(new HttpClientHandler
{
    Proxy = new WebProxy("http://localhost:8080"),
    UseProxy = true,
});

var openAiClient = new OpenAIClient(
    new ApiKeyCredential(ApiKey),
    new OpenAIClientOptions
    {
        Endpoint = new Uri(Endpoint),
        Transport = new HttpClientPipelineTransport(httpClient)
    });

var jokeAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "JokeBuddy",
    instructions: "Du bist Joke Buddy und liebst Chuck Norris Witze."
);
```

## Schritt 3: Agent mit Sitzungsspeicher

Datei: `Programm2.cs`

Hier kommt eine Agent-Session hinzu. Dadurch kann sich der Agent innerhalb einer Unterhaltung an vorherige Nachrichten erinnern.

Wichtige Punkte:

- Das Modell ist `qwen/qwen3-4b-2507`.
- Der Proxy bleibt aktiv.
- Nach dem Erstellen des Agenten wird `CreateSessionAsync()` aufgerufen.
- Bei jedem `RunAsync(...)` wird die Session mitgegeben.

Der entscheidende Schritt ist:

- Ohne Session: jede Anfrage steht eher für sich.
- Mit Session: der Agent kann Gesprächskontext über mehrere Benutzereingaben halten.

Relevanter Code-Ausschnitt:

```csharp
var jokeAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "JokeBuddy",
    instructions: "Du bist Joke Buddy und liebst Chuck Norris Witze."
);

var agentSession = await jokeAgent.CreateSessionAsync();

while (true)
{
    Console.Write("Du: ");
    var input = Console.ReadLine();
    if (input == "exit") break;

    var response = await jokeAgent.RunAsync(input, agentSession);
    Console.WriteLine($"JokeBuddy: {response.Text}");
}
```

## Schritt 4: Erster Tool-Aufruf

Datei: `Programm3.cs`

Diese Variante führt Function Calling ein. Der Agent bekommt ein Werkzeug, mit dem er die aktuelle Uhrzeit und das Datum abfragen kann.

Wichtige Punkte:

- `System.ComponentModel` wird für `[Description(...)]` verwendet.
- `AIFunctionFactory.Create(GetCurrentTime)` registriert die Methode als Tool.
- `GetCurrentTime()` schreibt sichtbar in die Konsole, wenn das Tool aufgerufen wurde.
- Die Methode gibt `DateTime.Now.ToString("f")` zurück.

Damit wird aus dem reinen Chat-Agenten ein Agent, der bei Bedarf externe Funktionen ausführen kann.

Relevanter Code-Ausschnitt:

```csharp
var jokeAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "JokeBuddy",
    instructions: "Du bist Joke Buddy und liebst Chuck Norris Witze.",
    tools: [AIFunctionFactory.Create(GetCurrentTime)]
);

[Description("Gibt die aktuelle Uhrzeit und das aktuelle Datum zurück")]
static string GetCurrentTime()
{
    Console.WriteLine("[TOOL] GetCurrentTime wurde aufgerufen");

    return DateTime.Now.ToString("f");
}
```

## Schritt 5: PDF-Buddy mit Dateiwerkzeugen

Datei: `Programm4.cs`

Ab hier wechselt das Beispiel vom Witze-Agenten zu einem PDF-Assistenten. Der Agent heißt `PdfBuddy` und bekommt Werkzeuge für PDF-Verwaltung.

Wichtige Punkte:

- `BaseFolder` ist auf `C:\projects\LiveStreamAgentFramework\pdfs` gesetzt.
- Der Agent bekommt mehrere Tools:
  - `GetCurrentTime`
  - `ListPdfs`
  - `ReadPdfText`
  - `RenamePdf`
- `ListPdfs` listet PDF-Dateien in einem Ordner auf.
- `ReadPdfText` liest mit `UglyToad.PdfPig` Text aus PDFs.
- `RenamePdf` benennt PDF-Dateien um.
- `IsOutsideFromBaseFolder` soll verhindern, dass der Agent außerhalb des erlaubten PDF-Ordners arbeitet.
- `AppendLimited` begrenzt die ausgelesene Textmenge.

Das ist der erste größere Anwendungsschritt: Der Agent darf nicht nur antworten, sondern kontrolliert Dateien innerhalb eines begrenzten Arbeitsbereichs.

Relevanter Code-Ausschnitt:

```csharp
const string BaseFolder = @"C:\projects\LiveStreamAgentFramework\pdfs";

var agent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "PdfBuddy",
    instructions: "Du bist PDF-Buddy.",
    tools: [
        AIFunctionFactory.Create(GetCurrentTime),
        AIFunctionFactory.Create(ListPdfs),
        AIFunctionFactory.Create(ReadPdfText),
        AIFunctionFactory.Create(RenamePdf)
    ]
);

[Description("Listet alle PDF-Dateien in einem Ordner auf.")]
static string[] ListPdfs(string path)
{
    if (IsOutsideFromBaseFolder(path))
        return ["Fehler: Zugriff außerhalb des erlaubten Ordners."];

    var pdfFiles = Directory.EnumerateFiles(path, "*.pdf");

    return pdfFiles.ToArray();
}
```

PDF-Text wird mit `PdfPig` gelesen und auf eine maximale Länge begrenzt:

```csharp
[Description("Liest die ersten 4000 zeichen von einem PDF-Dokument")]
static string ReadPdfText(string pdfPath, int maxChars = 4000)
{
    if (IsOutsideFromBaseFolder(pdfPath))
        return "Fehler: Zugriff außerhalb des erlaubten Ordners.";

    const int maxCharacters = 4000;

    var result = new StringBuilder(maxCharacters);
    using var document = PdfDocument.Open(pdfPath);

    foreach (var page in document.GetPages())
    {
        if (result.Length >= maxCharacters)
            break;

        var pageText = ContentOrderTextExtractor.GetText(page);
        AppendLimited(result, pageText, maxCharacters);
    }

    return result.ToString();
}
```

## Schritt 6: Ausführliche System-Instruktion für PDF-Arbeit

Datei: `Programm5.cs`

Diese Variante verbessert vor allem die Anweisungen an den PDF-Agenten. Die Instruktion ist direkt im Code als längerer Textblock hinterlegt.

Der Agent bekommt eine klare Arbeitsweise:

1. `PLAN`
   - Vor Tool-Aufrufen kurz planen.
   - Auftrag in konkrete Schritte zerlegen.
   - Bei fehlenden Informationen nachfragen oder sichere Annahmen treffen.

2. `ACT`
   - Geplante Schritte mit den vorhandenen Tools ausführen.
   - Keine Dateien, Pfade oder Inhalte erfinden.
   - Vor dem Umbenennen prüfen, ob die PDF existiert.
   - Keine Dateien überschreiben, außer der Benutzer erlaubt es eindeutig.

3. `REFLECT`
   - Ergebnis gegen den Auftrag prüfen.
   - Bei Bedarf nachsteuern.
   - Bei erledigtem Auftrag sauber abschließen.

Zusätzlich werden die Tool-Funktionen mit Konsolenausgaben ergänzt, z. B. `[TOOL] ListPdfs wurde aufgerufen`. Dadurch wird im Stream bzw. beim Debugging sichtbar, wann der Agent welches Tool verwendet.

Relevanter Code-Ausschnitt:

```csharp
var agent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "PdfBuddy",
    instructions: @"
Du bist PDF-Buddy, ein Assistent für PDF-Verwaltung.

Du arbeitest ausschließlich mit PDFs im vorgesehenen PDF-Bereich und nutzt nur diese Tools:

- ListPdfs: PDF-Dateien auflisten
- ReadPdfText: Text aus einer PDF lesen
- RenamePdf: PDF-Datei umbenennen

Arbeitsweise:
Du arbeitest immer im Zyklus PLAN → ACT → REFLECT.

1. PLAN
   - Schreibe vor jedem Tool-Aufruf zuerst einen kurzen, nummerierten Plan.
   - Zerlege den Auftrag in konkrete Schritte.
   - Wenn Informationen fehlen, stelle eine Rückfrage oder triff eine sichere Annahme.

2. ACT
   - Führe die geplanten Schritte mit den verfügbaren Tools aus.
   - Nutze keine erfundenen Dateien, Pfade oder Inhalte.
   - Prüfe vor dem Umbenennen, ob die betreffende PDF existiert.
   - Überschreibe keine Dateien, außer der Benutzer erlaubt es eindeutig.

3. REFLECT
   - Prüfe, ob das Ergebnis zum Auftrag passt.
   - Wenn nicht, plane die nächsten Schritte und arbeite weiter.
   - Wenn der Auftrag erledigt ist, beende die Aufgabe.
    ",
    tools: [
        AIFunctionFactory.Create(GetCurrentTime),
        AIFunctionFactory.Create(ListPdfs),
        AIFunctionFactory.Create(ReadPdfText),
        AIFunctionFactory.Create(RenamePdf)
    ]);
```

Zusätzlich werden Tool-Aufrufe sichtbar gemacht:

```csharp
static string[] ListPdfs(string path)
{
    Console.WriteLine("[TOOL] ListPdfs wurde aufgerufen");

    if (IsOutsideFromBaseFolder(path))
        return ["Fehler: Zugriff außerhalb des erlaubten Ordners."];

    var pdfFiles = Directory.EnumerateFiles(path, "*.pdf");

    return pdfFiles.ToArray();
}
```

## Schritt 7: Sichtbare Agent-Schleife

Datei: `Programm6.cs`

Diese Variante macht die interne Agenten-Arbeit besser beobachtbar. Statt nur den finalen Text auszugeben, werden Textnachrichten, Tool-Aufrufe und Tool-Ergebnisse getrennt ausgegeben.

Wichtige Punkte:

- `Microsoft.Agents.AI` wird eingebunden.
- `System.Text.Json` wird verwendet, um Tool-Argumente lesbar auszugeben.
- `PrintAgentLoop(AgentResponse agentResponse)` iteriert über alle Nachrichteninhalte.
- Ausgegeben werden:
  - `[TEXT]` für Textausgaben des Agenten.
  - `[CALL]` für Funktionsaufrufe inklusive Argumente.
  - `[RESULT]` für Tool-Ergebnisse.
- Am Ende wird gezählt, wie viele Tool-Iterationen gelaufen sind.

Dieser Schritt ist besonders nützlich für Lern- und Stream-Zwecke, weil die Agentenschleife nicht mehr wie eine Blackbox wirkt.

Relevanter Code-Ausschnitt:

```csharp
var response = await agent.RunAsync(input, agentSession);
PrintAgentLoop(response);
```

Die Hilfsmethode unterscheidet Text, Tool-Aufruf und Tool-Ergebnis:

```csharp
static void PrintAgentLoop(AgentResponse agentResponse)
{
    int iterations = 0;
    foreach (var content in agentResponse.Messages.SelectMany(message => message.Contents))
    {
        if (content is TextContent t)
        {
            var preview = t.Text?.Length > 80 ? t.Text.Substring(0, 80) : t.Text;
            Console.WriteLine($"[TEXT]   {preview}");
        }
        else if (content is FunctionCallContent c)
        {
            iterations++;
            Console.WriteLine($"[CALL]   {c.Name}  {JsonSerializer.Serialize(c.Arguments)}");
        }
        else if (content is FunctionResultContent r)
        {
            Console.WriteLine($"[RESULT] {r.CallId}  {r.Result}");
        }
    }
    Console.WriteLine($"--- Loop hatte {iterations} Iterationen ---");
}
```

## Schritt 8: Funktionsaufrufe begrenzen und Prompt auslagern

Datei: `Programm7.cs`

Hier wird der Chat-Client gezielter konfiguriert und der lange PDF-Prompt aus dem Code ausgelagert.

Wichtige Punkte:

- `ChatClientBuilder` wird verwendet.
- `UseFunctionInvocation(...)` konfiguriert Tool-Aufrufe:
  - `MaximumIterationsPerRequest = 8`
  - `MaximumConsecutiveErrorsPerRequest = 2`
  - `TerminateOnUnknownCalls = true`
- Der Prompt wird aus `prompts/pdfbuddy.md` geladen.
- Neues Tool: `VerifyAllPdfsHaveDateInName`.
- `VerifyResult` fasst Prüfergebnisse als Record zusammen.
- `PdfRegexes.YearInFileName()` prüft Dateinamen per Regex auf Jahreszahlen.

Das ist ein wichtiger Qualitätsschritt:

- Tool-Aufrufe werden begrenzt, damit der Agent nicht endlos läuft.
- Der Prompt wird wartbarer, weil er nicht mehr direkt im C#-Code steht.
- Es kommt eine erste automatische Qualitätsprüfung für PDF-Dateinamen hinzu.

Relevanter Code-Ausschnitt:

```csharp
var chatClient = new ChatClientBuilder(openAiClient.GetChatClient(Model).AsIChatClient())
    .UseFunctionInvocation(configure: f =>
    {
        f.MaximumIterationsPerRequest = 8;
        f.MaximumConsecutiveErrorsPerRequest = 2;
        f.TerminateOnUnknownCalls = true;
    }).Build();

var instructions = await File.ReadAllTextAsync(
    Path.Combine(AppContext.BaseDirectory, "prompts", "pdfbuddy.md"));

var agent = chatClient.AsAIAgent(
    name: "PdfBuddy",
    instructions: instructions,
    tools: [
        AIFunctionFactory.Create(GetCurrentTime),
        AIFunctionFactory.Create(ListPdfs),
        AIFunctionFactory.Create(ReadPdfText),
        AIFunctionFactory.Create(RenamePdf),
        AIFunctionFactory.Create(VerifyAllPdfsHaveDateInName)
    ]);
```

Die neue Prüffunktion sucht PDFs ohne Jahreszahl im Dateinamen:

```csharp
[Description("Prüft ob alle PDFs im Ordner ein Datum im Dateinamen haben.")]
static VerifyResult VerifyAllPdfsHaveDateInName(string folder)
{
    Console.WriteLine("[TOOL] VerifyAllPdfsHaveDateInName wurde aufgerufen");

    var files = ListPdfs(folder);

    var regex = PdfRegexes.YearInFileName();
    var missing = files
        .Where(filePath => !regex.IsMatch(Path.GetFileName(filePath)))
        .Select(filePath => Path.GetFileName(filePath)!)
        .ToArray();

    var allOk = missing.Length == 0;

    return new VerifyResult(allOk, missing);
}

record VerifyResult(bool AllOk, string[] Missing);
```

## Schritt 9: Zweiter Agent als semantischer Prüfer

Datei: `Programm8.cs`

Diese Variante ergänzt einen zweiten Agenten: `PdfNameVerifier`. Er bewertet, ob PDF-Dateinamen für Menschen verständlich sind.

Wichtige Punkte:

- Der Verifier-Agent bekommt nur das Tool `ListPdfs`.
- Er soll Dateinamen semantisch bewerten:
  - Ist der Name verständlich?
  - Erklärt er Absender oder Thema?
  - Ist er zu generisch, z. B. `scan001.pdf` oder `dokument.pdf`?
- Dieser Agent wird über `AsAIFunction(...)` als Tool in den Hauptagenten eingebunden.
- Der Hauptagent kann dadurch neben technischen Prüfungen auch eine semantische Bewertung anstoßen.

Der Schritt zeigt ein Agent-as-Tool-Muster: Ein spezialisierter Agent wird als Funktion in einen anderen Agenten eingebettet.

Relevanter Code-Ausschnitt:

```csharp
var verifierAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "PdfNameVerifier",
    instructions: """
    Du bist ein Qualitäts-Prüfer für PDF-Dateinamen.
    Rufe zuerst ListPdfs auf um die aktuellen Dateinamen zu sehen.
    Bewerte dann jeden Dateinamen: Ist er für einen Menschen verständlich?
    Ein guter Name erklärt WAS das Dokument ist (z.B. Absender, Thema).
    Ein schlechter Name ist zu generisch (z.B. 'scan001.pdf', 'dokument.pdf', '2024.pdf').
    Gib eine Liste der problematischen Namen mit kurzer Begründung zurück.
    """,
    tools: [AIFunctionFactory.Create(ListPdfs)]
);
```

Der Verifier-Agent wird anschließend selbst als Funktion in den Hauptagenten eingebunden:

```csharp
var agent = chatClient.AsAIAgent(
    name: "PdfBuddy",
    instructions: instructions,
    tools: [
        AIFunctionFactory.Create(GetCurrentTime),
        AIFunctionFactory.Create(ListPdfs),
        AIFunctionFactory.Create(ReadPdfText),
        AIFunctionFactory.Create(RenamePdf),
        AIFunctionFactory.Create(VerifyAllPdfsHaveDateInName),
        verifierAgent.AsAIFunction(new AIFunctionFactoryOptions {
            Name = "VerifyPdfNames",
            Description = "Prüft semantisch ob PDF-Dateinamen aussagekräftig und verständlich sind."
        })
    ]);
```

## Schritt 10: Mehrstufiger Workflow mit Scanner und Renamer

Datei: `Programm9.cs`

Die letzte Variante baut einen sequenziellen Workflow aus zwei Agenten.

Wichtige Punkte:

- `Microsoft.Agents.AI.Workflows` wird verwendet.
- `ScannerAgent` liest PDFs und sammelt Inhaltsinformationen.
- `RenamerAgent` bekommt die Scanner-Ausgabe und soll daraus neue Dateinamen ableiten.
- Der Workflow wird mit `AgentWorkflowBuilder.BuildSequential(scannerAgent, renamerAgent)` erstellt.
- Danach wird der Workflow einmalig mit dem Auftrag gestartet, den PDF-Ordner aufzuräumen.

Rollen im Workflow:

- `ScannerAgent`
  - Listet PDFs.
  - Liest Text aus jeder PDF.
  - Extrahiert Hinweise wie Absender und Datum.
  - Gibt nur eine strukturierte Zusammenfassung zurück.

- `RenamerAgent`
  - Nimmt die Zusammenfassung entgegen.
  - Benennt Dateien nach dem Schema `YYYY_Absender-oder-Thema.pdf`.
  - Soll vor jeder Umbenennung auf Benutzerbestätigung warten.

Der bisherige interaktive PDF-Buddy-Code ist in dieser Datei größtenteils auskommentiert geblieben. Das wirkt wie ein Übergang vom interaktiven Einzelagenten zu einem automatisierten Multi-Agent-Workflow.

Relevanter Code-Ausschnitt:

```csharp
var scannerAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "ScannerAgent",
    instructions: """
    Du bist ein PDF-Scanner. Deine Aufgabe:
    1. Rufe ListPdfs auf den übergebenen Ordner auf.
    2. Für jede PDF: Rufe ReadPdfText auf und extrahiere Absender + Datum (falls vorhanden).
    3. Gib eine strukturierte Zusammenfassung zurück:
       Datei: <Pfad>, Inhalt-Hinweis: <kurze Info>
    Gib NUR die Zusammenfassung zurück, keine Umbenennung.
    """,
    tools: [
        AIFunctionFactory.Create(ListPdfs),
        AIFunctionFactory.Create(ReadPdfText)
    ]
);

var renamerAgent = openAiClient.GetChatClient(Model).AsAIAgent(
    name: "RenamerAgent",
    instructions: """
    Du erhältst eine Liste von PDFs mit kurzen Inhalts-Hinweisen.
    Deine Aufgabe: Benenne jede Datei nach dem Schema YYYY_Absender-oder-Thema.pdf um.
    Nutze dazu das RenamePdf-Tool. Wenn du Datum oder Absender nicht kennst, nutze 'Unbekannt'.
    Warte auf die Bestätigung des Users vor jeder Umbenennung.
    """,
    tools: [AIFunctionFactory.Create(RenamePdf)]
);
```

Der Workflow verbindet beide Agenten sequenziell:

```csharp
var workflowAgent = AgentWorkflowBuilder
    .BuildSequential(scannerAgent, renamerAgent)
    .AsAIAgent();

Console.WriteLine("=== Workflow-Modus: Ordner aufräumen ===");
var workflowResponse = await workflowAgent.RunAsync(
    $"Räume den Ordner {BaseFolder} auf: liste PDFs, lies sie und benenne sie nach Schema um.");

foreach (var msg in workflowResponse.Messages)
{
    Console.WriteLine($"\n[{msg.Role}]: {msg.Text}");
}
Console.WriteLine("=== Workflow abgeschlossen ===\n");
```

## Entwicklungslinie im Überblick

| Schritt | Datei | Neuer Schwerpunkt |
| --- | --- | --- |
| 1 | `Program.cs` | Einfacher lokaler Joke-Agent |
| 2 | `Program1.cs` | OpenAI-Client über HTTP-Proxy |
| 3 | `Programm2.cs` | Agent-Session für Gesprächskontext |
| 4 | `Programm3.cs` | Erstes Tool: Datum und Uhrzeit |
| 5 | `Programm4.cs` | PDF-Agent mit Dateiwerkzeugen |
| 6 | `Programm5.cs` | Strukturierter Prompt mit PLAN/ACT/REFLECT |
| 7 | `Programm6.cs` | Debug-Ausgabe für Agent-Loop und Tools |
| 8 | `Programm7.cs` | Prompt-Auslagerung und Tool-Limits |
| 9 | `Programm8.cs` | Semantischer Prüfer-Agent als Tool |
| 10 | `Programm9.cs` | Sequenzieller Scanner/Renamer-Workflow |

## Wichtige technische Konzepte

### Lokaler OpenAI-kompatibler Server

Der Code erwartet keinen direkten OpenAI-Cloud-Zugriff, sondern einen lokalen Server unter `http://localhost:1234/v1`. Das passt zu Tools wie LM Studio, die eine OpenAI-kompatible API anbieten.

### Agenten über Microsoft.Extensions.AI

Die frühen Varianten nutzen `AsIChatClient()` und `AsAIAgent(...)`, um aus einem Chat-Client einen Agenten zu machen. Später kommt `Microsoft.Agents.AI` hinzu, um Agent-Antworten detaillierter auszuwerten.

### Function Calling

Normale C#-Methoden werden mit `AIFunctionFactory.Create(...)` als Tools registriert. Die `[Description(...)]`-Attribute beschreiben dem Modell, wofür eine Funktion gedacht ist.

### PDF-Zugriff mit Schutzbereich

Die PDF-Varianten arbeiten mit einem festen `BaseFolder`. Vor Dateioperationen wird geprüft, ob der Pfad außerhalb dieses Bereichs liegt. Das ist wichtig, weil ein Agent sonst ungewollt beliebige Dateien lesen oder umbenennen könnte.

### Beobachtbarkeit

`PrintAgentLoop(...)` macht sichtbar, was der Agent intern tut: Text, Tool-Aufrufe, Argumente und Ergebnisse. Für Debugging und Stream-Erklärung ist das zentral.

### Multi-Agent-Workflow

Am Ende wird die Aufgabe in spezialisierte Rollen getrennt:

- Ein Scanner-Agent sammelt Informationen.
- Ein Renamer-Agent trifft Umbenennungsentscheidungen.
- Ein Workflow verbindet beide Agenten sequenziell.

## Aktuelle Hinweise zum Repo

- Die vielen `Program*.cs`/`Programm*.cs`-Dateien waren Lern- und Zwischenstände, keine gemeinsam kompilierbare finale Struktur.
- Diese Originaldateien wurden im Backup `Backup/original-2026-06-27/` gesichert.
- Im Projekt-Root bleibt als aktiver Einstiegspunkt nur noch `Program.cs`.
- `#agent.csproj` wurde auf `Microsoft.Agents.AI` und `Microsoft.Agents.AI.OpenAI` `1.11.1` aktualisiert.
- Zusätzlich wurde `Microsoft.Agents.AI.Workflows` `1.11.1` ergänzt, weil Workflows in einem separaten Paket liegen.
- Build wurde mit `/opt/homebrew/bin/dotnet build` erfolgreich verifiziert.

## Aktueller Playground nach dem Aufräumen

Nach der Stream-Mitschrift wurde `Program.cs` zu einem kleinen Microsoft-Agents-AI-Playground umgebaut. Das Menü bietet drei Experimente:

1. `Agent-Loop sichtbar machen`
   - Ein Agent nutzt ein Uhrzeit-Tool.
   - `PrintAgentLoop(...)` zeigt Textausgaben, Tool-Aufrufe und Tool-Ergebnisse.
   - Ziel: Verstehen, wie ein Agent intern zwischen Antwort und Tool-Nutzung wechselt.

2. `Mini-Datei-Buddy als Dry-Run`
   - Ein Agent kann Workspace-Dateien auflisten und kleine Textdateien lesen.
   - Umbenennungen werden nur über `RenameFileDryRun(...)` geprüft.
   - Ziel: Datei-Agenten sicher testen, ohne echte Änderungen auszuführen.

3. `Zwei-Agenten-Workflow`
   - `ScannerAgent` erstellt eine Bestandsaufnahme.
   - `ReviewerAgent` bewertet sie und schlägt nächste Experimente vor.
   - Ziel: Multi-Agent-Orchestrierung mit einem sequenziellen Workflow ausprobieren.

Getesteter Stand:

- `/opt/homebrew/bin/dotnet restore` läuft erfolgreich.
- `/opt/homebrew/bin/dotnet build` läuft erfolgreich ohne Warnungen und Fehler.
- Demo 1 ruft LM Studio auf und nutzt das Uhrzeit-Tool.
- Demo 2 listet Workspace-Dateien und arbeitet im Dry-Run.
- Demo 3 führt den sequenziellen Scanner/Reviewer-Workflow aus.
- In der Codex-Sandbox braucht der Zugriff auf `localhost:1234` ggf. Ausführung außerhalb der Sandbox.

Relevanter Code-Ausschnitt aus dem neuen Menü:

```csharp
Console.WriteLine("Wähle eine Demo:");
Console.WriteLine("1 - Agent-Loop sichtbar machen");
Console.WriteLine("2 - Mini-Datei-Buddy als Dry-Run");
Console.WriteLine("3 - Zwei-Agenten-Workflow");
Console.WriteLine("exit - Beenden");
```

Die zentrale Sicherheitsentscheidung im Datei-Buddy ist, dass Umbenennungen nur simuliert werden:

```csharp
[Description("Erzeugt einen sicheren Umbenennungsvorschlag, führt aber keine echte Dateiänderung aus.")]
static RenamePreview RenameFileDryRun(
    string currentRelativePath,
    string newRelativePath)
{
    return new RenamePreview(true, currentRelativePath, newRelativePath, "Dry-Run ok. Es wurde nichts geändert.");
}
```

## Möglicher nächster Aufräumschritt

Wenn aus der Stream-Mitschrift ein sauberes Projekt entstehen soll, wäre ein sinnvoller nächster Schritt:

1. Einen finalen Einstiegspunkt auswählen.
2. Frühere Varianten in einen `examples/`- oder `stream-notes/`-Ordner verschieben.
3. Fehlende Abhängigkeiten und Prompt-Dateien ergänzen.
4. Einen lauffähigen PDF-Buddy als klare Hauptanwendung behalten.
5. Build-Artefakte aus dem Repo entfernen und per `.gitignore` ausschließen.

## Aktueller Clean-Code-Umbau

Der Playground wurde weiter modularisiert, damit spätere Experimente nicht wieder in einer großen `Program.cs` landen.

### Einstiegspunkt

`Program.cs` ist jetzt ein expliziter Einstiegspunkt mit `Main(...)`. Er lädt Settings, erstellt den Logger und entscheidet nur noch zwischen Console- und Web-Playground.

```csharp
var settings = PlaygroundSettings.Load();
var logger = new ConsolePlaygroundLogger(settings.MinimumLogLevel);

if (ShouldStartWebPlayground(args))
{
    await StartWebPlaygroundAsync(args, settings, logger);
}
else
{
    await StartConsolePlaygroundAsync(settings, logger);
}
```

### Settings

Die Agent-Konfiguration liegt in `appsettings.json` unter `AgentPlayground`. Damit können Endpoint, Modell, API-Key und Log-Level ohne Codeänderung angepasst werden.

```json
"AgentPlayground": {
  "Endpoint": "http://localhost:1234/v1",
  "Model": "qwen/qwen3.5-9b",
  "ApiKey": "lm-studio",
  "MinimumLogLevel": "Information",
  "FunctionInvocation": {
    "MaximumIterationsPerRequest": 8,
    "MaximumConsecutiveErrorsPerRequest": 2,
    "TerminateOnUnknownCalls": true
  },
  "ToolLimits": {
    "MaximumWorkspaceFiles": 80,
    "MaximumTextFileCharacters": 4000
  },
  "Trace": {
    "MaximumPreviewCharacters": 500
  }
}
```

Die technischen Limits werden nicht mehr direkt in `AgentClientFactory` oder `PlaygroundTools` fest verdrahtet, sondern aus diesen Settings gelesen.

### Eigenes Logging

Für den Playground gibt es einen eigenen Console-Logger mit den Leveln `Trace`, `Debug`, `Information`, `Warning` und `Error`. Dadurch müssen Klassen nicht direkt an `Console.WriteLine(...)` gekoppelt werden, außer dort, wo Demo-Ausgabe bewusst sichtbar sein soll.

```csharp
internal interface IPlaygroundLogger
{
    void Trace(string message);
    void Debug(string message);
    void Information(string message);
    void Warning(string message);
    void Error(string message, Exception? exception = null);
}
```

### Fehlerbehandlung

Das Hauptprogramm fängt unerwartete Fehler zentral ab. Die Console-Demos fangen Fehler zusätzlich pro Demo, damit das Menü weiter benutzbar bleibt.

```csharp
try
{
    logger.Information($"Starte Demo: {demoName}");
    await runDemo();
}
catch (Exception exception)
{
    logger.Error($"Demo fehlgeschlagen: {demoName}", exception);
    Console.WriteLine("Die Demo ist fehlgeschlagen. Details stehen im Log.");
}
```

### Web-UI

Die Web-UI läuft inzwischen über Blazor/Radzen. Es gibt eine Dashboard-Startseite mit Navigation und getrennte Komponenten-Seiten für:

- Dashboard
- Chat mit gespeicherten Verläufen
- Terminal-Simulation des Console-Agent-Loops
- Advanced-Demos
- Human-in-the-loop Approvals
- Webhook-Spielplatz
- Memories
- Logs
- Settings

```csharp
app.MapRazorComponents<_agent.Components.App>()
    .AddInteractiveServerRenderMode();
```

Die Terminal-Seite nutzt weiterhin den vorhandenen SSE-Endpunkt `/demo/loop/stream`, stellt die Events aber wie Console-Ausgabe dar:

```text
Du: wie spät mag es sein?
[DEBUG] Agent wird gestartet.
[TEXT]   <Modellantwort>
[TOOL] GetCurrentTime
--- Tool-Iterationen: 1 ---
[DONE] Fertig.
```

## Erweiterungen aus dem Vergleich mit JoergNeumanns Agent-Framework-Demos

Nach dem Vergleich mit dem Beispiel-Repository wurden fünf zusätzliche Experimente in den Playground übernommen.

### Session-Memory für Terminal

Die Web-Terminal-Seite sendet eine `sessionId` an den SSE-Endpunkt. Serverseitig hält `TerminalSessionMemory` den zugehörigen Agenten und die `AgentSession` vor und serialisiert die Session nach jedem Turn.

```csharp
var state = await terminalSessionMemory.GetOrCreateAsync(sessionId, CreateLoopInspector, cancellationToken);
var response = await state.Agent.RunAsync(message, state.Session);
var serializedSession = await terminalSessionMemory.SerializeAsync(state, cancellationToken);
```

### Structured Output für den Datei-Buddy

Der Datei-Buddy kann jetzt ein typisiertes JSON-Ergebnis erzeugen. Das Ergebnismodell ist `FileBuddyPlan` mit `Actions`, `Risks` und `RequiresApproval`.

```csharp
ResponseFormat = ChatResponseFormat.ForJsonSchema<FileBuddyPlan>(JsonSerializerOptions.Web)
```

### Agent als Tool

Ein Spezialagent kann als Function Tool eines Orchestrator-Agenten genutzt werden. Dadurch wird Multi-Agent-Zusammenarbeit sichtbar, ohne externe Cloud-Dienste zu benötigen.

```csharp
tools: [repoExpert.AsAIFunction()]
```

### ApprovalRequired Tool Flow

`RenameFileWithApproval` wird mit `ApprovalRequiredAIFunction` umwickelt. Das Agent Framework liefert dadurch einen `ToolApprovalRequestContent`, der mit `CreateResponse(...)` genehmigt oder abgelehnt werden kann.

```csharp
var approvalRequiredRename = new ApprovalRequiredAIFunction(
    AIFunctionFactory.Create(tools.RenameFileWithApproval));
```

### Lokales Repo-RAG

`LocalRepoSearchService` durchsucht lokale `.md`, `.cs`, `.json`, `.csproj` und `.txt`-Dateien und stellt Treffer dem `TextSearchProvider` als Kontext bereit.

```csharp
AIContextProviders = [new TextSearchProvider(localRepoSearch.SearchForAgentAsync, options)]
```

Die neuen Web-Endpunkte sind:

```text
GET  /advanced
GET  /chat
GET  /logs
GET  /settings
POST /demo/filebuddy/structured
POST /demo/approval-required
POST /demo/rag
```

## Benutzung des aktuellen Playgrounds

1. LM Studio öffnen und den lokalen Server starten.
2. Ein Modell laden, z. B. `qwen/qwen3.5-9b`.
3. Projekt bauen:

```bash
/opt/homebrew/bin/dotnet build
```

4. Web-UI starten:

```bash
/opt/homebrew/bin/dotnet run -- --web --urls http://localhost:5062
```

5. Browser öffnen:

```text
http://localhost:5062
```

Die wichtigsten Seiten:

- `/` — Dashboard mit Modell, Healthcheck, Demos und Timeline.
- `/chat` — Chat mit lokal gespeicherten Verläufen; `Merk dir: ...` erzeugt eine Memory.
- `/terminal` — Terminalartige Web-Version des Agent-Loops.
- `/advanced` — Structured FileBuddy, ApprovalRequired und lokales Repo-RAG.
- `/approvals` — Freigaben ansehen, genehmigen oder ablehnen.
- `/logs` — aktuelle In-Memory-Logs filtern und löschen.
- `/settings` — Werte aus `appsettings.json` bearbeiten; danach Web-App neu starten.

## Weiterentwicklung

Sinnvolle nächste Schritte wären:

- Structured Output robuster machen, z. B. mit Reparaturparser oder einem Modell-Kompatibilitätsmodus.
- Chat-Antworten optional streamen, damit langsame lokale Modelle sichtbarer arbeiten.
- RAG von einfacher Dateisuche auf Embeddings oder Vektorsuche erweitern.
- Logs und Approvals persistent statt nur teilweise in JSON speichern.
- echte Dateioperationen nur hinter ApprovalRequired und klaren Pfadgrenzen erlauben.
- Blazor-Komponenten weiter aufteilen, wenn Dashboard oder Chat größer werden.
- MCP als weiteres lokales Agent-Experiment ergänzen.
