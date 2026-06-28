using System.ClientModel;
using System.ClientModel.Primitives;
using System.ComponentModel;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;
using OpenAI;
using OpenAI.Chat;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

const string Endpoint = "http://localhost:1234/v1";
const string Model = "qwen/qwen3-4b-2507";
const string ApiKey = "lm-studio";
const string BaseFolder = @"C:\projects\LiveStreamAgentFramework\pdfs";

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

// Scanner: liest PDFs, sammelt Inhalt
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

// Renamer: bekommt die Scanner-Ausgabe und benennt um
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


// var chatClient = new ChatClientBuilder(openAiClient.GetChatClient(Model).AsIChatClient())
//     .UseFunctionInvocation(configure: f =>
//     {
//         f.MaximumIterationsPerRequest = 8;
//         f.MaximumConsecutiveErrorsPerRequest = 2;
//         f.TerminateOnUnknownCalls = true;
//     }).Build();

// var verifierAgent = openAiClient.GetChatClient(Model).AsAIAgent(
//     name: "PdfNameVerifier",
//     instructions: """
//     Du bist ein Qualitäts-Prüfer für PDF-Dateinamen.
//     Rufe zuerst ListPdfs auf um die aktuellen Dateinamen zu sehen.
//     Bewerte dann jeden Dateinamen: Ist er für einen Menschen verständlich?
//     Ein guter Name erklärt WAS das Dokument ist (z.B. Absender, Thema).
//     Ein schlechter Name ist zu generisch (z.B. 'scan001.pdf', 'dokument.pdf', '2024.pdf').
//     Gib eine Liste der problematischen Namen mit kurzer Begründung zurück.
//     """,
//     tools: [AIFunctionFactory.Create(ListPdfs)]
// );

// var instructions = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "prompts", "pdfbuddy.md"));

// var agent = chatClient.AsAIAgent(
//     name: "PdfBuddy",
//     instructions: instructions,
//     tools: [
//         AIFunctionFactory.Create(GetCurrentTime),
//         AIFunctionFactory.Create(ListPdfs),
//         AIFunctionFactory.Create(ReadPdfText),
//         AIFunctionFactory.Create(RenamePdf),
//         AIFunctionFactory.Create(VerifyAllPdfsHaveDateInName),
//         verifierAgent.AsAIFunction(new AIFunctionFactoryOptions {
//             Name = "VerifyPdfNames",
//             Description = "Prüft semantisch ob PDF-Dateinamen aussagekräftig und verständlich sind (nicht nur Struktur, sondern Bedeutung)."
//         })
//     ]);

// var agentSession = await agent.CreateSessionAsync();

// while (true)
// {
//     Console.Write("Du: ");
//     var input = Console.ReadLine();
//     if (input == "exit") break;

//     var response = await agent.RunAsync(input, agentSession);
//     // PrintAgentLoop(response);
//     Console.WriteLine($"Pdf Buddy: {response.Text}");
// }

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

[Description("Gibt die aktuelle Uhrzeit und das aktuelle Datum zurück.")]
static string GetCurrentTime()
{
    Console.WriteLine("[TOOL] GetCurrentTime wurde aufgerufen");

    return DateTime.Now.ToString("f");
}

[Description("Listet alle PDF-Dateien in einem Ordner auf.")]
static string[] ListPdfs([Description($"Pfad zum Ordner. Standard: C:\\...\\pdfs")] string path)
{
    Console.WriteLine("[TOOL] ListPdfs wurde aufgerufen");

    if (IsOutsideFromBaseFolder(path))
        return ["Fehler: Zugriff außerhalb des erlaubten Ordners."];

    var pdfFiles = Directory.EnumerateFiles(path, "*.pdf");

    return pdfFiles.ToArray();
}

[Description("Liest die ersten 4000 zeichen von einem PDF-Dokument")]
static string ReadPdfText(string pdfPath, int maxChars = 4000)
{
    Console.WriteLine("[TOOL] ReadPdfText wurde aufgerufen");

    if (IsOutsideFromBaseFolder(pdfPath))
        return "Fehler: Zugriff außerhalb des erlaubten Ordners.";

    const int maxCharacters = 4000;

    if (string.IsNullOrWhiteSpace(pdfPath))
        throw new ArgumentException("Der PDF-Pfad darf nicht leer sein.", nameof(pdfPath));

    if (!File.Exists(pdfPath))
        throw new FileNotFoundException("Die PDF-Datei wurde nicht gefunden.", pdfPath);

    var result = new StringBuilder(maxCharacters);
    using var document = PdfDocument.Open(pdfPath);

    foreach (var page in document.GetPages())
    {
        if (result.Length >= maxCharacters)
            break;

        var pageText = ContentOrderTextExtractor.GetText(page);

        if (string.IsNullOrWhiteSpace(pageText))
            continue;

        if (result.Length > 0)
        {
            AppendLimited(result, Environment.NewLine, maxCharacters);
        }

        AppendLimited(result, pageText, maxCharacters);
    }

    return result.ToString();
}

[Description("Umbenennen von PDF Dateien")]
static string RenamePdf(string oldName, string newName)
{
    Console.WriteLine("[TOOL] RenamePdf wurde aufgerufen");

    if (IsOutsideFromBaseFolder(oldName))
        return "Fehler: Zugriff außerhalb des erlaubten Ordners.";

    if (!File.Exists(oldName))
        return "Datei wurde nicht gefunden.";

    if (!newName.EndsWith(".pdf"))
        newName += ".pdf";

    Console.Write($"[APPROVAL] Umbenennen: '{Path.GetFileName(oldName)}' → '{newName}'? (y/n): ");
    var answer = Console.ReadLine();
    if (answer?.Trim().ToLower() != "y")
        return "Umbenennung abgelehnt.";

    var newPath = Path.Combine(BaseFolder, newName);
    File.Move(oldName, newPath);

    return "Datei wurde umbenannt";
}

static bool IsOutsideFromBaseFolder(string path)
{
    var fullPath = Path.GetFullPath(path);

    return !fullPath.StartsWith(Path.GetFullPath(BaseFolder), StringComparison.OrdinalIgnoreCase);
}

static void AppendLimited(StringBuilder builder, string text, int maxCharacters)
{
    var remaining = maxCharacters - builder.Length;

    if (remaining <= 0)
        return;

    if (text.Length <= remaining)
    {
        builder.Append(text);
    }
    else
    {
        builder.Append(text.AsSpan(0, remaining));
    }
}

record VerifyResult(bool AllOk, string[] Missing);

static partial class PdfRegexes
{
    [GeneratedRegex(@"\d{4}")]
    public static partial Regex YearInFileName();
}